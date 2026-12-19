namespace KBOptimizer.Services;

public enum LogLevel
{
    Header,
    Info,
    Detail,
    Success,
    Warning,
    Error
}

public delegate void LogSink(LogLevel level, string text);

public sealed record LogEntry(DateTime Time, LogLevel Level, string Text)
{
    public string TimeText => Time.ToString("HH:mm:ss");
}
