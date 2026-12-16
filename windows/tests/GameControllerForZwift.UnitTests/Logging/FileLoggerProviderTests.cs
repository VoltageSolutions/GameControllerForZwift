using GameControllerForZwift.WPF.Logging;
using Microsoft.Extensions.Logging;

namespace GameControllerForZwift.UnitTests.Logging
{
    /// <summary>The daily log file (docs/spec/features/logging.md, LOG-010 to LOG-015).</summary>
    public sealed class FileLoggerProviderTests : IDisposable
    {
        private const string Category = "GameControllerForZwift.Network.Thing";

        private static readonly DateTimeOffset Start = new(2026, 12, 15, 23, 59, 58, TimeSpan.Zero);

        private readonly TempLogFolder _folder = new();
        private readonly ManualClock _clock = new(Start);
        private readonly LogLevelSwitch _levels = new();
        private readonly LogRedactor _redactor = new(@"C:\Users\ericl", "ericl");

        public void Dispose() => _folder.Dispose();

        private FileLoggerProvider Create(string? path = null) => new(path ?? _folder.Path, _levels, _redactor, _clock);

        [Fact]
        public void LOG010_TheFileIsNamedAfterTheLocalDate()
        {
            Assert.Equal("gcfz-20261215.log", FileLoggerProvider.FileNameFor(new DateTime(2026, 12, 15, 23, 0, 0, DateTimeKind.Local)));
            Assert.Equal("gcfz-20260102.log", FileLoggerProvider.FileNameFor(new DateTime(2026, 1, 2)));
        }

        [Fact]
        public void LOG010_ANewDayStartsANewFile()
        {
            using (FileLoggerProvider provider = Create())
            {
                ILogger logger = provider.CreateLogger(Category);
                logger.Write(LogLevel.Information, "before midnight");
                _clock.Advance(TimeSpan.FromSeconds(5));
                logger.Write(LogLevel.Information, "after midnight");
            }

            Assert.Equal(["gcfz-20261215.log", "gcfz-20261216.log"], _folder.Files());
            Assert.Contains("before midnight", _folder.Read("gcfz-20261215.log"), StringComparison.Ordinal);
            Assert.Contains("after midnight", _folder.Read("gcfz-20261216.log"), StringComparison.Ordinal);
        }

        [Fact]
        public void LOG010_ARestartOnTheSameDayAppendsToTheFile()
        {
            for (int i = 0; i < 2; i++)
            {
                using FileLoggerProvider provider = Create();
                provider.CreateLogger(Category).Write(LogLevel.Information, "run " + i);
            }

            string text = _folder.Read("gcfz-20261215.log");
            Assert.Contains("run 0", text, StringComparison.Ordinal);
            Assert.Contains("run 1", text, StringComparison.Ordinal);
        }

        [Fact]
        public void LOG011_AnEntryHasTimestampLevelCategoryMessageAndException()
        {
            using (FileLoggerProvider provider = Create())
            {
                provider.CreateLogger(Category).Write(LogLevel.Error, "it broke", new InvalidOperationException("bad state"));
            }

            string[] lines = _folder.Read("gcfz-20261215.log").Split(Environment.NewLine);
            Assert.Equal("2026-12-15 23:59:58.000 ERR GameControllerForZwift.Network.Thing: it broke", lines[0]);
            Assert.Contains("System.InvalidOperationException: bad state", lines[1], StringComparison.Ordinal);
        }

        [Fact]
        public void LOG030_LOG031_PrivateDetailsAreMaskedBeforeTheyAreWritten()
        {
            using (FileLoggerProvider provider = Create())
            {
                provider.CreateLogger(Category).Write(LogLevel.Warning, @"Zwift at 192.168.1.20 pad AA:BB:CC:DD:EE:FF file C:\Users\ericl\x.json");
            }

            string text = _folder.Read("gcfz-20261215.log");
            Assert.Contains(@"Zwift at <ip> pad <mac> file %USERPROFILE%\x.json", text, StringComparison.Ordinal);
            Assert.DoesNotContain("192.168", text, StringComparison.Ordinal);
        }

