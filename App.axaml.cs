using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using FFmpegTools.Services;
using FFmpegTools.Views;

namespace FFmpegTools;

public partial class App : Application
{
    public static FFmpegService FFmpeg { get; } = new();
    public static FFprobeService FFprobe { get; } = new();
    public static TaskManagerService TaskManager { get; private set; } = null!;
    public static FormatManager FormatManager { get; private set; } = null!;
    public static SystemService SystemOps { get; } = new();
    public static AppSettings Settings { get; set; } = new();
    public static MainWindow? MainWindow { get; set; }
    
    /// <summary>
    /// Indicates whether the app is in forced settings mode due to missing ffmpeg/ffprobe.
    /// </summary>
    public static bool ForceSettingsMode { get; set; } = false;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        LoadSettings();
        
        // Apply theme immediately after loading settings
        this.RequestedThemeVariant = Settings.Theme switch
        {
            "Light" => Avalonia.Styling.ThemeVariant.Light,
            "Dark" => Avalonia.Styling.ThemeVariant.Dark,
            _ => Avalonia.Styling.ThemeVariant.Default
        };
        
        TaskManager = new TaskManagerService(FFmpeg, FFprobe);
        FormatManager = new FormatManager(FFmpeg);

        // Pre-load formats and check ffprobe availability in background
        _ = PreInitializeAsync();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindow = new MainWindow();
            desktop.MainWindow = MainWindow;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task PreInitializeAsync()
    {
        try
        {
            // Check if both ffmpeg and ffprobe are available
            bool ffmpegAvailable = await FFmpeg.IsAvailableAsync();
            bool ffprobeAvailable = await FFprobe.IsAvailableAsync();
            
            if (!ffmpegAvailable || !ffprobeAvailable)
            {
                Utils.Logger.Error($"FFmpeg: {(ffmpegAvailable ? "✓" : "✗")}, FFprobe: {(ffprobeAvailable ? "✓" : "✗")}");
                ForceSettingsMode = true;
                
                // Schedule navigation to settings page
                await Task.Delay(500); // Wait for MainWindow to fully load
                if (MainWindow != null)
                {
                    MainWindow.ForceNavigateToSettings();
                }
            }
            else
            {
                // Pre-load video formats (this will cache the supported formats)
                _ = await FormatManager.GetVideoFormatsAsync();
            }
        }
        catch (Exception ex)
        {
            Utils.Logger.Debug($"Pre-initialization failed: {ex.Message}");
            ForceSettingsMode = true;
            
            // Schedule navigation to settings page
            await Task.Delay(500);
            if (MainWindow != null)
            {
                MainWindow.ForceNavigateToSettings();
            }
        }
    }

    public static async Task NavigateToTaskListAsync()
    {
        if (MainWindow != null)
        {
            await MainWindow.NavigateToTaskListAsync();
        }
    }

    private void LoadSettings()
    {
        var settingsPath = GetSettingsPath();
        if (File.Exists(settingsPath))
        {
            try
            {
                var json = File.ReadAllText(settingsPath);
                Settings = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json) ?? new();
            }
            catch { Settings = new(); }
        }

        FFmpeg.FFmpegPath = Settings.FFmpegPath;
        FFprobe.FFprobePath = Settings.FFprobePath;
    }

    public static void SaveSettings()
    {
        try
        {
            var settingsPath = GetSettingsPath();
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
            var json = System.Text.Json.JsonSerializer.Serialize(Settings,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(settingsPath, json);
        }
        catch { /* ignore */ }
    }

    private static string GetSettingsPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "FFmpegTools", "settings.json");
    }
}

public class AppSettings
{
    public string FFmpegPath { get; set; } = "ffmpeg";
    public string FFprobePath { get; set; } = "ffprobe";
    public string DefaultOutputDirectory { get; set; } = "";
    public int MaxParallelTasks { get; set; } = GetDefaultParallelTasks();
    public string Theme { get; set; } = "Default"; // Default, Dark, Light

    private static int GetDefaultParallelTasks()
    {
        int cores = Environment.ProcessorCount;
        int threads = Math.Max(1, cores / 4);
        return threads;
    }
}
