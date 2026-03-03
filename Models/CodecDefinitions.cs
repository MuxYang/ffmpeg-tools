namespace FFmpegTools.Models;

public class CodecInfo
{
    public const string AUTO_CODEC = "auto";
    
    public string FFmpegName { get; }
    public string DisplayName { get; }

    public CodecInfo(string ffmpegName, string displayName)
    {
        FFmpegName = ffmpegName;
        DisplayName = displayName;
    }

    public override string ToString() => DisplayName;
    public override bool Equals(object? obj) => obj is CodecInfo c && c.FFmpegName == FFmpegName;
    public override int GetHashCode() => FFmpegName.GetHashCode();
}

public class FormatDefinition
{
    public string Extension { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public CodecInfo[] VideoCodecs { get; init; } = [];
    public CodecInfo[] AudioCodecs { get; init; } = [];

    public override string ToString() => $"{DisplayName} (.{Extension})";
}

public static class CodecDefinitions
{
    private static readonly CodecInfo CopyVideo = new("copy", "复制 (不重新编码)");
    private static readonly CodecInfo CopyAudio = new("copy", "复制 (不重新编码)");

    // --- Video Codecs ---
    private static readonly CodecInfo H264 = new("libx264", "H.264 / AVC");
    private static readonly CodecInfo H265 = new("libx265", "H.265 / HEVC");
    private static readonly CodecInfo Av1Svt = new("libsvtav1", "AV1 (SVT-AV1)");
    private static readonly CodecInfo Vp8 = new("libvpx", "VP8");
    private static readonly CodecInfo Vp9 = new("libvpx-vp9", "VP9");
    private static readonly CodecInfo Mpeg4 = new("mpeg4", "MPEG-4 Part 2");
    private static readonly CodecInfo Mpeg2 = new("mpeg2video", "MPEG-2");
    private static readonly CodecInfo Mjpeg = new("mjpeg", "Motion JPEG");
    private static readonly CodecInfo ProRes = new("prores_ks", "Apple ProRes");
    private static readonly CodecInfo Wmv2 = new("wmv2", "WMV2");

    // --- Audio Codecs ---
    private static readonly CodecInfo Aac = new("aac", "AAC");
    private static readonly CodecInfo Mp3 = new("libmp3lame", "MP3 (LAME)");
    private static readonly CodecInfo Flac = new("flac", "FLAC (无损)");
    private static readonly CodecInfo Vorbis = new("libvorbis", "Vorbis");
    private static readonly CodecInfo Opus = new("libopus", "Opus");
    private static readonly CodecInfo Ac3 = new("ac3", "AC3 / Dolby Digital");
    private static readonly CodecInfo Eac3 = new("eac3", "E-AC3 / Dolby Digital Plus");
    private static readonly CodecInfo Pcm16 = new("pcm_s16le", "PCM 16-bit");
    private static readonly CodecInfo Pcm24 = new("pcm_s24le", "PCM 24-bit");
    private static readonly CodecInfo Pcm32f = new("pcm_f32le", "PCM 32-bit Float");
    private static readonly CodecInfo PcmBe16 = new("pcm_s16be", "PCM 16-bit (Big Endian)");
    private static readonly CodecInfo PcmBe24 = new("pcm_s24be", "PCM 24-bit (Big Endian)");
    private static readonly CodecInfo Wmav2 = new("wmav2", "WMA v2");
    private static readonly CodecInfo Alac = new("alac", "ALAC (Apple 无损)");

