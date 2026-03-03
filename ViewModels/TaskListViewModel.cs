using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFmpegTools.Models;
using FFmpegTools.Services;
using FFmpegTools.Utils;

namespace FFmpegTools.ViewModels;

public partial class TaskListViewModel : ObservableObject
{
    [ObservableProperty] private int _maxParallelTasks;
    [ObservableProperty] private int _selectedPostCompletionIndex;
    [ObservableProperty] private string _statusSummary = "";

    private DispatcherTimer? _refreshTimer;

    public ObservableCollection<ConversionTask> Tasks => App.TaskManager.Tasks;

    public string[] PostCompletionOptions { get; } =
        ["无操作", "关机", "睡眠", "休眠", "锁定"];

    public TaskListViewModel()
    {
        MaxParallelTasks = App.Settings.MaxParallelTasks;

        App.TaskManager.AllTasksCompleted += () =>
            Dispatcher.UIThread.Post(UpdateStatusSummary);
        App.TaskManager.TaskCompleted += _ =>
            Dispatcher.UIThread.Post(UpdateStatusSummary);
        App.TaskManager.TaskFailed += _ =>
            Dispatcher.UIThread.Post(UpdateStatusSummary);

        // Timer to refresh ETA / elapsed text periodically
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _refreshTimer.Tick += (_, _) => UpdateStatusSummary();
        _refreshTimer.Start();

        UpdateStatusSummary();
    }

    partial void OnMaxParallelTasksChanged(int value)
    {
        App.TaskManager.MaxParallelTasks = value;
        App.Settings.MaxParallelTasks = value;
        App.SaveSettings();
    }

    partial void OnSelectedPostCompletionIndexChanged(int value)
    {
        App.TaskManager.PostCompletion = value switch
        {
            1 => PostCompletionAction.Shutdown,
            2 => PostCompletionAction.Sleep,
            3 => PostCompletionAction.Hibernate,
            4 => PostCompletionAction.Lock,
            _ => PostCompletionAction.None,
        };
    }

    [RelayCommand]
    private async Task StartAll()
    {
        await App.TaskManager.StartAllPendingAsync();
    }

    [RelayCommand]
    private void CancelAll()
    {
        App.TaskManager.CancelAllRunning();
    }

    [RelayCommand]
    private void ClearCompleted()
    {
        App.TaskManager.ClearCompleted();
        UpdateStatusSummary();
    }

    [RelayCommand]
    private void CancelTask(ConversionTask? task)
    {
        if (task != null)
            App.TaskManager.CancelTask(task.Id);
    }

    [RelayCommand]
    private void RemoveTask(ConversionTask? task)
    {
        if (task != null)
            App.TaskManager.RemoveTask(task.Id);
        UpdateStatusSummary();
    }

    [RelayCommand]
    private async Task RetryTask(ConversionTask? task)
    {
        if (task == null) return;
        if (task.Status is ConversionTaskStatus.Failed or ConversionTaskStatus.Cancelled)
        {
            task.Status = ConversionTaskStatus.Pending;
            task.Progress = 0;
            task.ErrorMessage = null;
            task.StartedAt = null;
            task.CompletedAt = null;
            task.Eta = null;
            task.Speed = null;

            await App.TaskManager.StartSingleAsync(task);
        }
    }

    [RelayCommand]
    private void OpenOutputFolder(ConversionTask? task)
    {
        if (task == null) return;
        
        try
        {
            string pathToOpen = task.OutputPath;
            
            // If OutputPath is a file, open its directory
            if (File.Exists(pathToOpen))
            {
                pathToOpen = Path.GetDirectoryName(pathToOpen) ?? pathToOpen;
            }
            
            if (Directory.Exists(pathToOpen))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = pathToOpen,
                    UseShellExecute = true,
                    CreateNoWindow = true
                });
            }
        }
        catch { /* Ignore errors opening folder */ }
    }

    private void UpdateStatusSummary()
    {
        var total = Tasks.Count;
        var completed = App.TaskManager.CompletedCount;
        var running = App.TaskManager.RunningCount;
        var pending = App.TaskManager.PendingCount;
        var failed = App.TaskManager.FailedCount;

        StatusSummary = $"总计: {total}  |  运行中: {running}  |  等待: {pending}  |  已完成: {completed}  |  失败: {failed}";

        // Refresh elapsed time display for running tasks
        foreach (var task in Tasks.Where(t => t.Status == ConversionTaskStatus.Running))
        {
            task.RefreshElapsedTime();
        }
    }
}
