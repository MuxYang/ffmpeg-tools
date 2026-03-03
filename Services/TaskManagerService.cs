using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.Services;

public enum PostCompletionAction
{
    None,
    Shutdown,
    Sleep,
    Hibernate,
    Lock
}

public class TaskManagerService
{
    private readonly FFmpegService _ffmpeg;
    private readonly FFprobeService _ffprobe;
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _cancellations = new();
    private readonly SemaphoreSlim _semaphore;
    private int _maxParallel;
    private int _runningCount;

    public ObservableCollection<ConversionTask> Tasks { get; } = new();
    public PostCompletionAction PostCompletion { get; set; } = PostCompletionAction.None;

    public int MaxParallelTasks
    {
        get => _maxParallel;
        set
        {
            if (value < 1) value = 1;
            if (value > 16) value = 16;
            _maxParallel = value;
        }
    }

    public event Action? AllTasksCompleted;
    public event Action<ConversionTask>? TaskCompleted;
    public event Action<ConversionTask>? TaskFailed;

    public int PendingCount => Tasks.Count(t => t.Status == ConversionTaskStatus.Pending);
    public int RunningCount => _runningCount;
    public int CompletedCount => Tasks.Count(t => t.Status == ConversionTaskStatus.Completed);
    public int FailedCount => Tasks.Count(t => t.Status == ConversionTaskStatus.Failed);

    public TaskManagerService(FFmpegService ffmpeg, FFprobeService ffprobe, int maxParallel = 2)
    {
        _ffmpeg = ffmpeg;
        _ffprobe = ffprobe;
        _maxParallel = maxParallel;
        _semaphore = new SemaphoreSlim(maxParallel, 16);
    }

    public async Task AddTaskAsync(ConversionTask task)
    {
        await Dispatcher.UIThread.InvokeAsync(() => Tasks.Add(task));
    }

    public void AddTask(ConversionTask task)
    {
        Dispatcher.UIThread.Post(() => Tasks.Add(task));
    }

    public async Task StartAllPendingAsync()
    {
        // Adjust semaphore to current max
        var pending = Tasks.Where(t => t.Status == ConversionTaskStatus.Pending).ToList();
        if (pending.Count == 0) return;

        var tasks = pending.Select(t => RunTaskAsync(t)).ToList();
        await Task.WhenAll(tasks);

        CheckAllCompleted();
    }

    public async Task StartSingleAsync(ConversionTask task)
    {
        await RunTaskAsync(task);
        CheckAllCompleted();
    }

