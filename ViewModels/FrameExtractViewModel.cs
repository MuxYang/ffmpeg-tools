using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.ViewModels;

public partial class FrameExtractViewModel : ObservableObject
{
    // === Input Files ===
    public ObservableCollection<string> InputFiles { get; } = new();

    // === Output ===
    [ObservableProperty] private string _outputDirectory = App.Settings.DefaultOutputDirectory;

    // === Extraction Mode ===
    [ObservableProperty] private int _modeIndex; // 0=every N seconds, 1=total N frames
    [ObservableProperty] private string _intervalSeconds = "5"; // For mode 0
    [ObservableProperty] private string _totalFrames = "10"; // For mode 1

    // === Image Format ===
    [ObservableProperty] private int _selectedImageFormatIndex; // 0=jpg, 1=png
    public ObservableCollection<string> ImageFormats { get; } = new();

    // === Status ===
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _isBusy;

    // === Computed ===
    public bool HasFiles => InputFiles.Count > 0;
    public bool IsIntervalMode => ModeIndex == 0;
    public bool IsTotalFramesMode => ModeIndex == 1;

    public FrameExtractViewModel()
    {
        InputFiles.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasFiles));
        InitializeImageFormats();
    }

    private void InitializeImageFormats()
    {
        ImageFormats.Clear();
        ImageFormats.Add("jpg");
        ImageFormats.Add("png");
        SelectedImageFormatIndex = 0;
    }

    partial void OnModeIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsIntervalMode));
        OnPropertyChanged(nameof(IsTotalFramesMode));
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

        if (string.IsNullOrWhiteSpace(OutputDirectory))
        {
            StatusMessage = "请设置输出目录";
            return;
        }

        if ((IsIntervalMode && !double.TryParse(IntervalSeconds, out _)) ||
            (IsTotalFramesMode && !int.TryParse(TotalFrames, out _)))
        {
            StatusMessage = "请输入有效的数值";
            return;
        }

        IsBusy = true;
        StatusMessage = "正在添加任务...";
        Logger.Info($"Adding {InputFiles.Count} frame extraction tasks");

        try
        {
            int addedCount = 0;
            string imageFormat = ImageFormats[SelectedImageFormatIndex];

            foreach (var inputFile in InputFiles.ToList())
            {
                string outputDir = Path.Combine(OutputDirectory, Path.GetFileNameWithoutExtension(inputFile));
                Directory.CreateDirectory(outputDir);

                string commandLine = BuildFrameExtractionCommand(inputFile, outputDir, imageFormat);

                var options = new ConversionOptions
                {
                    Mode = ConversionMode.Video,
                    OutputFormat = imageFormat,
                };

                var task = new ConversionTask
                {
                    InputPath = inputFile,
                    OutputPath = outputDir,
                    Options = options,
                    CommandLine = commandLine,
                };

                await App.TaskManager.AddTaskAsync(task);
                Logger.Debug($"Added frame extraction task for: {Path.GetFileName(inputFile)}");
                addedCount++;
            }

            StatusMessage = $"已添加 {addedCount} 个提取任务到队列";
            Logger.Info($"Successfully added {addedCount} frame extraction tasks");
        }
        catch (Exception ex)
        {
            StatusMessage = $"添加任务失败: {ex.Message}";
            Logger.Error($"Failed to add frame extraction tasks", ex);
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
            StatusMessage = "开始提取...";
            await App.NavigateToTaskListAsync();
        }
    }

    private string BuildFrameExtractionCommand(string inputFile, string outputDir, string imageFormat)
    {
        string pattern = Path.Combine(outputDir, $"%04d.{imageFormat}");

        if (IsIntervalMode)
        {
            double interval = double.Parse(IntervalSeconds, System.Globalization.CultureInfo.InvariantCulture);
            // fps = 1/interval
            double fps = 1.0 / interval;
            return $"-i \"{inputFile}\" -vf \"fps={fps}\" \"{pattern}\"";
        }
        else
        {
            // Total frames mode - use fps filter with specific frame count
            int totalFrames = int.Parse(TotalFrames);
            return $"-i \"{inputFile}\" -vf \"fps=1/1\" -frames:v {totalFrames} \"{pattern}\"";
        }
    }
}
