using System.Diagnostics;
using System.Globalization;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.Services;

public class ConversionProgress
{
    public double Progress { get; set; }
    public TimeSpan CurrentTime { get; set; }
    public double Speed { get; set; }
    public long OutputSize { get; set; }
}

public class FFmpegService
{
    public string FFmpegPath { get; set; } = "ffmpeg";
    private List<string>? _cachedFormats;
    private List<string>? _cachedVideoCodecs;
    private List<string>? _cachedAudioCodecs;

    /// <summary>
    /// Clears all cached format/codec data. Call when FFmpegPath changes.
    /// </summary>
    public void ClearCache()
    {
        _cachedFormats = null;
        _cachedVideoCodecs = null;
        _cachedAudioCodecs = null;
    }

    /// <summary>
    /// Builds the ffmpeg arguments from conversion options.
    /// Extra parameters override conflicting base args.
    /// </summary>
    public string BuildArguments(string inputPath, string outputPath, ConversionOptions options)
    {
        var args = new List<string>();

        // Overwrite output
        args.Add("-y");

        // Hardware acceleration (must be before -i)
        var hwAccel = options.HardwareAcceleration;
        if (!string.IsNullOrEmpty(hwAccel) && hwAccel != "none")
        {
            args.Add("-hwaccel");
            args.Add(hwAccel);
        }

        // Trim start (before -i for input seeking - faster)
        if (options.StartTime.HasValue)
        {
            args.Add("-ss");
            args.Add(FormatUtils.FormatTimeSpanForFFmpeg(options.StartTime.Value));
        }

        // Input
        args.Add("-i");
        args.Add($"\"{inputPath}\"");

        // Trim end / duration
        if (options.EndTime.HasValue)
        {
            if (options.StartTime.HasValue)
            {
                var duration = options.EndTime.Value - options.StartTime.Value;
                if (duration > TimeSpan.Zero)
                {
                    args.Add("-t");
                    args.Add(FormatUtils.FormatTimeSpanForFFmpeg(duration));
                }
            }
            else
            {
                args.Add("-to");
                args.Add(FormatUtils.FormatTimeSpanForFFmpeg(options.EndTime.Value));
            }
        }

        // --- Video ---
        if (options.Mode == ConversionMode.Audio)
        {
            args.Add("-vn");
        }
        else
        {
            // Only specify codec if explicitly set (skip auto selection)
            if (!string.IsNullOrEmpty(options.VideoCodec))
            {
                args.Add("-c:v");
                args.Add(options.VideoCodec);

                if (options.VideoCodec != "copy")
                {
                    if (options.Crf.HasValue)
                    {
                        args.Add("-crf");
                        args.Add(options.Crf.Value.ToString());
                    }

                    if (options.VideoBitrate.HasValue && options.VideoBitrate > 0)
                    {
                        args.Add("-b:v");
                        args.Add($"{options.VideoBitrate}k");
                    }

                    if (!string.IsNullOrEmpty(options.Preset))
                    {
                        args.Add("-preset");
                        args.Add(options.Preset);
                    }

                    if (!string.IsNullOrEmpty(options.Resolution) && options.Resolution != "原始")
                    {
                    args.Add("-s");
                    args.Add(options.Resolution);
                }

                if (options.FrameRate.HasValue && options.FrameRate > 0)
                {
                    args.Add("-r");
                    args.Add(options.FrameRate.Value.ToString(CultureInfo.InvariantCulture));
                }

                if (!string.IsNullOrEmpty(options.PixelFormat) && options.PixelFormat != "自动")
                {
                    args.Add("-pix_fmt");
                    args.Add(options.PixelFormat);
                }

                if (!string.IsNullOrEmpty(options.AspectRatio))
                {
                    args.Add("-aspect");
                    args.Add(options.AspectRatio);
                }
                }
            }
        }

        // --- Audio ---
        // Only specify codec if explicitly set (skip auto selection)
        if (!string.IsNullOrEmpty(options.AudioCodec))
        {
            args.Add("-c:a");
            args.Add(options.AudioCodec);

            if (options.AudioCodec != "copy")
            {
                if (options.AudioBitrate.HasValue && options.AudioBitrate > 0)
                {
                    args.Add("-b:a");
                    args.Add($"{options.AudioBitrate}k");
                }

                if (options.SampleRate.HasValue && options.SampleRate > 0)
                {
                    args.Add("-ar");
                    args.Add(options.SampleRate.Value.ToString());
                }

                if (options.AudioChannels.HasValue && options.AudioChannels > 0)
                {
                    args.Add("-ac");
                    args.Add(options.AudioChannels.Value.ToString());
                }

                if (options.Volume.HasValue && Math.Abs(options.Volume.Value - 1.0) > 0.01)
                {
                    args.Add("-af");
                    args.Add($"volume={options.Volume.Value.ToString(CultureInfo.InvariantCulture)}");
                }
            }
        }

        // Progress output
        args.Add("-progress");
        args.Add("pipe:1");
        args.Add("-stats_period");
        args.Add("0.5");

        // Apply extra parameters (override conflicts)
        if (!string.IsNullOrWhiteSpace(options.ExtraParameters))
        {
            MergeExtraParameters(args, options.ExtraParameters);
        }

        // Output
        args.Add($"\"{outputPath}\"");

        return string.Join(" ", args);
    }

