using Microsoft.Extensions.Logging;
using System.Text;
namespace DeBOTCBot.Serialization;
internal class BOTCLogger(string name, ConsoleColor colour = ConsoleColor.DarkCyan) : ILogger
{
    private static string[] Blacklist { get; } = ["DSharpPlus.Rest.HttpClient"];
    private string Name { get; } = name;
    private ConsoleColor Colour { get; } = colour;
    private Lock Lock { get; } = new();
    public IDisposable BeginScope<TState>(TState state) where TState : notnull => default;
    public bool IsEnabled(LogLevel logLevel) => logLevel < LogLevel.None && (DeBOTCBot.DebugId.HasValue || logLevel > LogLevel.Debug);
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        if (Name.StartsWith("System.Net.Http"))
        {
            logLevel = LogLevel.Debug;
        }
        if (!IsEnabled(logLevel))
        {
            return;
        }
        for (int i = 0; i < Blacklist.Length; i++)
        {
            if (Name.Contains(Blacklist[i]))
            {
                return;
            }
        }
        lock (Lock)
        {
            StringBuilder toLog = new(state.ToString());
            if (exception != null)
            {
                toLog.AppendLine().Append(exception.GetType()).Append(", ").AppendLine(exception.Message).Append(exception.StackTrace);
            }
            string logLevelString = logLevel switch
            {
                LogLevel.Information => "Info",
                _ => logLevel.ToString()
            };
            BOTCLoggerProvider.Instance.Queue(DateTime.Now, logLevelString, Name, toLog.ToString());
            ConsoleColor overrideColour = logLevel switch
            {
                LogLevel.Debug => ConsoleColor.DarkGreen,
                LogLevel.Warning => ConsoleColor.DarkYellow,
                LogLevel.Error => ConsoleColor.Red,
                LogLevel.Critical => ConsoleColor.DarkRed,
                _ => ConsoleColor.Gray
            };
            int spaceCount = 9 - logLevelString.Length;
            string[] splitLines = toLog.ToString().Split('\n');
            for (int i = 0; i < splitLines.Length; i++)
            {
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.Write('[');
                Console.ForegroundColor = overrideColour;
                Console.Write(logLevelString);
                for (int j = 0; j < spaceCount; j++)
                {
                    Console.Write(' ');
                }
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.Write("|  ");
                Console.ForegroundColor = Colour;
                Console.Write(Name);
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.Write("] ");
                Console.ForegroundColor = overrideColour;
                Console.WriteLine(splitLines[i]);
            }
            Console.ForegroundColor = ConsoleColor.Gray;
        }
    }
}
[ProviderAlias("BOTCLogger")]
internal class BOTCLoggerProvider : ILoggerProvider
{
    private readonly struct LogData(DateTime time, string logLevel, string source, string message)
    {
        private readonly DateTime time = time;
        private readonly string logLevel = logLevel;
        private readonly string source = source;
        private readonly string message = message;
        public readonly override string ToString()
        {
            StringBuilder toLog = new();
            string prefix = toLog.Append('[').Append(time.ToLongTimeString()).Append(' ').Append(time.ToShortDateString()).Append("] [").Append(logLevel).Append(' ', 9 - logLevel.Length).Append("|  ").Append(source).Append("] ").ToString();
            return toLog.Clear().Append(prefix).Append(message).Replace("\n", '\n' + prefix).AppendLine().ToString();
        }
    }
    private const string LogName = "Output.log";
    internal static BOTCLoggerProvider Instance { get; } = new();
    private Queue<LogData> ToLog { get; } = [];
    public ILogger CreateLogger(string categoryName)
    {
        if (categoryName == "Bot Log")
        {
            return new BOTCLogger(categoryName, ConsoleColor.Blue);
        }
        else if (categoryName.Contains("DSharpPlus"))
        {
            return new BOTCLogger(categoryName, ConsoleColor.Magenta);
        }
        return new BOTCLogger(categoryName);
    }
    internal async Task WriteLogsAsync()
    {
        try
        {
            using StreamWriter writer = File.AppendText(LogName);
            while (ToLog.TryDequeue(out LogData log))
            {
                await writer.WriteAsync(log.ToString());
            }
            writer.Close();
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception.Message);
            Console.WriteLine(exception.StackTrace);
        }
    }
    internal static async Task ResetOutputLog()
    {
        try
        {
            using StreamWriter writer = new(LogName);
            await writer.WriteAsync(string.Empty);
            writer.Close();
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception.Message);
            Console.WriteLine(exception.StackTrace);
        }
    }
    internal void Queue(DateTime time, string logLevel, string source, string message)
    {
        ToLog.Enqueue(new(time, logLevel, source, message));
    }
    public void Dispose()
    {
        ToLog.Clear();
    }
}