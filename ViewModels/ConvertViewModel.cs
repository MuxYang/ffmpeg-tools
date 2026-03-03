using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.ViewModels;

public partial class ConvertViewModel : ObservableObject
{
    // === Input Files ===
    public ObservableCollection<string> InputFiles { get; } = new();

    // === Output ===
    [ObservableProperty] private string _outputDirectory = App.Settings.DefaultOutputDirectory;
    [ObservableProperty] private int _selectedFormatIndex;
    public ObservableCollection<string> AvailableFormats { get; } = new();

    // Cached format definitions for lookup
    private Dictionary<string, FormatDefinition> _loadedVideoFormats = new();

    // === Video Options ===
    [ObservableProperty] private int _selectedVideoCodecIndex = -1;
    public ObservableCollection<CodecInfo> AvailableVideoCodecs { get; } = new();

    [ObservableProperty] private string _selectedPreset = "copy (不重新编码)";
    [ObservableProperty] private bool _useCrf = true;
    [ObservableProperty] private string _crfValue = "23";
    [ObservableProperty] private string _videoBitrate = "";
    [ObservableProperty] private string _selectedResolution = "原始";
    [ObservableProperty] private string _customWidth = "";
    [ObservableProperty] private string _customHeight = "";
    [ObservableProperty] private string _selectedFrameRate = "原始";
    [ObservableProperty] private string _customFrameRate = "";
    [ObservableProperty] private string _selectedPixelFormat = "自动";

    // === Audio Options ===
    [ObservableProperty] private int _selectedAudioCodecIndex = -1;
    public ObservableCollection<CodecInfo> AvailableAudioCodecs { get; } = new();

    [ObservableProperty] private string _selectedAudioBitrate = "copy (复制源)";
    [ObservableProperty] private string _selectedSampleRate = "复制源";
    [ObservableProperty] private string _selectedChannels = "复制源";
    [ObservableProperty] private string _volumePercent = "100";

    // === Advanced ===
    [ObservableProperty] private string _trimStart = "";
    [ObservableProperty] private string _trimEnd = "";
    [ObservableProperty] private string _selectedHwAccel = "无";
    [ObservableProperty] private string _extraParameters = "";

    // === Status ===
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _isBusy;

    // === Static option lists ===
    public string[] Presets => CodecDefinitions.Presets;
    public string[] Resolutions => CodecDefinitions.Resolutions;
    public string[] FrameRates => CodecDefinitions.FrameRates;
    public string[] PixelFormats => CodecDefinitions.PixelFormats;
    public string[] AudioBitrates => CodecDefinitions.AudioBitrateOptions;
    public string[] SampleRates => CodecDefinitions.SampleRateOptions;
    public string[] ChannelOptions => CodecDefinitions.ChannelOptions;
    public string[] HwAccelOptions => CodecDefinitions.HwAccelOptions;

    // == Computed ===
    public bool HasFiles => InputFiles.Count > 0;
    
    // Check if auto codec is selected (index 0)
    public bool IsAutoVideoCodec => SelectedVideoCodecIndex == 0;
    public bool IsAutoAudioCodec => SelectedAudioCodecIndex == 0;
    
    // Check if copy codec is selected
    public bool IsVideoCopy => SelectedVideoCodecIndex > 0 && SelectedVideoCodecIndex < AvailableVideoCodecs.Count && 
                                AvailableVideoCodecs[SelectedVideoCodecIndex].FFmpegName == "copy";
    public bool IsAudioCopy => SelectedAudioCodecIndex > 0 && SelectedAudioCodecIndex < AvailableAudioCodecs.Count && 
                                AvailableAudioCodecs[SelectedAudioCodecIndex].FFmpegName == "copy";
    
    // Encoding enabled: NOT using copy (index > 0, except auto which is self-contained)
    public bool IsVideoEncodingEnabled => SelectedVideoCodecIndex > 0 && !IsVideoCopy;
    public bool IsAudioEncodingEnabled => SelectedAudioCodecIndex > 0 && !IsAudioCopy;
    
    // Can edit parameters: either auto-select OR encoding is enabled (but NOT copy)
    public bool CanEditVideoParameters => IsAutoVideoCodec || IsVideoEncodingEnabled;
    public bool CanEditAudioParameters => IsAutoAudioCodec || IsAudioEncodingEnabled;
    
    // Additional computed properties
    public bool IsCustomResolution => SelectedResolution == "自定义";
    public bool IsCustomFrameRate => SelectedFrameRate == "自定义";
    public bool IsVideoBitrateMode => BitrateMode is "CBR" or "VBR";
    public bool IsCRFMode => BitrateMode == "CRF";
    public bool IsVBRMode => BitrateMode == "VBR";

    [ObservableProperty] private string _bitrateMode = "CRF"; // CRF, CBR, VBR
    public string[] BitrateModes => ["CRF (恒定质量)", "CBR (固定码率)", "VBR (可变码率)"];

