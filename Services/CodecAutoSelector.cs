using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.Services;

/// <summary>
/// Automatically selects appropriate codecs and parameters based on source format and target format.
/// </summary>
public class CodecAutoSelector
{
    private readonly FFprobeService _ffprobe;
    private readonly FFmpegService _ffmpeg;

    // Container format to typical codec mappings
    private static readonly Dictionary<string, (string videoCodec, string audioCodec)> ContainerCodecDefaults = new()
    {
        ["mp4"] = ("h264", "aac"),
        ["mkv"] = ("h264", "aac"),
        ["webm"] = ("vp9", "opus"),
        ["avi"] = ("mpeg4", "libmp3lame"),
        ["mov"] = ("h264", "aac"),
        ["flv"] = ("h264", "aac"),
        ["wmv"] = ("wmv2", "wmav2"),
        ["3gp"] = ("h264", "aac"),
        ["ts"] = ("h264", "aac"),
        ["m3u8"] = ("h264", "aac"),
        ["ogv"] = ("theora", "libvorbis"),
        ["ogm"] = ("theora", "libvorbis"),
    };

    // Codec configurations: which codecs are compatible with which containers and can skip re-encoding
    private static readonly Dictionary<string, HashSet<string>> CodecContainerCompatibility = new()
    {
        // H.264 video - widely compatible
        ["h264"] = ["mp4", "mkv", "ts", "m3u8", "mov", "3gp"],
        // H.265 video
        ["hevc"] = ["mp4", "mkv", "mov"],
        // VP8/VP9 video
        ["vp8"] = ["webm", "mkv"],
        ["vp9"] = ["webm", "mkv"],
        // AV1 video
        ["av1"] = ["mkv", "mp4"],
        // MPEG4 video
        ["mpeg4"] = ["avi", "mov"],
        
        // AAC audio - widely compatible
        ["aac"] = ["mp4", "mkv", "mov", "ts"],
        // MP3 audio
        ["libmp3lame"] = ["mp3", "avi", "mov"],
        // Opus audio
        ["opus"] = ["webm", "mkv"],
        // Vorbis audio
        ["libvorbis"] = ["ogv", "ogm", "mkv"],
        // FLAC audio
        ["flac"] = ["mkv", "ogg"],
        // WMA audio
        ["wmav2"] = ["wmv", "asf"],
    };

    public CodecAutoSelector(FFprobeService ffprobe, FFmpegService ffmpeg)
    {
        _ffprobe = ffprobe;
        _ffmpeg = ffmpeg;
    }

