using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FFmpegTools.Services;

public class SystemService
{
    public void Execute(PostCompletionAction action)
    {
        switch (action)
        {
            case PostCompletionAction.Shutdown:
                Shutdown();
                break;
            case PostCompletionAction.Sleep:
                Sleep();
                break;
            case PostCompletionAction.Hibernate:
                Hibernate();
                break;
            case PostCompletionAction.Lock:
                Lock();
                break;
        }
    }

    public static void Shutdown()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Process.Start("shutdown", "/s /t 60 /c \"FFmpeg Tools: 所有任务已完成，系统将在60秒后关机\"");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            Process.Start("shutdown", "-h +1 'FFmpeg Tools: All tasks completed'");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            Process.Start("sudo", "shutdown -h +1");
    }

    public static void Sleep()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Process.Start("rundll32.exe", "powrprof.dll,SetSuspendState 0,1,0");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            Process.Start("systemctl", "suspend");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            Process.Start("pmset", "sleepnow");
    }

    public static void Hibernate()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Process.Start("shutdown", "/h");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            Process.Start("systemctl", "hibernate");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            Process.Start("pmset", "sleepnow"); // macOS doesn't have true hibernate via CLI
    }

    public static void Lock()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Process.Start("rundll32.exe", "user32.dll,LockWorkStation");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            Process.Start("loginctl", "lock-session");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            Process.Start("pmset", "displaysleepnow");
    }

    public static void CancelShutdown()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Process.Start("shutdown", "/a");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            Process.Start("shutdown", "-c");
    }
}
