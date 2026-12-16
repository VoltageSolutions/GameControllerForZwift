using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GameControllerForZwift.WPF.Logging
{
    /// <summary>Where Event Log entries go.</summary>
    public interface IEventLogSink : IDisposable
    {
        /// <summary>Writes one entry.</summary>
        /// <param name="message">The entry text.</param>
        /// <param name="type">Warning or Error.</param>
        /// <param name="eventId">The event ID.</param>
        void Write(string message, EventLogEntryType type, int eventId);
    }

    /// <summary>Writes to the Application log of Windows under one event source (LOG-021).</summary>
    public sealed class SystemEventLogSink : IEventLogSink
    {
        private readonly EventLog _eventLog;

        private SystemEventLogSink(EventLog eventLog) => _eventLog = eventLog;

        /// <summary>The event source of the app (LOG-021).</summary>
        public const string DefaultSource = "GameControllerForZwift";

        /// <summary>
        /// Opens the source, creating it if the account may. Without administrator rights a missing source cannot be created,
        /// and the Event Log is skipped without a message (LOG-022).
        /// </summary>
        /// <param name="source">The event source.</param>
        /// <returns>The sink, or null if the source cannot be used.</returns>
        public static SystemEventLogSink? TryOpen(string source)
        {
            try
            {
                if (!EventLog.SourceExists(source))
                {
                    EventLog.CreateEventSource(new EventSourceCreationData(source, "Application"));
                }

                return new SystemEventLogSink(new EventLog("Application") { Source = source });
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or InvalidOperationException or Win32Exception or IOException or PlatformNotSupportedException)
            {
                return null;
            }
        }

        /// <inheritdoc />
        public void Write(string message, EventLogEntryType type, int eventId) => _eventLog.WriteEntry(message, type, eventId);

        /// <inheritdoc />
        public void Dispose() => _eventLog.Dispose();
    }

    /// <summary>
    /// Sends Warning, Error, and Critical entries to the Windows Event Log (LOG-020). Without a sink, it logs nothing (LOG-022).
    /// </summary>
    public sealed class CustomMessageEventLogLoggerProvider : ILoggerProvider
    {
        private const int WarningEventId = 1010;
        private const int ErrorEventId = 1000;

        // The Event Log rejects an entry longer than 32,766 characters.
        private const int MaxMessageLength = 30_000;

        private readonly IEventLogSink? _sink;
        private readonly LogRedactor _redactor;

        /// <summary>Creates the provider.</summary>
        /// <param name="sink">Where entries go, or null to skip the Event Log.</param>
        /// <param name="redactor">Masks private details.</param>
        public CustomMessageEventLogLoggerProvider(IEventLogSink? sink, LogRedactor redactor)
        {
            ArgumentNullException.ThrowIfNull(redactor);
            _sink = sink;
            _redactor = redactor;
        }

        /// <inheritdoc />
        public ILogger CreateLogger(string categoryName) =>
            _sink is null ? NullLogger.Instance : new EventLogLogger(this, categoryName);

        /// <inheritdoc />
        public void Dispose() => _sink?.Dispose();

        private void Write(string category, LogLevel level, string message, Exception? exception)
        {
            string text = $"{category}\n{message}";
            if (exception is not null)
            {
                text += "\n" + exception;
            }

            text = _redactor.Redact(text);
            if (text.Length > MaxMessageLength)
            {
                text = text[..MaxMessageLength];
            }

            bool isWarning = level == LogLevel.Warning;
            _sink!.Write(text, isWarning ? EventLogEntryType.Warning : EventLogEntryType.Error, isWarning ? WarningEventId : ErrorEventId);
        }

        private sealed class EventLogLogger(CustomMessageEventLogLoggerProvider owner, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Warning and < LogLevel.None;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                {
                    return;
                }

                try
                {
                    owner.Write(category, logLevel, formatter(state, exception), exception);
                }
                catch (Exception ex) when (ex is FormatException or InvalidOperationException or ArgumentException or Win32Exception or IOException or UnauthorizedAccessException)
                {
                    // The Event Log is a courtesy. A failed write never stops the app (LOG-014).
                }
            }
        }
    }
}
