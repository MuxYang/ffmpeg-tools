using Avalonia;
using System;
using System.Diagnostics;
using FFmpegTools.Utils;

namespace FFmpegTools;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Enable console logging in debug mode or when running from debugger
        Logger.IsConsoleMode = Debugger.IsAttached || Environment.GetEnvironmentVariable("VSCODE_DEBUG") == "true";
        
        if (Logger.IsConsoleMode)
        {
            Logger.Info("FFmpeg Tools started");
            Logger.Info($"System: {Environment.OSVersion}");
            Logger.Info($"Processor cores: {Environment.ProcessorCount}");
        }
        
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}

