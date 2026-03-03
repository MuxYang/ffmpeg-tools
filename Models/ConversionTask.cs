using CommunityToolkit.Mvvm.ComponentModel;

namespace FFmpegTools.Models;

public partial class ConversionTask : ObservableObject
{
    [ObservableProperty] private string _id = Guid.NewGuid().ToString("N")[..8];
    [ObservableProperty] private string _inputPath = "";
    [ObservableProperty] private string _outputPath = "";
    [ObservableProperty] private ConversionOptions _options = new();
    [ObservableProperty] private ConversionTaskStatus _status = ConversionTaskStatus.Pending;
    [ObservableProperty] private double _progress;
    [ObservableProperty] private TimeSpan? _duration;
    [ObservableProperty] private TimeSpan? _currentTime;
    [ObservableProperty] private TimeSpan? _eta;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private DateTime? _startedAt;
    [ObservableProperty] private DateTime? _completedAt;
    [ObservableProperty] private string _commandLine = "";
    [ObservableProperty] private double? _speed;
    [ObservableProperty] private long? _outputFileSize;

    public string FileName => Path.GetFileName(InputPath);
    public string OutputFileName => Path.GetFileName(OutputPath);

    public string StatusText => Status switch
    {
        ConversionTaskStatus.Pending => "等待中",
        ConversionTaskStatus.Running => $"{Progress:P0} - 速度: {Speed:F1}x",
        ConversionTaskStatus.Completed => "已完成",
        ConversionTaskStatus.Failed => "失败",
        ConversionTaskStatus.Cancelled => "已取消",
        _ => ""
    };

    public string ElapsedText
    {
        get
        {
            if (StartedAt == null) return "";
            var end = CompletedAt ?? DateTime.Now;
            var elapsed = end - StartedAt.Value;
            return $"{elapsed:hh\\:mm\\:ss}";
        }
    }

    partial void OnStatusChanged(ConversionTaskStatus value)
    {
        OnPropertyChanged(nameof(StatusText));
    }

    partial void OnProgressChanged(double value)
    {
        OnPropertyChanged(nameof(StatusText));
    }

    partial void OnSpeedChanged(double? value)
    {
        OnPropertyChanged(nameof(StatusText));
    }

    partial void OnStartedAtChanged(DateTime? value)
    {
        OnPropertyChanged(nameof(ElapsedText));
    }

    partial void OnCompletedAtChanged(DateTime? value)
    {
        OnPropertyChanged(nameof(ElapsedText));
    }

    /// <summary>
    /// Force refresh of elapsed time display (call periodically for running tasks)
    /// </summary>
    public void RefreshElapsedTime()
    {
        if (Status == ConversionTaskStatus.Running)
        {
            OnPropertyChanged(nameof(ElapsedText));
        }
    }
}

public enum ConversionTaskStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Cancelled
}
