using System.Diagnostics;
using GameControllerForZwift.WPF.Logging;
using Microsoft.Extensions.Logging;

namespace GameControllerForZwift.UnitTests.Logging
{
    /// <summary>A folder for one test that is deleted afterwards.</summary>
    internal sealed class TempLogFolder : IDisposable
    {
        public TempLogFolder()
        {
            Path = System.IO.Path.Join(System.IO.Path.GetTempPath(), "gcfz-log-tests-" + Guid.NewGuid().ToString("N"));
        }

        public string Path { get; }

        public string[] Files() => Directory.Exists(Path)
            ? [.. Directory.EnumerateFiles(Path).Select(file => System.IO.Path.GetFileName(file)!).Order(StringComparer.Ordinal)]
            : [];

        public string Read(string name) => File.ReadAllText(System.IO.Path.Join(Path, name));

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
            else if (File.Exists(Path))
            {
                File.Delete(Path);
            }
        }
    }

    /// <summary>A clock that only moves when the test says so. Local time is UTC.</summary>
    internal sealed class ManualClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }

    /// <summary>An Event Log that keeps its entries in memory.</summary>
    internal sealed class RecordingSink : IEventLogSink
    {
        public List<(string Message, EventLogEntryType Type, int EventId)> Entries { get; } = [];

        public bool Disposed { get; private set; }

        public void Write(string message, EventLogEntryType type, int eventId) => Entries.Add((message, type, eventId));

        public void Dispose() => Disposed = true;
    }

    internal static class LogTestExtensions
    {
        /// <summary>Writes one entry without the source-generated helpers.</summary>
        public static void Write(this ILogger logger, LogLevel level, string message, Exception? exception = null) =>
            logger.Log(level, new EventId(0), message, exception, static (state, _) => state);
    }
}