    public ConvertViewModel()
    {
        InputFiles.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasFiles));
        SelectedHwAccel = "auto (自动)";
        UpdateAvailableFormats();
    }

    partial void OnSelectedFormatIndexChanged(int value)
    {
        UpdateAvailableCodecs();
    }

    partial void OnBitrateModeChanged(string value)
    {
        OnPropertyChanged(nameof(IsVideoBitrateMode));
        OnPropertyChanged(nameof(IsCRFMode));
        OnPropertyChanged(nameof(IsVBRMode));
    }

    partial void OnSelectedVideoCodecIndexChanged(int oldValue, int newValue)
    {
        // When switching to copy codec, reset preset to copy
        if (newValue >= 0 && newValue < AvailableVideoCodecs.Count && 
            AvailableVideoCodecs[newValue].FFmpegName == "copy")
        {
            SelectedPreset = "copy (不重新编码)";
        }

        OnPropertyChanged(nameof(IsVideoEncodingEnabled));
        OnPropertyChanged(nameof(IsAutoVideoCodec));
        OnPropertyChanged(nameof(IsVideoCopy));
        OnPropertyChanged(nameof(CanEditVideoParameters));
    }

    partial void OnSelectedAudioCodecIndexChanged(int oldValue, int newValue)
    {
        OnPropertyChanged(nameof(IsAudioEncodingEnabled));
        OnPropertyChanged(nameof(IsAutoAudioCodec));
        OnPropertyChanged(nameof(IsAudioCopy));
        OnPropertyChanged(nameof(CanEditAudioParameters));
    }

    partial void OnUseCrfChanged(bool value)
    {
        OnPropertyChanged(nameof(IsVideoBitrateMode));
    }

    partial void OnSelectedResolutionChanged(string value)
    {
        OnPropertyChanged(nameof(IsCustomResolution));
    }

    partial void OnSelectedFrameRateChanged(string value)
    {
        OnPropertyChanged(nameof(IsCustomFrameRate));
    }

    private async void UpdateAvailableFormats()
    {
        AvailableFormats.Clear();
        try
        {
            _loadedVideoFormats = await App.FormatManager.GetVideoFormatsAsync();
            foreach (var fmt in _loadedVideoFormats.Values)
                AvailableFormats.Add(fmt.ToString());
        }
        catch
        {
            // Fallback to hardcoded formats if loading fails
            _loadedVideoFormats = CodecDefinitions.VideoFormats;
            foreach (var fmt in _loadedVideoFormats.Values)
                AvailableFormats.Add(fmt.ToString());
        }

        SelectedFormatIndex = 0;
        UpdateAvailableCodecs();
    }

    private void UpdateAvailableCodecs()
    {
        AvailableVideoCodecs.Clear();
        AvailableAudioCodecs.Clear();

        // Add auto option first
        AvailableVideoCodecs.Add(new CodecInfo(CodecInfo.AUTO_CODEC, "自动选择"));
        AvailableAudioCodecs.Add(new CodecInfo(CodecInfo.AUTO_CODEC, "自动选择"));

        var formatKey = GetSelectedFormatKey();
        if (formatKey == null) return;

        if (_loadedVideoFormats.TryGetValue(formatKey, out var vfmt))
        {
            foreach (var c in vfmt.VideoCodecs) AvailableVideoCodecs.Add(c);
            foreach (var c in vfmt.AudioCodecs) AvailableAudioCodecs.Add(c);
        }

        // Default to auto (index 0)
        SelectedVideoCodecIndex = AvailableVideoCodecs.Count > 0 ? 0 : -1;
        SelectedAudioCodecIndex = AvailableAudioCodecs.Count > 0 ? 0 : -1;
    }

    private string? GetSelectedFormatKey()
    {
        var keys = CodecDefinitions.VideoFormats.Keys.ToList();
        if (SelectedFormatIndex >= 0 && SelectedFormatIndex < keys.Count)
            return keys[SelectedFormatIndex];
        return null;
    }

    [RelayCommand]
    private void RemoveFile(string path)
    {
        InputFiles.Remove(path);
    }

    [RelayCommand]
    private void ClearFiles()
    {
        InputFiles.Clear();
    }

    [RelayCommand]
    private async Task AddToQueue()
    {
        if (InputFiles.Count == 0)
        {
            StatusMessage = "请先添加文件";
            return;
        }

        var formatKey = GetSelectedFormatKey();
        if (formatKey == null)
        {
            StatusMessage = "请选择输出格式";
            return;
        }

        IsBusy = true;
        StatusMessage = "正在添加任务...";
        Logger.Info($"Adding {InputFiles.Count} files to queue, format: {formatKey}");

        try
        {
            int addedCount = 0;
            foreach (var inputFile in InputFiles.ToList())
            {
                var options = BuildOptions(formatKey);
                var outputPath = FormatUtils.GenerateOutputPath(inputFile, OutputDirectory, formatKey);

                var task = new ConversionTask
                {
                    InputPath = inputFile,
                    OutputPath = outputPath,
                    Options = options,
                    CommandLine = App.FFmpeg.BuildArguments(inputFile, outputPath, options),
                };

                await App.TaskManager.AddTaskAsync(task);
                Logger.Debug($"Added task for: {Path.GetFileName(inputFile)}");
                addedCount++;
            }

            StatusMessage = $"已添加 {addedCount} 个任务到队列";
            Logger.Info($"Successfully added {addedCount} tasks to queue");
        }
        catch (Exception ex)
        {
            StatusMessage = $"添加任务失败: {ex.Message}";
            Logger.Error($"Failed to add tasks to queue", ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task StartProcessing()
    {
        await AddToQueue();
        if (App.TaskManager.PendingCount > 0)
        {
            await App.TaskManager.StartAllPendingAsync();
            StatusMessage = "开始转换...";
            await App.NavigateToTaskListAsync();
        }
    }

    private ConversionOptions BuildOptions(string formatKey)
    {
        var opts = new ConversionOptions
        {
            Mode = ConversionMode.Video,
            OutputFormat = formatKey,
            OutputDirectory = OutputDirectory,
        };

        // Video codec
        if (SelectedVideoCodecIndex >= 0 && SelectedVideoCodecIndex < AvailableVideoCodecs.Count)
        {
            var videoCodec = AvailableVideoCodecs[SelectedVideoCodecIndex].FFmpegName;
            
            // Only set codec if not auto
            if (videoCodec != CodecInfo.AUTO_CODEC)
            {
                opts.VideoCodec = videoCodec;

                if (opts.VideoCodec != "copy")
                {
                    opts.Preset = SelectedPreset;

                    if (IsCRFMode && int.TryParse(CrfValue, out var crf))
                        opts.Crf = crf;
                    else if (IsVideoBitrateMode && int.TryParse(VideoBitrate, out var vbr))
                        opts.VideoBitrate = vbr;

                    // Resolution
                    if (SelectedResolution == "自定义")
                    {
                        if (int.TryParse(CustomWidth, out var w) && int.TryParse(CustomHeight, out var h))
                            opts.Resolution = $"{w}x{h}";
                    }
                    else if (SelectedResolution != "原始")
                    {
                        opts.Resolution = SelectedResolution;
                    }

                    // Frame rate
                    if (SelectedFrameRate == "自定义")
                    {
                        if (double.TryParse(CustomFrameRate, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var fr))
                            opts.FrameRate = fr;
                    }
                    else if (SelectedFrameRate != "原始")
                    {
                        if (double.TryParse(SelectedFrameRate, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var fr))
                            opts.FrameRate = fr;
                    }

                    // Pixel format
                    if (SelectedPixelFormat != "自动")
                        opts.PixelFormat = SelectedPixelFormat;
                }
            }
        }

        // Audio codec
        if (SelectedAudioCodecIndex >= 0 && SelectedAudioCodecIndex < AvailableAudioCodecs.Count)
        {
            var audioCodec = AvailableAudioCodecs[SelectedAudioCodecIndex].FFmpegName;
            
            // For auto mode, apply parameters without setting the codec
            if (audioCodec == CodecInfo.AUTO_CODEC)
            {
                // In auto mode, still apply audio parameters if provided
                if (SelectedAudioBitrate != "" && SelectedAudioBitrate != "copy (复制源)" && int.TryParse(SelectedAudioBitrate, out var abr))
                    opts.AudioBitrate = abr;

                if (SelectedSampleRate != "" && SelectedSampleRate != "复制源" && int.TryParse(SelectedSampleRate, out var sr))
                    opts.SampleRate = sr;

                if (SelectedChannels != "" && SelectedChannels != "复制源")
                {
                    var ch = CodecDefinitions.ParseChannels(SelectedChannels);
                    if (ch > 0) opts.AudioChannels = ch;
                }

                if (double.TryParse(VolumePercent, out var vol))
                    opts.Volume = vol / 100.0;
            }
            else
            {
                opts.AudioCodec = audioCodec;

                if (opts.AudioCodec != "copy")
                {
                    // Audio bitrate (skip copy mode)
                    if (SelectedAudioBitrate != "copy (复制源)" && int.TryParse(SelectedAudioBitrate, out var abr))
                        opts.AudioBitrate = abr;

                    // Sample rate (skip copy mode)
                    if (SelectedSampleRate != "复制源" && int.TryParse(SelectedSampleRate, out var sr))
                        opts.SampleRate = sr;

                    // Channels (skip copy mode)
                    if (SelectedChannels != "复制源")
                    {
                        var ch = CodecDefinitions.ParseChannels(SelectedChannels);
                        if (ch > 0) opts.AudioChannels = ch;
                    }

                    if (double.TryParse(VolumePercent, out var vol))
                        opts.Volume = vol / 100.0;
                }
            }
        }

        // Trim
        opts.StartTime = FormatUtils.ParseTimeSpan(TrimStart);
        opts.EndTime = FormatUtils.ParseTimeSpan(TrimEnd);

        // HW Acceleration
        opts.HardwareAcceleration = CodecDefinitions.ParseHwAccel(SelectedHwAccel);

        // Extra params
        if (!string.IsNullOrWhiteSpace(ExtraParameters))
            opts.ExtraParameters = ExtraParameters;

        return opts;
    }
}
