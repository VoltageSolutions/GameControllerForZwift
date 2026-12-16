using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace GameControllerForZwift.WPF.Logging;

/// <summary>
/// Writes one log file per day (LOG-010). Entries are queued and written on a background thread, so logging never blocks
/// the caller, and a line that cannot be written is dropped (LOG-014, LOG-015).
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    /// <summary>How many entries wait to be written. When the queue is full, the oldest entry is dropped.</summary>
    private const int QueueCapacity = 10_000;

    private static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(2);

    private readonly string _directory;
    private readonly LogLevelSwitch _levels;
    private readonly LogRedactor _redactor;
    private readonly TimeProvider _time;
    private readonly Channel<Entry> _queue = Channel.CreateBounded<Entry>(
        new BoundedChannelOptions(QueueCapacity) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
    private readonly Task _pump;

    /// <summary>Creates the provider. It first deletes old files (LOG-012, LOG-013), then starts the background writer.</summary>
    /// <param name="directory">The logs folder. It is created when the first entry is written.</param>
    /// <param name="levels">Decides which levels are logged.</param>
    /// <param name="redactor">Masks private details.</param>
    /// <param name="time">The clock, or null for the system clock.</param>
    public FileLoggerProvider(string directory, LogLevelSwitch levels, LogRedactor redactor, TimeProvider? time = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentNullException.ThrowIfNull(redactor);
        _directory = directory;
        _levels = levels;
        _redactor = redactor;
        _time = time ?? TimeProvider.System;

        LogRetention.Apply(directory, _time.GetUtcNow(), LogRetention.MaxAge, LogRetention.MaxBytes);
        _pump = Task.Run(PumpAsync);
    }

    /// <summary>Returns the name of the log file for a local date (LOG-010).</summary>
    /// <param name="localDate">The local date of the entry.</param>
    /// <returns>For example <c>gcfz-20261215.log</c>.</returns>
    public static string FileNameFor(DateTime localDate) => "gcfz-" + localDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log";

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <summary>Writes what is waiting, then closes the file. It waits at most two seconds (LOG-015).</summary>
    public void Dispose()
    {
        _queue.Writer.TryComplete();
        try
        {
            _pump.Wait(FlushTimeout);
        }
        catch (AggregateException)
        {
            // The writer failed. There is nowhere left to report that.
        }
    }

    private static string LevelText(LogLevel level) => level switch
    {
        LogLevel.Trace => "TRC",
        LogLevel.Debug => "DBG",
        LogLevel.Information => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        LogLevel.Critical => "CRT",
        _ => "???",
    };

    private static void Close(StreamWriter? writer)
    {
        try
        {
            writer?.Dispose();
        }
        catch (IOException)
        {
            // Nothing to report to if the log file itself fails.
        }
    }

    private void Enqueue(string category, LogLevel level, string message, Exception? exception)
    {
        DateTime now = _time.GetLocalNow().DateTime;
        var line = new StringBuilder();
        line.Append(now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
            .Append(' ').Append(LevelText(level))
            .Append(' ').Append(category)
            .Append(": ").Append(message);
        if (exception is not null)
        {
            line.AppendLine().Append(exception);
        }

        _queue.Writer.TryWrite(new Entry(now, _redactor.Redact(line.ToString())));
    }

    private async Task PumpAsync()
    {
        StreamWriter? writer = null;
        string? openFile = null;
        try
        {
            await foreach (Entry entry in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                try
                {
                    string name = FileNameFor(entry.Time);
                    if (writer is null || name != openFile)
                    {
                        Close(writer);
                        writer = null;
                        openFile = null;
                        Directory.CreateDirectory(_directory);
                        writer = new StreamWriter(
                            new FileStream(Path.Join(_directory, name), FileMode.Append, FileAccess.Write, FileShare.ReadWrite),
                            new UTF8Encoding(false)) { AutoFlush = true };
                        openFile = name;
                    }

                    await writer.WriteLineAsync(entry.Text).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException or NotSupportedException or ArgumentException)
                {
                    // The line is dropped (LOG-014). The next line tries the file again.
                    Close(writer);
                    writer = null;
                    openFile = null;
                }
            }
        }
        finally
        {
            Close(writer);
        }
    }

    private readonly record struct Entry(DateTime Time, string Text);

    private sealed class FileLogger(FileLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => owner._levels.IsEnabled(category, logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            try
            {
                owner.Enqueue(category, logLevel, formatter(state, exception), exception);
            }
            catch (Exception ex) when (ex is FormatException or InvalidOperationException or ArgumentException)
            {
                // A message that cannot be formatted is dropped. Logging never throws (LOG-014).
            }
        }
    }
}