    /// <summary>
    /// Auto-selects codecs and parameters based on input file and target format.
    /// If source format matches target format, uses 'copy'. Otherwise uses appropriate encoder.
    /// </summary>
    public async Task AutoSelectAsync(ConversionTask task, CancellationToken ct = default)
    {
        var options = task.Options;
        
        // Get media info from source file
        var mediaInfo = await _ffprobe.GetMediaInfoAsync(task.InputPath, ct);
        if (mediaInfo == null)
        {
            Logger.Debug($"Failed to detect source format, using defaults for {task.InputPath}");
            return;
        }

        var sourceFormat = ExtractContainerFormat(mediaInfo.Format.FormatName);
        Logger.Debug($"Source format detected: {sourceFormat} (ffprobe: {mediaInfo.Format.FormatName})");
        Logger.Debug($"Target format: {options.OutputFormat}");

        // Get available codecs
        var availableVideoCodecs = await _ffmpeg.GetSupportedVideoCodecsAsync();
        var availableAudioCodecs = await _ffmpeg.GetSupportedAudioCodecsAsync();

        // Auto-select video codec
        if (options.AutoSelectVideoCodec)
        {
            var videoStream = mediaInfo.Streams.FirstOrDefault(s => s.CodecType == "video");
            if (videoStream != null)
            {
                var selectedVideoCodec = SelectVideoCodec(
                    sourceFormat, 
                    options.OutputFormat, 
                    videoStream.CodecName, 
                    availableVideoCodecs);
                
                options.VideoCodec = selectedVideoCodec;
                Logger.Debug($"Auto-selected video codec: {selectedVideoCodec}");

                // Set default video bitrate if copying and not set
                if (selectedVideoCodec == "copy" && !options.VideoBitrate.HasValue && videoStream.Bitrate.HasValue)
                {
                    // Keep the bitrate when copying
                }
            }
        }

        // Auto-select audio codec
        if (options.AutoSelectAudioCodec)
        {
            var audioStream = mediaInfo.Streams.FirstOrDefault(s => s.CodecType == "audio");
            if (audioStream != null)
            {
                var selectedAudioCodec = SelectAudioCodec(
                    sourceFormat, 
                    options.OutputFormat, 
                    audioStream.CodecName, 
                    availableAudioCodecs);
                
                options.AudioCodec = selectedAudioCodec;
                Logger.Debug($"Auto-selected audio codec: {selectedAudioCodec}");

                // Set default audio parameters if not explicitly set
                if (selectedAudioCodec != "copy")
                {
                    if (!options.AudioBitrate.HasValue)
                    {
                        options.AudioBitrate = 128; // Default bitrate
                    }
                    if (!options.SampleRate.HasValue && audioStream.SampleRate.HasValue)
                    {
                        options.SampleRate = audioStream.SampleRate;
                    }
                    if (!options.AudioChannels.HasValue && audioStream.Channels.HasValue)
                    {
                        options.AudioChannels = audioStream.Channels;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Extract the primary container format from ffprobe's format_name.
    /// E.g., "mov,mp4,m4a,3gp,3g2,mj2" -> "mp4"
    /// </summary>
    private string ExtractContainerFormat(string? formatName)
    {
        if (string.IsNullOrEmpty(formatName))
            return "mp4";

        var formats = formatName.Split(',');
        var primary = formats[0].Trim().ToLower();

        // Normalize common format aliases
        return primary switch
        {
            "mpegts" or "m2ts" => "ts",
            "hls" => "m3u8",
            "matroska" or "webm" => "mkv",
            "mpeg" => "mpg",
            "asf" => "wmv",
            _ => primary
        };
    }

    /// <summary>
    /// Select the best video codec based on source and target format.
    /// Returns "copy" if source codec is compatible with target format, otherwise returns appropriate encoder.
    /// </summary>
    private string SelectVideoCodec(string sourceFormat, string targetFormat, string? sourceCodec, List<string> availableCodecs)
    {
        // If no source codec info, use default
        if (string.IsNullOrEmpty(sourceCodec))
        {
            return GetDefaultCodecForFormat(targetFormat, "video", availableCodecs);
        }

        // Normalize source codec name
        var normalizedSourceCodec = NormalizeCodecName(sourceCodec);
        
        // Check if source codec can be directly copied to target container
        if (CanUseCopyCodec(normalizedSourceCodec, targetFormat))
        {
            Logger.Debug($"Source codec {sourceCodec} ({normalizedSourceCodec}) is compatible with {targetFormat}, using copy");
            return "copy";
        }

        // If source format == target format, try copy anyway
        if (sourceFormat == targetFormat)
        {
            Logger.Debug($"Source format equals target format ({sourceFormat}), using copy");
            return "copy";
        }

        // Otherwise, return appropriate encoder for target format
        var targetCodec = GetDefaultCodecForFormat(targetFormat, "video", availableCodecs);
        Logger.Debug($"Source format {sourceFormat} incompatible with target {targetFormat}, using {targetCodec}");
        return targetCodec;
    }

    /// <summary>
    /// Select the best audio codec based on source and target format.
    /// </summary>
    private string SelectAudioCodec(string sourceFormat, string targetFormat, string? sourceCodec, List<string> availableCodecs)
    {
        // If no source codec info, use default
        if (string.IsNullOrEmpty(sourceCodec))
        {
            return GetDefaultCodecForFormat(targetFormat, "audio", availableCodecs);
        }

        // Normalize source codec name
        var normalizedSourceCodec = NormalizeCodecName(sourceCodec);

        // Check if source codec can be directly copied to target container
        if (CanUseCopyCodec(normalizedSourceCodec, targetFormat))
        {
            Logger.Debug($"Source audio codec {sourceCodec} ({normalizedSourceCodec}) is compatible with {targetFormat}, using copy");
            return "copy";
        }

        // If source format == target format, try copy anyway
        if (sourceFormat == targetFormat)
        {
            Logger.Debug($"Source format equals target format ({sourceFormat}), using copy for audio");
            return "copy";
        }

        // Otherwise, return appropriate encoder for target format
        var targetCodec = GetDefaultCodecForFormat(targetFormat, "audio", availableCodecs);
        Logger.Debug($"Source audio format {sourceFormat} incompatible with target {targetFormat}, using {targetCodec}");
        return targetCodec;
    }

    /// <summary>
    /// Normalize codec names to match our internal mappings.
    /// E.g., "h.264" -> "h264", "libopus" -> "opus", etc.
    /// </summary>
    private string NormalizeCodecName(string codec)
    {
        var normalized = codec.ToLower()
            .Replace(".", "")
            .Replace("lib", "")
            .Trim();

        return normalized switch
        {
            "aac_latm" or "aac" => "aac",
            "h264" or "mpeg4avc" => "h264",
            "hevc" or "h265" => "hevc",
            "libopus" or "opus" => "opus",
            "libvorbis" or "vorbis" => "libvorbis",
            "libmp3lame" or "mp3" => "libmp3lame",
            "wmav1" or "wmav2" => "wmav2",
            _ => normalized
        };
    }

    /// <summary>
    /// Check if a codec can be directly copied to target container without re-encoding.
    /// </summary>
    private bool CanUseCopyCodec(string codec, string targetFormat)
    {
        targetFormat = targetFormat.ToLower();
        
        if (CodecContainerCompatibility.TryGetValue(codec, out var compatibleFormats))
        {
            return compatibleFormats.Contains(targetFormat);
        }

        return false;
    }

    /// <summary>
    /// Get the default codec for a specific format and stream type.
    /// </summary>
    private string GetDefaultCodecForFormat(string format, string streamType, List<string> availableCodecs)
    {
        var normalizedFormat = format.ToLower();
        
        if (ContainerCodecDefaults.TryGetValue(normalizedFormat, out var defaults))
        {
            var suggestedCodec = streamType == "video" ? defaults.videoCodec : defaults.audioCodec;
            
            // Verify codec is available
            if (availableCodecs.Contains(suggestedCodec))
            {
                return suggestedCodec;
            }
        }

        // Fallback defaults
        return streamType == "video" ? "h264" : "aac";
    }
}
