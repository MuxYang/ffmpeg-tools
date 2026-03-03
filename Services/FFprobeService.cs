using System.Diagnostics;
using System.Text.Json;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.Services;

public class FFprobeService
{
    public string FFprobePath { get; set; } = "ffprobe";

    public async Task<MediaInfo?> GetMediaInfoAsync(string filePath, CancellationToken ct = default)
    {
        var args = $"-v quiet -print_format json -show_format -show_streams \"{filePath}\"";

        var psi = new ProcessStartInfo
        {
            FileName = FFprobePath,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        Logger.Debug($"Executing FFprobe: {FFprobePath} {args}");
        using var process = new Process { StartInfo = psi };
        process.Start();

        var jsonOutput = await process.StandardOutput.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(jsonOutput))
            return null;

        return ParseJson(jsonOutput, filePath);
    }

    private static MediaInfo? ParseJson(string json, string filePath)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var info = new MediaInfo
            {
                FilePath = filePath,
                FileName = Path.GetFileName(filePath),
            };

            try { info.FileSize = new FileInfo(filePath).Length; } catch { }

            // Parse format
            if (root.TryGetProperty("format", out var format))
            {
                info.Format.FormatName = format.GetStringProp("format_name");
                info.Format.FormatLongName = format.GetStringProp("format_long_name");
                info.Format.StreamCount = format.GetIntProp("nb_streams");

                if (double.TryParse(format.GetStringProp("duration"), System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var dur))
                    info.Format.Duration = TimeSpan.FromSeconds(dur);

                if (long.TryParse(format.GetStringProp("bit_rate"), out var br))
                    info.Format.Bitrate = br;

                if (long.TryParse(format.GetStringProp("size"), out var sz))
                    info.Format.Size = sz;

                // Parse tags/metadata
                if (format.TryGetProperty("tags", out var tags))
                {
                    foreach (var tag in tags.EnumerateObject())
                        info.Metadata[tag.Name] = tag.Value.GetString() ?? "";
                }
            }

            // Parse streams
            if (root.TryGetProperty("streams", out var streams))
            {
                foreach (var stream in streams.EnumerateArray())
                {
                    var si = new StreamInfo
                    {
                        Index = stream.GetIntProp("index"),
                        CodecType = stream.GetStringProp("codec_type"),
                        CodecName = stream.GetStringProp("codec_name"),
                        CodecLongName = stream.GetStringProp("codec_long_name"),
                        Profile = stream.GetStringPropOrNull("profile"),
                    };

                    // Video specific
                    if (si.CodecType == "video")
                    {
                        si.Width = stream.GetIntPropOrNull("width");
                        si.Height = stream.GetIntPropOrNull("height");
                        si.PixelFormat = stream.GetStringPropOrNull("pix_fmt");
                        si.DisplayAspectRatio = stream.GetStringPropOrNull("display_aspect_ratio");

                        var rFrameRate = stream.GetStringPropOrNull("r_frame_rate");
                        if (rFrameRate != null)
                        {
                            var parts = rFrameRate.Split('/');
                            if (parts.Length == 2 && double.TryParse(parts[0], out var num) && double.TryParse(parts[1], out var den) && den > 0)
                                si.FrameRate = num / den;
                        }

                        var nbFrames = stream.GetStringPropOrNull("nb_frames");
                        if (long.TryParse(nbFrames, out var nf)) si.TotalFrames = nf;
                    }

                    // Audio specific
                    if (si.CodecType == "audio")
                    {
                        if (int.TryParse(stream.GetStringPropOrNull("sample_rate"), out var sr))
                            si.SampleRate = sr;
                        si.Channels = stream.GetIntPropOrNull("channels");
                        si.ChannelLayout = stream.GetStringPropOrNull("channel_layout");
                        si.SampleFormat = stream.GetStringPropOrNull("sample_fmt");
                    }

                    // Common
                    var bitrateStr = stream.GetStringPropOrNull("bit_rate");
                    if (long.TryParse(bitrateStr, out var sbr)) si.Bitrate = sbr;

                    var durStr = stream.GetStringPropOrNull("duration");
                    if (double.TryParse(durStr, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var sdur))
                        si.Duration = TimeSpan.FromSeconds(sdur);

                    // Tags
                    if (stream.TryGetProperty("tags", out var stags))
                    {
                        foreach (var t in stags.EnumerateObject())
                        {
                            si.Tags[t.Name] = t.Value.GetString() ?? "";
                            if (t.Name.Equals("language", StringComparison.OrdinalIgnoreCase))
                                si.Language = t.Value.GetString();
                            if (t.Name.Equals("title", StringComparison.OrdinalIgnoreCase))
                                si.Title = t.Value.GetString();
                        }
                    }

                    info.Streams.Add(si);
                }
            }

            return info;
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = FFprobePath,
                Arguments = "-version",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            Logger.Debug($"Executing FFprobe: {FFprobePath} -version");
            using var p = Process.Start(psi);
            if (p == null) return false;
            await p.WaitForExitAsync();
            return p.ExitCode == 0;
        }
        catch { return false; }
    }
}

// Extension methods for JsonElement parsing
internal static class JsonElementExtensions
{
    public static string GetStringProp(this JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var prop))
            return prop.GetString() ?? "";
        return "";
    }

    public static string? GetStringPropOrNull(this JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var prop))
            return prop.GetString();
        return null;
    }

    public static int GetIntProp(this JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.Number) return prop.GetInt32();
            if (int.TryParse(prop.GetString(), out var v)) return v;
        }
        return 0;
    }

    public static int? GetIntPropOrNull(this JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.Number) return prop.GetInt32();
            if (int.TryParse(prop.GetString(), out var v)) return v;
        }
        return null;
    }
}
