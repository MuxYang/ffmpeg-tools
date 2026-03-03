using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.Services;

/// <summary>
/// Manages format definitions dynamically loaded from FFmpeg.
/// </summary>
public class FormatManager
{
    private readonly FFmpegService _ffmpeg;
    private Dictionary<string, FormatDefinition>? _cachedVideoFormats;
    private Dictionary<string, FormatDefinition>? _cachedAudioFormats;

    public FormatManager(FFmpegService ffmpeg)
    {
        _ffmpeg = ffmpeg;
    }

    /// <summary>
    /// Get video format definitions, loading from FFmpeg if not cached.
    /// </summary>
    public async Task<Dictionary<string, FormatDefinition>> GetVideoFormatsAsync()
    {
        if (_cachedVideoFormats != null)
        {
            return _cachedVideoFormats;
        }

        _cachedVideoFormats = new Dictionary<string, FormatDefinition>(CodecDefinitions.VideoFormats);
        
        try
        {
            var supportedFormats = await _ffmpeg.GetSupportedFormatsAsync();
            
            // Merge dynamically loaded formats with defaults
            foreach (var format in supportedFormats)
            {
                var normalized = NormalizeFormatName(format);
                if (!_cachedVideoFormats.ContainsKey(normalized))
                {
                    // Add any new formats discovered from FFmpeg
                    _cachedVideoFormats[normalized] = new FormatDefinition
                    {
                        Extension = normalized,
                        DisplayName = format,
                        VideoCodecs = [new CodecInfo("copy", "复制 (不重新编码)")],
                        AudioCodecs = [new CodecInfo("copy", "复制 (不重新编码)")]
                    };
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Debug($"Failed to load formats from FFmpeg: {ex.Message}");
        }

        return _cachedVideoFormats;
    }

    /// <summary>
    /// Get audio format definitions, loading from FFmpeg if not cached.
    /// </summary>
    public async Task<Dictionary<string, FormatDefinition>> GetAudioFormatsAsync()
    {
        if (_cachedAudioFormats != null)
        {
            return _cachedAudioFormats;
        }

        _cachedAudioFormats = new Dictionary<string, FormatDefinition>(CodecDefinitions.AudioFormats);
        
        try
        {
            // Reuse the cached video formats to avoid calling ffmpeg -formats twice
            var supportedFormats = await _ffmpeg.GetSupportedFormatsAsync();
            
            // Merge dynamically loaded formats with defaults
            foreach (var format in supportedFormats)
            {
                var normalized = NormalizeFormatName(format);
                if (!_cachedAudioFormats.ContainsKey(normalized))
                {
                    _cachedAudioFormats[normalized] = new FormatDefinition
                    {
                        Extension = normalized,
                        DisplayName = format,
                        VideoCodecs = [],
                        AudioCodecs = [new CodecInfo("copy", "复制 (不重新编码)")]
                    };
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Debug($"Failed to load audio formats from FFmpeg: {ex.Message}");
        }

        return _cachedAudioFormats;
    }

    /// <summary>
    /// Normalize format name to lowercase for consistent lookups.
    /// </summary>
    private static string NormalizeFormatName(string format)
    {
        return format.ToLower()
            .Replace(" ", "")
            .Trim();
    }

    /// <summary>
    /// Clear cached formats to force reload on next request.
    /// Also clears FFmpegService internal cache so fresh data is fetched.
    /// </summary>
    public void ClearCache()
    {
        _cachedVideoFormats = null;
        _cachedAudioFormats = null;
        _ffmpeg.ClearCache();
    }
}
