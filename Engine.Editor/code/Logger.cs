namespace Engine.Editor;

public enum LogLevel
{
    Info,
    Warning,
    Error
}

public record LogEntry(string Message, LogLevel Level, DateTime Time);

public static class Logger
{
    private static readonly List<LogEntry> _logs = new();

    public static IReadOnlyList<LogEntry> Logs => _logs;

    public static void Info(string message) => Add(message, LogLevel.Info);
    public static void Warning(string message) => Add(message, LogLevel.Warning);
    public static void Error(string message) => Add(message, LogLevel.Error);

    public static void Clear() => _logs.Clear();

    private static void Add(string message, LogLevel level)
    {
        _logs.Add(new LogEntry(message, level, DateTime.Now));
        // Ограничиваем лог 1000 сообщениями, чтобы не жрать память
        if (_logs.Count > 1000) _logs.RemoveAt(0);
    }
}
