using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.ViewModels;

public partial class ConvertAudioViewModel : ObservableObject
{
    // === Input Files ===
    public ObservableCollection<string> InputFiles { get; } = new();

    // === Output ===
    [ObservableProperty] private string _outputDirectory = App.Settings.DefaultOutputDirectory;
    [ObservableProperty] private int _selectedFormatIndex;
    public ObservableCollection<string> AvailableFormats { get; } = new();

    // Cached format definitions for lookup
    private Dictionary<string, FormatDefinition> _loadedAudioFormats = new();

    // === Audio Options ===
    [ObservableProperty] private int _selectedAudioCodecIndex;
    public ObservableCollection<CodecInfo> AvailableAudioCodecs { get; } = new();

    [ObservableProperty] private string _selectedAudioBitrate = "copy (复制源)";
    [ObservableProperty] private string _selectedSampleRate = "复制源";
    [ObservableProperty] private string _selectedChannels = "复制源";
    [ObservableProperty] private string _volumePercent = "100";

    // === Advanced ===
    [ObservableProperty] private string _trimStart = "";
    [ObservableProperty] private string _trimEnd = "";
    [ObservableProperty] private string _extraParameters = "";

    // === Status ===
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _isBusy;

    // === Static option lists ===
    public string[] AudioBitrates => CodecDefinitions.AudioBitrateOptions;
    public string[] SampleRates => CodecDefinitions.SampleRateOptions;
    public string[] ChannelOptions => CodecDefinitions.ChannelOptions;

    // === Computed ===
    public bool HasFiles => InputFiles.Count > 0;
    public bool IsAutoAudioCodec => SelectedAudioCodecIndex == 0;
    public bool IsAudioCopy => SelectedAudioCodecIndex > 0 && SelectedAudioCodecIndex < AvailableAudioCodecs.Count && 
                                AvailableAudioCodecs[SelectedAudioCodecIndex].FFmpegName == "copy";
    public bool IsAudioEncodingEnabled => SelectedAudioCodecIndex > 0 && !IsAudioCopy;
    public bool CanEditAudioParameters => IsAutoAudioCodec || IsAudioEncodingEnabled;

    public ConvertAudioViewModel()
    {
        InputFiles.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasFiles));
        UpdateAvailableFormats();
    }

    private async void UpdateAvailableFormats()
    {
        AvailableFormats.Clear();
        try
        {
            _loadedAudioFormats = await App.FormatManager.GetAudioFormatsAsync();
            foreach (var fmt in _loadedAudioFormats.Values)
                AvailableFormats.Add(fmt.ToString());
        }
        catch
        {
            // Fallback to hardcoded formats if loading fails
            _loadedAudioFormats = CodecDefinitions.AudioFormats;
            foreach (var fmt in _loadedAudioFormats.Values)
                AvailableFormats.Add(fmt.ToString());
        }

        SelectedFormatIndex = 0;
        UpdateAvailableCodecs();
    }

    private void UpdateAvailableCodecs()
    {
        AvailableAudioCodecs.Clear();

        // Add auto option first
        AvailableAudioCodecs.Add(new CodecInfo(CodecInfo.AUTO_CODEC, "自动选择"));

        var formatKey = GetSelectedFormatKey();
        if (formatKey == null) return;

        if (_loadedAudioFormats.TryGetValue(formatKey, out var afmt))
        {
            foreach (var c in afmt.AudioCodecs) AvailableAudioCodecs.Add(c);
        }

        SelectedAudioCodecIndex = AvailableAudioCodecs.Count > 0 ? 0 : -1;
    }

    private string? GetSelectedFormatKey()
    {
        var keys = CodecDefinitions.AudioFormats.Keys.ToList();
        if (SelectedFormatIndex >= 0 && SelectedFormatIndex < keys.Count)
            return keys[SelectedFormatIndex];
        return null;
    }

    partial void OnSelectedFormatIndexChanged(int value)
    {
        UpdateAvailableCodecs();
    }

    partial void OnSelectedAudioCodecIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsAudioEncodingEnabled));
        OnPropertyChanged(nameof(IsAutoAudioCodec));
        OnPropertyChanged(nameof(IsAudioCopy));
        OnPropertyChanged(nameof(CanEditAudioParameters));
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
        Logger.Info($"Adding {InputFiles.Count} audio files to queue, format: {formatKey}");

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
                Logger.Debug($"Added audio task for: {Path.GetFileName(inputFile)}");
                addedCount++;
            }

            StatusMessage = $"已添加 {addedCount} 个任务到队列";
            Logger.Info($"Successfully added {addedCount} audio tasks to queue");
        }
        catch (Exception ex)
        {
            StatusMessage = $"添加任务失败: {ex.Message}";
            Logger.Error($"Failed to add audio tasks to queue", ex);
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
            Mode = ConversionMode.Audio,
            OutputFormat = formatKey,
            OutputDirectory = OutputDirectory,
        };

        // Audio codec
        if (SelectedAudioCodecIndex >= 0 && SelectedAudioCodecIndex < AvailableAudioCodecs.Count)
        {
            var audioCodec = AvailableAudioCodecs[SelectedAudioCodecIndex].FFmpegName;
            
            // Only set codec if not auto
            if (audioCodec != CodecInfo.AUTO_CODEC)
            {
                opts.AudioCodec = audioCodec;

                if (opts.AudioCodec != "copy")
                {
                    if (SelectedAudioBitrate != "copy (复制源)" && int.TryParse(SelectedAudioBitrate, out var abr))
                        opts.AudioBitrate = abr;

                    if (SelectedSampleRate != "复制源" && int.TryParse(SelectedSampleRate, out var sr))
                        opts.SampleRate = sr;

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

        // Extra params
        if (!string.IsNullOrWhiteSpace(ExtraParameters))
            opts.ExtraParameters = ExtraParameters;

        return opts;
    }
}
