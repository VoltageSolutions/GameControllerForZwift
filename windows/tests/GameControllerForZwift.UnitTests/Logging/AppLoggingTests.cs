using GameControllerForZwift.WPF.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace GameControllerForZwift.UnitTests.Logging
{
    /// <summary>The levels, the one place that adds providers, and the Event Log (docs/spec/features/logging.md).</summary>
    public sealed class AppLoggingTests : IDisposable
    {
        private const string AppCategory = "GameControllerForZwift.Network.DirectConnect.DirectConnectServer";

        private readonly TempLogFolder _folder = new();
        private readonly RecordingSink _sink = new();
        private readonly LogLevelSwitch _levels = new();

        public void Dispose() => _folder.Dispose();

        private ServiceProvider Build(Func<string, IEventLogSink?>? openEventLog = null)
        {
            var services = new ServiceCollection();
            services.AddLogging(builder => builder.AddAppLogging(new LoggingOptions(
                _folder.Path,
                _levels,
                OpenEventLog: openEventLog ?? (_ => _sink),
                Redactor: new LogRedactor(null, null),
                Time: new ManualClock(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero)))));
            return services.BuildServiceProvider();
        }

        private string LogText()
        {
            string[] files = _folder.Files();
            return files.Length == 0 ? string.Empty : _folder.Read(files[0]);
        }

        [Fact]
        public void LOG001_LOG002_OneMethodAddsTheProvidersAndTheCategoryIsTheTypeName()
        {
            using (ServiceProvider provider = Build())
            {
                provider.GetRequiredService<ILogger<AppLoggingTests>>().Write(LogLevel.Information, "hello");
            }

            Assert.Contains("GameControllerForZwift.UnitTests.Logging.AppLoggingTests: hello", LogText(), StringComparison.Ordinal);
        }

        [Fact]
        public void LOG003_LOG004_LOG005_TheSwitchChangesTheMinimumLevelWhileTheAppRuns()
        {
            using (ServiceProvider provider = Build())
            {
                ILogger app = provider.GetRequiredService<ILoggerFactory>().CreateLogger(AppCategory);
                ILogger other = provider.GetRequiredService<ILoggerFactory>().CreateLogger("Microsoft.Something");

                Assert.False(app.IsEnabled(LogLevel.Debug));
                Assert.True(app.IsEnabled(LogLevel.Information));

                provider.GetRequiredService<LogLevelSwitch>().Detailed = true;
                Assert.True(app.IsEnabled(LogLevel.Debug));
                Assert.False(app.IsEnabled(LogLevel.Trace));
                Assert.False(other.IsEnabled(LogLevel.Debug));
                Assert.True(other.IsEnabled(LogLevel.Information));

                provider.GetRequiredService<LogLevelSwitch>().Detailed = false;
                Assert.False(app.IsEnabled(LogLevel.Debug));
            }
        }

        [Fact]
        public void LOG003_TheSwitchPicksTheMinimumLevelPerCategory()
        {
            var levels = new LogLevelSwitch(detailed: true);

            Assert.Equal(LogLevel.Debug, levels.MinimumLevelFor("GameControllerForZwift"));
            Assert.Equal(LogLevel.Debug, levels.MinimumLevelFor("GameControllerForZwift.Gamepad.SDL2.SDL2InputService"));
            Assert.Equal(LogLevel.Information, levels.MinimumLevelFor("GameControllerForZwiftOther"));
            Assert.Equal(LogLevel.Information, levels.MinimumLevelFor("System.Net.Http"));
            Assert.False(levels.IsEnabled("GameControllerForZwift.X", LogLevel.None));

            levels.Detailed = false;
            Assert.Equal(LogLevel.Information, levels.MinimumLevelFor("GameControllerForZwift.X"));
        }

        [Fact]
        public void LOG020_LOG021_TheEventLogGetsWarningsAndAboveOnly()
        {
            string? source = null;
            using (ServiceProvider provider = Build(s =>
            {
                source = s;
                return _sink;
            }))
            {
                ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(AppCategory);
                logger.Write(LogLevel.Information, "info");
                logger.Write(LogLevel.Warning, "warn");
                logger.Write(LogLevel.Error, "error", new InvalidOperationException("boom"));
                logger.Write(LogLevel.Critical, "critical");
            }

            Assert.Equal("GameControllerForZwift", source);
            Assert.Equal(3, _sink.Entries.Count);
            Assert.Equal(EventLogEntryType.Warning, _sink.Entries[0].Type);
            Assert.Contains("warn", _sink.Entries[0].Message, StringComparison.Ordinal);
            Assert.Contains(AppCategory, _sink.Entries[0].Message, StringComparison.Ordinal);
            Assert.Equal(EventLogEntryType.Error, _sink.Entries[1].Type);
            Assert.Contains("InvalidOperationException: boom", _sink.Entries[1].Message, StringComparison.Ordinal);
            Assert.Equal(EventLogEntryType.Error, _sink.Entries[2].Type);
            Assert.True(_sink.Disposed);
        }

        [Fact]
        public void LOG020_TheEventLogLoggerIsEnabledFromWarningUp()
        {
            using var provider = new CustomMessageEventLogLoggerProvider(_sink, new LogRedactor(null, null));
            ILogger logger = provider.CreateLogger("x");

            Assert.False(logger.IsEnabled(LogLevel.Debug));
            Assert.False(logger.IsEnabled(LogLevel.Information));
            Assert.True(logger.IsEnabled(LogLevel.Warning));
            Assert.True(logger.IsEnabled(LogLevel.Critical));
            Assert.False(logger.IsEnabled(LogLevel.None));
        }

        [Fact]
        public void LOG022_WithoutAUsableSourceTheEventLogIsSkippedQuietly()
        {
            using (ServiceProvider provider = Build(_ => null))
            {
                ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(AppCategory);

                Exception? thrown = Record.Exception(() => logger.Write(LogLevel.Error, "no event log"));

                Assert.Null(thrown);
            }

            Assert.Contains("no event log", LogText(), StringComparison.Ordinal);
            Assert.Empty(_sink.Entries);
        }

        [Fact]
        public void LOG014_AnEventLogThatFailsNeverThrows()
        {
            using var provider = new CustomMessageEventLogLoggerProvider(new ThrowingSink(), new LogRedactor(null, null));
            ILogger logger = provider.CreateLogger("x");

            Assert.Null(Record.Exception(() => logger.Write(LogLevel.Error, "fails")));
        }

        [Fact]
        public void LOG030_TheEventLogGetsMaskedText()
        {
            using var provider = new CustomMessageEventLogLoggerProvider(_sink, new LogRedactor(@"C:\Users\ericl", "ericl"));

            provider.CreateLogger("x").Write(LogLevel.Warning, @"from 10.1.2.3 in C:\Users\ericl\a");

            Assert.Contains(@"from <ip> in %USERPROFILE%\a", _sink.Entries.Single().Message, StringComparison.Ordinal);
        }

        [Fact]
        public void LOG020_ALongEntryIsCutToWhatTheEventLogAccepts()
        {
            using var provider = new CustomMessageEventLogLoggerProvider(_sink, new LogRedactor(null, null));

            provider.CreateLogger("x").Write(LogLevel.Error, new string('a', 50_000));

            Assert.True(_sink.Entries.Single().Message.Length <= 32_766);
        }

        [Fact]
        public void LOG040_StartupLogsTheVersionWindowsAndRuntime()
        {
            using (ServiceProvider provider = Build())
            {
                StartupLog.Write(provider.GetRequiredService<ILogger<AppLoggingTests>>(), "1.2.3", detailed: false);
            }

            string text = LogText();
            Assert.Contains("Game Controller for Zwift 1.2.3 started", text, StringComparison.Ordinal);
            Assert.Contains("Windows: ", text, StringComparison.Ordinal);
            Assert.Contains("Runtime: .NET", text, StringComparison.Ordinal);
        }

        private sealed class ThrowingSink : IEventLogSink
        {
            public void Write(string message, EventLogEntryType type, int eventId) => throw new InvalidOperationException("no event log");

            public void Dispose()
            {
            }
        }
    }
}
