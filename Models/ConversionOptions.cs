namespace FFmpegTools.Models;

public class ConversionOptions
{
    public ConversionMode Mode { get; set; } = ConversionMode.Video;
    public string OutputFormat { get; set; } = "mp4";

    // Video
    public string VideoCodec { get; set; } = "";  // Empty = auto-select
    public int? VideoBitrate { get; set; }
    public int? Crf { get; set; }
    public string? Preset { get; set; }
    public string? Resolution { get; set; }
    public double? FrameRate { get; set; }
    public string? PixelFormat { get; set; }
    public string? AspectRatio { get; set; }

    // Audio
    public string AudioCodec { get; set; } = "";  // Empty = auto-select
    public int? AudioBitrate { get; set; }
    public int? SampleRate { get; set; }
    public int? AudioChannels { get; set; }
    public double? Volume { get; set; }

    // Trim
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }

    // Hardware Acceleration
    public string? HardwareAcceleration { get; set; }

    // Extra raw parameters
    public string? ExtraParameters { get; set; }

    // Output
    public string? OutputDirectory { get; set; }

    // Auto codec selection flags
    public bool AutoSelectVideoCodec { get; set; } = true;
    public bool AutoSelectAudioCodec { get; set; } = true;

    public ConversionOptions Clone()
    {
        return (ConversionOptions)MemberwiseClone();
    }
}

public enum ConversionMode
{
    Video,
    Audio
}
