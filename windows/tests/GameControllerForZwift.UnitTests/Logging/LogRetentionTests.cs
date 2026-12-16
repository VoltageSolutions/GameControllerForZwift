using GameControllerForZwift.WPF.Logging;

namespace GameControllerForZwift.UnitTests.Logging
{
    /// <summary>Old log files are deleted at startup (docs/spec/features/logging.md, LOG-012 and LOG-013).</summary>
    public sealed class LogRetentionTests : IDisposable
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly TempLogFolder _folder = new();

        public void Dispose() => _folder.Dispose();

        private void Create(string name, int bytes, TimeSpan age)
        {
            Directory.CreateDirectory(_folder.Path);
            string path = Path.Join(_folder.Path, name);
            File.WriteAllText(path, new string('x', bytes));
            File.SetLastWriteTimeUtc(path, Now.UtcDateTime - age);
        }

        [Fact]
        public void LOG012_FilesOlderThanFourteenDaysAreDeleted()
        {
            Create("old.log", 10, TimeSpan.FromDays(15));
            Create("edge.log", 10, TimeSpan.FromDays(13));
            Create("new.log", 10, TimeSpan.FromHours(1));

            int deleted = LogRetention.Apply(_folder.Path, Now, LogRetention.MaxAge, LogRetention.MaxBytes);

            Assert.Equal(1, deleted);
            Assert.Equal(["edge.log", "new.log"], _folder.Files());
        }

        [Fact]
        public void LOG013_TheOldestFilesGoFirstUntilTheFolderFits()
        {
            Create("a.log", 10, TimeSpan.FromDays(3));
            Create("b.log", 10, TimeSpan.FromDays(2));
            Create("c.log", 10, TimeSpan.FromDays(1));

            int deleted = LogRetention.Apply(_folder.Path, Now, LogRetention.MaxAge, maxBytes: 25);

            Assert.Equal(1, deleted);
            Assert.Equal(["b.log", "c.log"], _folder.Files());
        }

        [Fact]
        public void LOG013_TheDefaultCapIsTwentyMegabytes()
        {
            Assert.Equal(20 * 1024 * 1024, LogRetention.MaxBytes);
            Assert.Equal(TimeSpan.FromDays(14), LogRetention.MaxAge);
        }

        [Fact]
        public void LOG012_OnlyLogFilesAreTouchedAndAMissingFolderIsFine()
        {
            Create("keep.txt", 10, TimeSpan.FromDays(100));

            Assert.Equal(0, LogRetention.Apply(_folder.Path, Now, LogRetention.MaxAge, LogRetention.MaxBytes));
            Assert.Equal(["keep.txt"], _folder.Files());
            Assert.Equal(0, LogRetention.Apply(Path.Join(_folder.Path, "missing"), Now, LogRetention.MaxAge, LogRetention.MaxBytes));
        }
    }
}
