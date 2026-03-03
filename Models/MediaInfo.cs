namespace FFmpegTools.Models;

public class MediaInfo
{
    public string FilePath { get; set; } = "";
    public string FileName { get; set; } = "";
    public long FileSize { get; set; }
    public FormatInfo Format { get; set; } = new();
    public List<StreamInfo> Streams { get; set; } = new();
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public class FormatInfo
{
    public string FormatName { get; set; } = "";
    public string FormatLongName { get; set; } = "";
    public TimeSpan Duration { get; set; }
    public long Bitrate { get; set; }
    public int StreamCount { get; set; }
    public long Size { get; set; }
}

public class StreamInfo
{
    public int Index { get; set; }
    public string CodecType { get; set; } = "";
    public string CodecName { get; set; } = "";
    public string CodecLongName { get; set; } = "";
    public string? Profile { get; set; }

    // Video
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string? PixelFormat { get; set; }
    public double? FrameRate { get; set; }
    public string? DisplayAspectRatio { get; set; }
    public long? TotalFrames { get; set; }

    // Audio
    public int? SampleRate { get; set; }
    public int? Channels { get; set; }
    public string? ChannelLayout { get; set; }
    public string? SampleFormat { get; set; }

    // Common
    public long? Bitrate { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? Language { get; set; }
    public string? Title { get; set; }
    public Dictionary<string, string> Tags { get; set; } = new();

    public string DisplayString => CodecType switch
    {
        "video" => $"视频 #{Index}: {CodecName} {Width}x{Height} {FrameRate:F2}fps {(Bitrate.HasValue ? $"{Bitrate / 1000}kbps" : "")}",
        "audio" => $"音频 #{Index}: {CodecName} {SampleRate}Hz {ChannelLayout ?? $"{Channels}ch"} {(Bitrate.HasValue ? $"{Bitrate / 1000}kbps" : "")}",
        "subtitle" => $"字幕 #{Index}: {CodecName} {Language ?? ""}",
        _ => $"#{Index}: {CodecType} {CodecName}"
    };
}