    /// <summary>
    /// Merge user's extra parameters, replacing any conflicting flags in the base args.
    /// </summary>
    private static void MergeExtraParameters(List<string> baseArgs, string extraParams)
    {
        var tokens = Tokenize(extraParams);
        var extraFlags = new Dictionary<string, List<string>>();
        var currentFlag = (string?)null;

        foreach (var token in tokens)
        {
            if (token.StartsWith('-'))
            {
                currentFlag = token;
                extraFlags[currentFlag] = new List<string>();
            }
            else if (currentFlag != null)
            {
                extraFlags[currentFlag].Add(token);
            }
        }

        // Remove conflicting base args (before the output path, which is last)
        foreach (var flag in extraFlags.Keys)
        {
            for (int i = baseArgs.Count - 2; i >= 0; i--)
            {
                if (baseArgs[i] == flag)
                {
                    // Remove flag and its values
                    baseArgs.RemoveAt(i);
                    while (i < baseArgs.Count && !baseArgs[i].StartsWith('-') && !baseArgs[i].StartsWith('"'))
                    {
                        baseArgs.RemoveAt(i);
                    }
                    break;
                }
            }
        }

        // Insert extra params before -progress (or at end before output)
        var insertIdx = baseArgs.Count;
        for (int i = 0; i < baseArgs.Count; i++)
        {
            if (baseArgs[i] == "-progress")
            {
                insertIdx = i;
                break;
            }
        }

        foreach (var (flag, values) in extraFlags)
        {
            baseArgs.Insert(insertIdx++, flag);
            foreach (var val in values)
                baseArgs.Insert(insertIdx++, val);
        }
    }

    private static List<string> Tokenize(string input)
    {
        var tokens = new List<string>();
        var current = "";
        bool inQuotes = false;

        foreach (var ch in input)
        {
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                current += ch;
            }
            else if (ch == ' ' && !inQuotes)
            {
                if (current.Length > 0)
                {
                    tokens.Add(current);
                    current = "";
                }
            }
            else
            {
                current += ch;
            }
        }