    private async Task RunTaskAsync(ConversionTask task)
    {
        // Wait for a semaphore slot - this will block until one is available
        await _semaphore.WaitAsync();

        Interlocked.Increment(ref _runningCount);
        var cts = new CancellationTokenSource();
        _cancellations[task.Id] = cts;

        try
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                task.Status = ConversionTaskStatus.Running;
                task.StartedAt = DateTime.Now;
                task.Progress = 0;
            });

            // Get duration for progress calculation with timeout
            if (task.Duration == null)
            {
                try
                {
                    using var infoTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, infoTimeout.Token);
                    
                    var info = await _ffprobe.GetMediaInfoAsync(task.InputPath, linkedCts.Token);
                    var dur = info?.Format.Duration;
                    if (dur.HasValue && dur.Value > TimeSpan.Zero)
                    {
                        // Adjust duration for trimming
                        var start = task.Options.StartTime ?? TimeSpan.Zero;
                        var end = task.Options.EndTime ?? dur.Value;
                        dur = end - start;
                        if (dur.Value <= TimeSpan.Zero) dur = info?.Format.Duration;
                    }
                    await Dispatcher.UIThread.InvokeAsync(() => task.Duration = dur);
                }
                catch (OperationCanceledException)
                {
                    // If media info times out, continue without exact duration
                }
                catch (Exception ex)
                {
                    // Log but continue - we can still process without duration info
                    Logger.Debug($"Failed to get media info for {task.InputPath}: {ex.Message}");
                }
            }

            // Auto-select codecs if enabled
            if (task.Options.AutoSelectVideoCodec || task.Options.AutoSelectAudioCodec)
            {
                try
                {
                    var selector = new CodecAutoSelector(_ffprobe, _ffmpeg);
                    await selector.AutoSelectAsync(task, cts.Token);
                    Logger.Debug($"Auto-selected codecs for task {task.Id}: video={task.Options.VideoCodec}, audio={task.Options.AudioCodec}");
                }
                catch (Exception ex)
                {
                    Logger.Debug($"Failed to auto-select codecs: {ex.Message}");
                    // Continue with current settings if auto-select fails
                }
            }

            // Build command if not already built
            if (string.IsNullOrEmpty(task.CommandLine))
            {
                var cmdLine = _ffmpeg.BuildArguments(task.InputPath, task.OutputPath, task.Options);
                await Dispatcher.UIThread.InvokeAsync(() => task.CommandLine = cmdLine);
            }

            var etaCalc = new EtaCalculator();

            // Try conversion with retry logic for stream count mismatches
            bool retried = false;
            Exception? lastException = null;

            while (retried == false)
            {
                try
                {
                    await _ffmpeg.RunConversionAsync(
                        task.CommandLine,
                        task.Duration,
                        progress =>
                        {
                            var eta = etaCalc.Update(progress.Progress);
                            Dispatcher.UIThread.Post(() =>
                            {
                                task.Progress = progress.Progress;
                                task.CurrentTime = progress.CurrentTime;
                                task.Speed = progress.Speed;
                                task.Eta = eta;
                                task.OutputFileSize = progress.OutputSize;
                            });
                        },
                        cts.Token);

                    // Success - exit loop
                    lastException = null;
                    break;
                }
                catch (FFmpegService.FFmpegRetryableException ex)
                {
                    if (!retried)
                    {
                        // First retry: switch to non-copy codec
                        Logger.Debug($"Retrying with non-copy codec due to: {ex.Message}");
                        retried = true;

                        // Switch copy codecs to appropriate encoders
                        if (task.Options.VideoCodec == "copy")
                        {
                            task.Options.VideoCodec = task.Options.OutputFormat.ToLower() switch
                            {
                                "webm" => "vp9",
                                "ogv" or "ogm" => "theora",
                                "wmv" => "wmv2",
                                _ => "h264"
                            };
                            Logger.Debug($"Switched video codec to {task.Options.VideoCodec} for retry");
                        }

                        if (task.Options.AudioCodec == "copy")
                        {
                            task.Options.AudioCodec = task.Options.OutputFormat.ToLower() switch
                            {
                                "webm" => "opus",
                                "ogv" or "ogm" => "libvorbis",
                                "wmv" => "wmav2",
                                _ => "aac"
                            };
                            Logger.Debug($"Switched audio codec to {task.Options.AudioCodec} for retry");
                        }

                        // Reset progress
                        etaCalc.Reset();
                        await Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            task.Progress = 0;
                            task.CurrentTime = TimeSpan.Zero;
                        });

                        // Rebuild command line with new codecs
                        task.CommandLine = _ffmpeg.BuildArguments(task.InputPath, task.OutputPath, task.Options);
                        Logger.Debug($"Rebuilt command line, retrying...");
                        
                        // Continue loop to retry
                        continue;
                    }
                    else
                    {
                        // Already retried once, give up
                        lastException = ex;
                        break;
                    }
                }
            }

            // If there was an error after retry, throw it
            if (lastException != null)
            {
                throw lastException;
            }

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                task.Status = ConversionTaskStatus.Completed;
                task.Progress = 1.0;
                task.CompletedAt = DateTime.Now;
                task.Eta = null;

                try { task.OutputFileSize = new FileInfo(task.OutputPath).Length; } catch { }
            });

            TaskCompleted?.Invoke(task);
        }
        catch (OperationCanceledException)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                task.Status = ConversionTaskStatus.Cancelled;
                task.CompletedAt = DateTime.Now;
            });
        }
        catch (Exception ex)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                task.Status = ConversionTaskStatus.Failed;
                task.ErrorMessage = ex.Message;
                task.CompletedAt = DateTime.Now;
            });
            TaskFailed?.Invoke(task);
        }
        finally
        {
            _cancellations.TryRemove(task.Id, out _);
            Interlocked.Decrement(ref _runningCount);
            _semaphore.Release();
        }
    }

    public void CancelTask(string taskId)
    {
        Logger.Debug($"Cancelling task: {taskId}");
        
        if (_cancellations.TryGetValue(taskId, out var cts))
        {
            Logger.Debug($"Sending cancellation signal to task: {taskId}");
            try
            {
                cts.Cancel();
            }
            catch (Exception ex)
            {
                Logger.Debug($"Error cancelling task {taskId}: {ex.Message}");
            }
        }
        else
        {
            // If pending, just mark cancelled
            var task = Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task != null && task.Status == ConversionTaskStatus.Pending)
            {
                Logger.Debug($"Marking pending task as cancelled: {taskId}");
                Dispatcher.UIThread.Post(() =>
                {
                    task.Status = ConversionTaskStatus.Cancelled;
                });
            }
        }
    }

    public void CancelAllRunning()
    {
        Logger.Debug($"Cancelling all running tasks ({_cancellations.Count})");
        
        foreach (var kvp in _cancellations)
        {
            try 
            { 
                Logger.Debug($"Sending cancellation signal to running task: {kvp.Key}");
                kvp.Value.Cancel(); 
            } 
            catch (Exception ex)
            {
                Logger.Debug($"Error cancelling task {kvp.Key}: {ex.Message}");
            }
        }

        foreach (var task in Tasks.Where(t => t.Status == ConversionTaskStatus.Pending).ToList())
        {
            Logger.Debug($"Marking pending task as cancelled: {task.Id}");
            Dispatcher.UIThread.Post(() => task.Status = ConversionTaskStatus.Cancelled);
        }
    }

    public void RemoveTask(string taskId)
    {
        CancelTask(taskId);
        var task = Tasks.FirstOrDefault(t => t.Id == taskId);
        if (task != null)
        {
            Dispatcher.UIThread.Post(() => Tasks.Remove(task));
        }
    }

    public void ClearCompleted()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var completed = Tasks.Where(t =>
                t.Status is ConversionTaskStatus.Completed
                    or ConversionTaskStatus.Failed
                    or ConversionTaskStatus.Cancelled).ToList();
            foreach (var t in completed)
                Tasks.Remove(t);
        });
    }

    private void CheckAllCompleted()
    {
        if (Tasks.All(t => t.Status is not ConversionTaskStatus.Running and not ConversionTaskStatus.Pending))
        {
            AllTasksCompleted?.Invoke();

            if (PostCompletion != PostCompletionAction.None)
            {
                Task.Delay(2000).ContinueWith(_ =>
                {
                    App.SystemOps.Execute(PostCompletion);
                });
            }
        }
    }
}
