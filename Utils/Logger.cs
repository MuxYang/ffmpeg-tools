namespace FFmpegTools.Utils;

public static class Logger
{
    private static readonly object _lock = new object();
    public static bool IsConsoleMode { get; set; }

    public static void Info(string message)
    {
        if (IsConsoleMode)
        {
            lock (_lock)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] INFO: {message}");
                Console.ResetColor();
            }
        }
    }

    public static void Warning(string message)
    {
        if (IsConsoleMode)
        {
            lock (_lock)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] WARN: {message}");
                Console.ResetColor();
            }
        }
    }

    public static void Error(string message, Exception? ex = null)
    {
        if (IsConsoleMode)
        {
            lock (_lock)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ERROR: {message}");
                if (ex != null)
                {
                    Console.WriteLine($"Exception: {ex}");
                }
                Console.ResetColor();
            }
        }
    }

    public static void Debug(string message)
    {
        if (IsConsoleMode)
        {
            lock (_lock)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] DEBUG: {message}");
                Console.ResetColor();
            }
        }
    }
}