        if (current.Length > 0) tokens.Add(current);
        return tokens;
    }

    /// <summary>
    /// Runs FFmpeg conversion, parsing progress from stdout (-progress pipe:1).
    /// </summary>
    public async Task RunConversionAsync(
        string arguments,
        TimeSpan? totalDuration,
        Action<ConversionProgress> onProgress,
        CancellationToken ct)
    {
        await RunConversionInternalAsync(arguments, totalDuration, onProgress, ct);
    }

    private async Task RunConversionInternalAsync(
        string arguments,
        TimeSpan? totalDuration,
        Action<ConversionProgress> onProgress,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = FFmpegPath,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        Logger.Debug($"Executing FFmpeg: {FFmpegPath} {arguments}");

        using var process = new Process { StartInfo = psi };

        var errorOutput = new System.Text.StringBuilder();

        process.Start();

        // Register immediate process killing when cancellation is requested
        using var killRegistration = ct.Register(() =>
        {
            try
            {
                process.Kill(true);
                Logger.Debug($"FFmpeg process killed (PID: {process.Id})");
            }
            catch (Exception ex)
            {
                Logger.Debug($"Failed to kill FFmpeg process: {ex.Message}");
            }
        });

        // Read stderr in background to prevent deadlocks and capture errors
        var errorTask = Task.Run(async () =>
        {
            var reader = process.StandardError;
            var buffer = new char[4096];
            int read;
            while ((read = await reader.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                errorOutput.Append(buffer, 0, read);
            }
        }, ct);

        // Parse progress from stdout
        var progressData = new Dictionary<string, string>();
        var reader = process.StandardOutput;
        string? line;

        try
        {
            while ((line = await reader.ReadLineAsync(ct)) != null)
            {
                if (ct.IsCancellationRequested)
                {
                    throw new OperationCanceledException(ct);
                }

                var eqIdx = line.IndexOf('=');
                if (eqIdx > 0)
                {
                    var key = line[..eqIdx].Trim();
                    var value = line[(eqIdx + 1)..].Trim();
                    progressData[key] = value;

                    if (key == "progress")
                    {
                        var cp = ParseProgressBlock(progressData, totalDuration);
                        if (cp != null) onProgress(cp);
                        progressData.Clear();
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Ensure process is killed even if not already
            try { process.Kill(true); } catch { }
            throw;
        }

        await process.WaitForExitAsync(ct);
        await errorTask;

        var errorText = errorOutput.ToString();
        if (process.ExitCode != 0 && !ct.IsCancellationRequested)
        {
            var lastLines = GetLastLines(errorText, 5);
            // Check for specific stream count errors that can be retried
            if (errorText.Contains("Exactly one video stream", StringComparison.OrdinalIgnoreCase) ||
                errorText.Contains("Exactly one audio stream", StringComparison.OrdinalIgnoreCase))
            {
                throw new FFmpegRetryableException($"FFmpeg 错误（可重试）: {lastLines}", errorText);
            }
            throw new Exception($"FFmpeg 退出码 {process.ExitCode}: {lastLines}");
        }
    }

    public class FFmpegRetryableException : Exception
    {
        public string FullErrorOutput { get; }

        public FFmpegRetryableException(string message, string fullError) : base(message)
        {
            FullErrorOutput = fullError;
        }
    }

    private static ConversionProgress? ParseProgressBlock(Dictionary<string, string> data, TimeSpan? totalDuration)
    {
        var progress = new ConversionProgress();

        // Parse out_time
        if (data.TryGetValue("out_time_us", out var timeUs) && long.TryParse(timeUs, out var us) && us > 0)
        {
            progress.CurrentTime = TimeSpan.FromMicroseconds(us);
        }
        else if (data.TryGetValue("out_time", out var timeStr))
        {
            if (TimeSpan.TryParse(timeStr, out var t))
                progress.CurrentTime = t;
        }

        // Parse speed
        if (data.TryGetValue("speed", out var speedStr))
        {
            speedStr = speedStr.TrimEnd('x', 'X', ' ');
            if (double.TryParse(speedStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var spd))
                progress.Speed = spd;
        }

        // Parse total_size
        if (data.TryGetValue("total_size", out var sizeStr) && long.TryParse(sizeStr, out var size))
        {
            progress.OutputSize = size;
        }

        // Calculate progress percentage
        if (totalDuration.HasValue && totalDuration.Value.TotalSeconds > 0)
        {
            progress.Progress = Math.Clamp(
                progress.CurrentTime.TotalSeconds / totalDuration.Value.TotalSeconds, 0, 1);
        }

        return progress;
    }

    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = FFmpegPath,
                Arguments = "-version",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            Logger.Debug($"Executing FFmpeg: {FFmpegPath} -version");
            using var p = Process.Start(psi);
            if (p == null) return false;
            await p.WaitForExitAsync();
            return p.ExitCode == 0;
        }
        catch { return false; }
    }

    /// <summary>
    /// Gets supported output formats from ffmpeg (cached).
    /// </summary>
    public async Task<List<string>> GetSupportedFormatsAsync()
    {
        if (_cachedFormats != null)
            return _cachedFormats;

        var formats = new List<string>();
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = FFmpegPath,
                Arguments = "-formats",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            Logger.Debug($"Executing FFmpeg: {FFmpegPath} -formats");
            using var p = Process.Start(psi);
            if (p == null) return (_cachedFormats = formats);

            var output = await p.StandardOutput.ReadToEndAsync();
            await p.WaitForExitAsync();

            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = line.Trim();
                // Format: " E.... = name"
                if (trimmed.Length > 7 && trimmed[0] == 'E')
                {
                    var parts = trimmed[2..].Split(new[] { '=', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        formats.Add(parts[0]);
                    }
                }
            }
        }
        catch { }
        return (_cachedFormats = formats);
    }

    /// <summary>
    /// Gets supported video codecs from ffmpeg (cached).
    /// </summary>
    public async Task<List<string>> GetSupportedVideoCodecsAsync()
    {
        return _cachedVideoCodecs ??= await GetCodecsAsync('V');
    }

    /// <summary>
    /// Gets supported audio codecs from ffmpeg (cached).
    /// </summary>
    public async Task<List<string>> GetSupportedAudioCodecsAsync()
    {
        return _cachedAudioCodecs ??= await GetCodecsAsync('A');
    }

    private async Task<List<string>> GetCodecsAsync(char type)
    {
        var codecs = new List<string> { "copy" }; // Always add copy option
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = FFmpegPath,
                Arguments = "-codecs",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            Logger.Debug($"Executing FFmpeg: {FFmpegPath} -codecs");
            using var p = Process.Start(psi);
            if (p == null) return codecs;

            var output = await p.StandardOutput.ReadToEndAsync();
            await p.WaitForExitAsync();

            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = line.Trim();
                // Format: " ..EA.... codec_name"
                if (trimmed.Length > 10 && trimmed[1] == type)
                {
                    var parts = trimmed[2..].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 0)
                    {
                        codecs.Add(parts[0]);
                    }
                }
            }
        }
        catch { }
        return codecs;
    }

    private static string GetLastLines(string text, int count)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var start = Math.Max(0, lines.Length - count);
        return string.Join("\n", lines[start..]);
    }
}
