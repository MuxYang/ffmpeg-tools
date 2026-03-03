using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.ViewModels;

public partial class MergeViewModel : ObservableObject
{
    // === Input Files ===
    public ObservableCollection<string> InputFiles { get; } = new();

    // === Output ===
    [ObservableProperty] private string _outputPath = "";
    [ObservableProperty] private int _selectedFormatIndex;
    public ObservableCollection<string> AvailableFormats { get; } = new();

    // === Video Options ===
    [ObservableProperty] private int _selectedVideoCodecIndex = -1;
    public ObservableCollection<CodecInfo> AvailableVideoCodecs { get; } = new();

    // === Audio Options ===
    [ObservableProperty] private int _selectedAudioCodecIndex = -1;
    public ObservableCollection<CodecInfo> AvailableAudioCodecs { get; } = new();

    // Cached format definitions for lookup
    private Dictionary<string, FormatDefinition> _loadedVideoFormats = new();

    // === Status ===
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _isBusy;

    // === Computed ===
    public bool HasFiles => InputFiles.Count > 0;
    public bool IsAutoVideoCodec => SelectedVideoCodecIndex == 0;
    public bool IsAutoAudioCodec => SelectedAudioCodecIndex == 0;
    public bool IsVideoCopy => SelectedVideoCodecIndex > 0 && SelectedVideoCodecIndex < AvailableVideoCodecs.Count && 
                                AvailableVideoCodecs[SelectedVideoCodecIndex].FFmpegName == "copy";
    public bool IsAudioCopy => SelectedAudioCodecIndex > 0 && SelectedAudioCodecIndex < AvailableAudioCodecs.Count && 
                                AvailableAudioCodecs[SelectedAudioCodecIndex].FFmpegName == "copy";

    public MergeViewModel()
    {
        InputFiles.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasFiles));
        UpdateAvailableFormats();
    }

    partial void OnSelectedFormatIndexChanged(int value)
    {
        UpdateAvailableCodecs();
    }

    partial void OnSelectedVideoCodecIndexChanged(int oldValue, int newValue)
    {
        OnPropertyChanged(nameof(IsAutoVideoCodec));
        OnPropertyChanged(nameof(IsVideoCopy));
    }

    partial void OnSelectedAudioCodecIndexChanged(int oldValue, int newValue)
    {
        OnPropertyChanged(nameof(IsAutoAudioCodec));
        OnPropertyChanged(nameof(IsAudioCopy));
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
        if (InputFiles.Count < 2)
        {
            StatusMessage = "请至少添加2个文件用于合并";
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputPath))
        {
            StatusMessage = "请设置输出文件路径";
            return;
        }

        if (SelectedFormatIndex < 0 || SelectedFormatIndex >= AvailableFormats.Count)
        {
            StatusMessage = "请选择输出格式";
            return;
        }

        IsBusy = true;
        StatusMessage = "正在添加任务...";
        Logger.Info($"Adding merge task with {InputFiles.Count} files to: {OutputPath}");

        try
        {
            var concatDemuxer = Path.Combine(Path.GetTempPath(), $"ffmpeg_concat_{Guid.NewGuid()}.txt");
            
            // Build concat demuxer file
            var concatContent = string.Join("\n", InputFiles.Select(f => $"file '{f}'"));
            await File.WriteAllTextAsync(concatDemuxer, concatContent);

            var options = new ConversionOptions
            {
                Mode = ConversionMode.Video,
                OutputFormat = GetSelectedFormatKey() ?? AvailableFormats[SelectedFormatIndex],
            };

            // Get selected codecs
            if (SelectedVideoCodecIndex >= 0 && SelectedVideoCodecIndex < AvailableVideoCodecs.Count)
            {
                var videoCodec = AvailableVideoCodecs[SelectedVideoCodecIndex].FFmpegName;
                if (videoCodec != CodecInfo.AUTO_CODEC)
                    options.VideoCodec = videoCodec;
            }

            if (SelectedAudioCodecIndex >= 0 && SelectedAudioCodecIndex < AvailableAudioCodecs.Count)
            {
                var audioCodec = AvailableAudioCodecs[SelectedAudioCodecIndex].FFmpegName;
                if (audioCodec != CodecInfo.AUTO_CODEC)
                    options.AudioCodec = audioCodec;
            }

            // Build command for concat demuxer
            var commandLine = BuildMergeCommand(concatDemuxer);
            
            var task = new ConversionTask
            {
                InputPath = string.Join(" + ", InputFiles.Select(Path.GetFileName)),
                OutputPath = OutputPath,
                Options = options,
                CommandLine = commandLine,
            };

            await App.TaskManager.AddTaskAsync(task);
            Logger.Debug($"Added merge task to queue");

            StatusMessage = $"已添加合并任务到队列";
            Logger.Info($"Successfully added merge task to queue");
        }
        catch (Exception ex)
        {
            StatusMessage = $"添加任务失败: {ex.Message}";
            Logger.Error($"Failed to add merge task", ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string BuildMergeCommand(string concatDemuxerPath)
    {
        var videoCodec = "copy";
        var audioCodec = "copy";

        // Get selected video codec
        if (SelectedVideoCodecIndex >= 0 && SelectedVideoCodecIndex < AvailableVideoCodecs.Count)
        {
            var codec = AvailableVideoCodecs[SelectedVideoCodecIndex].FFmpegName;
            if (codec != CodecInfo.AUTO_CODEC)
                videoCodec = codec;
        }

        // Get selected audio codec
        if (SelectedAudioCodecIndex >= 0 && SelectedAudioCodecIndex < AvailableAudioCodecs.Count)
        {
            var codec = AvailableAudioCodecs[SelectedAudioCodecIndex].FFmpegName;
            if (codec != CodecInfo.AUTO_CODEC)
                audioCodec = codec;
        }

        return $"-f concat -safe 0 -i \"{concatDemuxerPath}\" -c:v {videoCodec} -c:a {audioCodec} -y \"{OutputPath}\"";
    }

    [RelayCommand]
    private async Task StartProcessing()
    {
        await AddToQueue();
        if (App.TaskManager.PendingCount > 0)
        {
            await App.TaskManager.StartAllPendingAsync();
            StatusMessage = "开始合并...";
            await App.NavigateToTaskListAsync();
        }
    }
}
