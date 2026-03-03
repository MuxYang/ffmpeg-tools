namespace FFmpegTools.Utils;

public static class FormatUtils
{
    public static string FormatFileSize(long bytes)
    {
        if (bytes < 0) return "N/A";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        int unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return $"{size:F1} {units[unit]}";
    }

    public static string FormatBitrate(long bps)
    {
        if (bps <= 0) return "N/A";
        if (bps >= 1_000_000)
            return $"{bps / 1_000_000.0:F1} Mbps";
        return $"{bps / 1_000.0:F0} kbps";
    }

    public static string FormatDuration(TimeSpan ts)
    {
        if (ts.TotalHours >= 1)
            return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
        return $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    public static string FormatEta(TimeSpan? eta)
    {
        if (eta == null) return "--:--:--";
        var ts = eta.Value;
        if (ts.TotalHours >= 1)
            return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
        return $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    public static string FormatTimeSpanForFFmpeg(TimeSpan ts)
    {
        return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}.{ts.Milliseconds:D3}";
    }

    public static TimeSpan? ParseTimeSpan(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();

        // Try HH:MM:SS.mmm or HH:MM:SS or MM:SS
        if (TimeSpan.TryParse(text, out var ts)) return ts;

        // Try seconds
        if (double.TryParse(text, out var seconds)) return TimeSpan.FromSeconds(seconds);

        return null;
    }

    public static string GenerateOutputPath(string inputPath, string outputDir, string extension)
    {
        var name = Path.GetFileNameWithoutExtension(inputPath);
        var dir = string.IsNullOrEmpty(outputDir) ? Path.GetDirectoryName(inputPath) ?? "" : outputDir;
        var outputPath = Path.Combine(dir, $"{name}.{extension}");

        // Avoid overwriting - add suffix if file exists
        int counter = 1;
        while (File.Exists(outputPath))
        {
            outputPath = Path.Combine(dir, $"{name}_{counter}.{extension}");
            counter++;
        }

        return outputPath;
    }
}