    public static readonly Dictionary<string, FormatDefinition> VideoFormats = new()
    {
        ["mp4"] = new FormatDefinition
        {
            Extension = "mp4",
            DisplayName = "MP4",
            VideoCodecs = [CopyVideo, H264, H265, Av1Svt, Mpeg4],
            AudioCodecs = [CopyAudio, Aac, Mp3, Ac3, Eac3, Opus]
        },
        ["mkv"] = new FormatDefinition
        {
            Extension = "mkv",
            DisplayName = "MKV",
            VideoCodecs = [CopyVideo, H264, H265, Vp8, Vp9, Av1Svt, Mpeg4],
            AudioCodecs = [CopyAudio, Aac, Mp3, Flac, Vorbis, Opus, Ac3, Eac3]
        },
        ["avi"] = new FormatDefinition
        {
            Extension = "avi",
            DisplayName = "AVI",
            VideoCodecs = [CopyVideo, H264, Mpeg4, Mjpeg],
            AudioCodecs = [CopyAudio, Mp3, Pcm16, Ac3]
        },
        ["mov"] = new FormatDefinition
        {
            Extension = "mov",
            DisplayName = "MOV",
            VideoCodecs = [CopyVideo, H264, H265, ProRes],
            AudioCodecs = [CopyAudio, Aac, Pcm16, Pcm24, Ac3, Alac]
        },
        ["webm"] = new FormatDefinition
        {
            Extension = "webm",
            DisplayName = "WebM",
            VideoCodecs = [CopyVideo, Vp8, Vp9, Av1Svt],
            AudioCodecs = [CopyAudio, Vorbis, Opus]
        },
        ["flv"] = new FormatDefinition
        {
            Extension = "flv",
            DisplayName = "FLV",
            VideoCodecs = [CopyVideo, H264],
            AudioCodecs = [CopyAudio, Aac, Mp3]
        },
        ["ts"] = new FormatDefinition
        {
            Extension = "ts",
            DisplayName = "MPEG-TS",
            VideoCodecs = [CopyVideo, H264, H265, Mpeg2],
            AudioCodecs = [CopyAudio, Aac, Mp3, Ac3]
        },
        ["wmv"] = new FormatDefinition
        {
            Extension = "wmv",
            DisplayName = "WMV",
            VideoCodecs = [CopyVideo, Wmv2],
            AudioCodecs = [CopyAudio, Wmav2]
        },
    };

    public static readonly Dictionary<string, FormatDefinition> AudioFormats = new()
    {
        ["mp3"] = new FormatDefinition
        {
            Extension = "mp3",
            DisplayName = "MP3",
            AudioCodecs = [Mp3]
        },
        ["m4a"] = new FormatDefinition
        {
            Extension = "m4a",
            DisplayName = "M4A / AAC",
            AudioCodecs = [Aac]
        },
        ["flac"] = new FormatDefinition
        {
            Extension = "flac",
            DisplayName = "FLAC (无损)",
            AudioCodecs = [Flac]
        },
        ["wav"] = new FormatDefinition
        {
            Extension = "wav",
            DisplayName = "WAV",
            AudioCodecs = [Pcm16, Pcm24, Pcm32f]
        },
        ["ogg"] = new FormatDefinition
        {
            Extension = "ogg",
            DisplayName = "OGG",
            AudioCodecs = [Vorbis, Opus]
        },
        ["opus"] = new FormatDefinition
        {
            Extension = "opus",
            DisplayName = "Opus",
            AudioCodecs = [Opus]
        },
        ["wma"] = new FormatDefinition
        {
            Extension = "wma",
            DisplayName = "WMA",
            AudioCodecs = [Wmav2]
        },
        ["ac3"] = new FormatDefinition
        {
            Extension = "ac3",
            DisplayName = "AC3",
            AudioCodecs = [Ac3]
        },
        ["aiff"] = new FormatDefinition
        {
            Extension = "aiff",
            DisplayName = "AIFF",
            AudioCodecs = [PcmBe16, PcmBe24]
        },
    };

    public static readonly string[] Presets =
        ["copy (不重新编码)", "ultrafast", "superfast", "veryfast", "faster", "fast", "medium", "slow", "slower", "veryslow"];

    public static readonly string[] Resolutions =
        ["原始", "3840x2160", "2560x1440", "1920x1080", "1280x720", "854x480", "640x360", "自定义"];

    public static readonly string[] FrameRates =
        ["原始", "60", "59.94", "50", "30", "29.97", "25", "24", "23.976", "15", "自定义"];

    public static readonly string[] PixelFormats =
        ["自动", "yuv420p", "yuv422p", "yuv444p", "yuv420p10le", "yuv422p10le", "yuv444p10le", "rgb24", "nv12"];

    public static readonly string[] AudioBitrateOptions =
        ["copy (复制源)", "64", "96", "128", "160", "192", "224", "256", "320"];

    public static readonly string[] SampleRateOptions =
        ["复制源", "8000", "16000", "22050", "44100", "48000", "96000"];

    public static readonly string[] ChannelOptions =
        ["复制源", "单声道 (1)", "立体声 (2)", "5.1 (6)", "7.1 (8)"];

    public static readonly string[] HwAccelOptions =
        ["无", "auto (自动)", "cuda (NVIDIA)", "qsv (Intel)", "amf (AMD)", "videotoolbox (macOS)", "vaapi (Linux)"];

    public static int ParseChannels(string option)
    {
        return option switch
        {
            "单声道 (1)" => 1,
            "立体声 (2)" => 2,
            "5.1 (6)" => 6,
            "7.1 (8)" => 8,
            _ => 0
        };
    }

    public static string? ParseHwAccel(string option)
    {
        if (option == "无") return null;
        var idx = option.IndexOf(' ');
        return idx > 0 ? option[..idx] : option;
    }
}
