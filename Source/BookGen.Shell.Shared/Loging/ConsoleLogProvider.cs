//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics;

using Microsoft.Extensions.Logging;

using Spectre.Console;

namespace BookGen.Shell.Shared.Loging;

public sealed class ConsoleLogProvider : ILoggerProvider
{
    private readonly Dictionary<string, ConsoleLogger> _loggers = new();

    public ConsoleLogProvider()
    {
        _loggers = new Dictionary<string, ConsoleLogger>();
    }

    public ILogger CreateLogger(string categoryName)
    {
        if (_loggers.TryGetValue(categoryName, out ConsoleLogger? logger))
        {
            return logger;
        }
        else
        {
            logger = new ConsoleLogger();
            _loggers.Add(categoryName, logger);
            return logger;
        }
    }

    public void Dispose()
    {
        foreach (KeyValuePair<string, ConsoleLogger> logger in _loggers)
        {
            logger.Value.Dispose();
        }
    }

    internal sealed class ConsoleLogger : IDisposable, ILogger
    {
        public ConsoleLogger()
        {
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            => null;

        public void Dispose()
        {
        }

        public bool IsEnabled(LogLevel logLevel)
            => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            static string LevelToString(LogLevel logLevel)
            {
                return logLevel switch
                {
                    LogLevel.Trace => $"{DateTime.Now:t} [grey]TRACE[/]: ",
                    LogLevel.Debug => $"{DateTime.Now:t} [blue]DEBUG[/]: ",
                    LogLevel.Information => $"{DateTime.Now:t} [green]INFO[/]: ",
                    LogLevel.Warning => $"{DateTime.Now:t} [yellow]WARN[/]: ",
                    LogLevel.Error => $"{DateTime.Now:t} [red]ERROR[/]: ",
                    LogLevel.Critical => $"{DateTime.Now:t} [red bold]CRITICAL[/]: ",
                    LogLevel.None => string.Empty,
                    _ => throw new UnreachableException(),
                };
            }

            if (exception == null)
            {

                var line = $"{LevelToString(logLevel)} {formatter(state, exception).EscapeMarkup()}";
                AnsiConsole.MarkupLine(line);
            }
            else
            {
                var line = $"{LevelToString(logLevel)} {formatter(state, exception).EscapeMarkup()} Detail: {exception.Message.EscapeMarkup()}";
                AnsiConsole.MarkupLine(line);
            }

        }
    }
}
