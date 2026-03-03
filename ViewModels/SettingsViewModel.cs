using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FFmpegTools.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty] private string _ffmpegPath;
    [ObservableProperty] private string _ffprobePath;
    [ObservableProperty] private string _defaultOutputDirectory;
    [ObservableProperty] private int _maxParallelTasks;
    [ObservableProperty] private int _selectedThemeIndex;
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _ffmpegAvailable;
    [ObservableProperty] private bool _ffprobeAvailable;
    [ObservableProperty] private bool _isConfigValid;
    [ObservableProperty] private bool _canNavigateAway = true; // Control whether user can leave settings
    [ObservableProperty] private bool _isInitialCheckPending = true; // Track if initial availability check is done
    [ObservableProperty] private bool _isForceConfigMode = false; // Whether we're in forced configuration mode

    public string[] ThemeOptions { get; } = ["跟随系统", "亮色", "暗色"];

    public SettingsViewModel()
    {
        _ffmpegPath = App.Settings.FFmpegPath;
        _ffprobePath = App.Settings.FFprobePath;
        _defaultOutputDirectory = App.Settings.DefaultOutputDirectory;
        _maxParallelTasks = App.Settings.MaxParallelTasks;
        _selectedThemeIndex = App.Settings.Theme switch
        {
            "Light" => 1,
            "Dark" => 2,
            _ => 0
        };

        _ = CheckAvailability();
    }

    partial void OnFfmpegPathChanged(string value)
    {
        App.Settings.FFmpegPath = value;
        App.FFmpeg.FFmpegPath = value;
        App.SaveSettings();
        _ = CheckAvailability();
    }

    partial void OnFfprobePathChanged(string value)
    {
        App.Settings.FFprobePath = value;
        App.FFprobe.FFprobePath = value;
        App.SaveSettings();
        _ = CheckAvailability();
    }

    partial void OnDefaultOutputDirectoryChanged(string value)
    {
        App.Settings.DefaultOutputDirectory = value;
        App.SaveSettings();
    }

    partial void OnMaxParallelTasksChanged(int value)
    {
        if (value < 1) value = 1;
        if (value > 16) value = 16;
        App.Settings.MaxParallelTasks = value;
        App.TaskManager.MaxParallelTasks = value;
        App.SaveSettings();
    }

    partial void OnSelectedThemeIndexChanged(int value)
    {
        var theme = value switch
        {
            1 => "Light",
            2 => "Dark",
            _ => "Default"
        };
        App.Settings.Theme = theme;
        App.SaveSettings();

        if (Avalonia.Application.Current != null)
        {
            Avalonia.Application.Current.RequestedThemeVariant = value switch
            {
                1 => Avalonia.Styling.ThemeVariant.Light,
                2 => Avalonia.Styling.ThemeVariant.Dark,
                _ => Avalonia.Styling.ThemeVariant.Default
            };
        }
    }

    [RelayCommand]
    private async Task CheckAvailability()
    {
        try
        {
            FfmpegAvailable = await App.FFmpeg.IsAvailableAsync();
            FfprobeAvailable = await App.FFprobe.IsAvailableAsync();
            IsConfigValid = FfmpegAvailable && FfprobeAvailable;
            
            // Allow navigation away only if configuration is valid
            CanNavigateAway = IsConfigValid;
            
            // If config is valid in force mode, exit forced mode
            if (IsConfigValid && IsForceConfigMode)
            {
                App.ForceSettingsMode = false;
                IsForceConfigMode = false;
                App.FormatManager.ClearCache();
                
                // Pre-load formats with the new ffmpeg path
                _ = await App.FormatManager.GetVideoFormatsAsync();
                _ = await App.FormatManager.GetAudioFormatsAsync();
                
                StatusMessage = "✓ FFmpeg 和 FFprobe 均可用！配置完成，现在可以离开设置页面。";
            }
            else if (IsConfigValid)
            {
                // Regular mode - config is valid
                App.FormatManager.ClearCache();
                
                // Pre-load formats with the new ffmpeg path
                _ = await App.FormatManager.GetVideoFormatsAsync();
                _ = await App.FormatManager.GetAudioFormatsAsync();
                
                StatusMessage = "✓ FFmpeg 和 FFprobe 均可用，格式列表已加载。";
            }
            else
            {
                // Config invalid
                StatusMessage = $"FFmpeg: {(FfmpegAvailable ? "✓" : "✗")}  FFprobe: {(FfprobeAvailable ? "✓" : "✗")} - 请修正后才可继续";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"检测失败: {ex.Message} - 请修正后才可继续";
            IsConfigValid = false;
            CanNavigateAway = false;
        }
        finally
        {
            IsInitialCheckPending = false;
        }
    }

    [RelayCommand]
    private void Save()
    {
        App.SaveSettings();
        StatusMessage = "设置已保存";
    }
}