        [Fact]
        public void LOG003_DebugIsNotWrittenByDefault()
        {
            using (FileLoggerProvider provider = Create())
            {
                ILogger logger = provider.CreateLogger(Category);
                Assert.False(logger.IsEnabled(LogLevel.Debug));
                Assert.True(logger.IsEnabled(LogLevel.Information));
                logger.Write(LogLevel.Debug, "hidden");
                logger.Write(LogLevel.Information, "shown");
            }

            string text = _folder.Read("gcfz-20261215.log");
            Assert.DoesNotContain("hidden", text, StringComparison.Ordinal);
            Assert.Contains("shown", text, StringComparison.Ordinal);
        }

        [Fact]
        public void LOG004_DetailedLogsAddsDebugForAppCategoriesOnly()
        {
            using (FileLoggerProvider provider = Create())
            {
                ILogger app = provider.CreateLogger(Category);
                ILogger other = provider.CreateLogger("Microsoft.Hosting.Thing");
                _levels.Detailed = true;
                app.Write(LogLevel.Debug, "app detail");
                other.Write(LogLevel.Debug, "other detail");
                _levels.Detailed = false;
                app.Write(LogLevel.Debug, "after off");
            }

            string text = _folder.Read("gcfz-20261215.log");
            Assert.Contains("app detail", text, StringComparison.Ordinal);
            Assert.DoesNotContain("other detail", text, StringComparison.Ordinal);
            Assert.DoesNotContain("after off", text, StringComparison.Ordinal);
        }

        [Fact]
        public void LOG012_LOG013_OldFilesAreDeletedWhenTheProviderStarts()
        {
            Directory.CreateDirectory(_folder.Path);
            string old = Path.Join(_folder.Path, "gcfz-20261101.log");
            File.WriteAllText(old, "old");
            File.SetLastWriteTimeUtc(old, Start.UtcDateTime - TimeSpan.FromDays(30));

            using (Create())
            {
            }

            Assert.Empty(_folder.Files());
        }

        [Fact]
        public void LOG014_AFolderThatCannotBeWrittenDropsTheLineWithoutThrowing()
        {
            // A file where the folder should be, so the folder can never be created.
            Directory.CreateDirectory(Path.GetDirectoryName(_folder.Path)!);
            File.WriteAllText(_folder.Path, "not a folder");

            FileLoggerProvider provider = Create();
            ILogger logger = provider.CreateLogger(Category);
            Exception? thrown = Record.Exception(() =>
            {
                logger.Write(LogLevel.Error, "lost", new InvalidOperationException("x"));
                logger.Write(LogLevel.Error, "lost again");
                provider.Dispose();
            });

            Assert.Null(thrown);
            Assert.Equal("not a folder", File.ReadAllText(_folder.Path));
        }

        [Fact]
        public void LOG014_AMessageThatCannotBeFormattedIsDroppedWithoutThrowing()
        {
            using FileLoggerProvider provider = Create();
            ILogger logger = provider.CreateLogger(Category);

            Exception? thrown = Record.Exception(() =>
                logger.Log(LogLevel.Information, new EventId(1), "state", null, (_, _) => throw new FormatException("bad format")));

            Assert.Null(thrown);
        }

        [Fact]
        public void LOG015_WhatIsQueuedIsWrittenWhenTheProviderIsDisposed()
        {
            using (FileLoggerProvider provider = Create())
            {
                ILogger logger = provider.CreateLogger(Category);
                for (int i = 0; i < 200; i++)
                {
                    logger.Write(LogLevel.Information, "line " + i);
                }
            }

            string[] lines = _folder.Read("gcfz-20261215.log").Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(200, lines.Length);
            Assert.EndsWith("line 199", lines[^1], StringComparison.Ordinal);
        }

        [Fact]
        public void LOG014_ALogFileThatIsOpenElsewhereCanStillBeRead()
        {
            using FileLoggerProvider provider = Create();
            provider.CreateLogger(Category).Write(LogLevel.Information, "first");
            provider.Dispose();

            using var stream = new FileStream(Path.Join(_folder.Path, "gcfz-20261215.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            Assert.True(stream.Length > 0);
        }
    }
}
