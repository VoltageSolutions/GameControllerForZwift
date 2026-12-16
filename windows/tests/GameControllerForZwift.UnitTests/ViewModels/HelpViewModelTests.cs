using GameControllerForZwift.UI.WPF;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.UI.WPF.ViewModels;
using GameControllerForZwift.WPF.Logging;
using NSubstitute;

namespace GameControllerForZwift.UI.WPF.Tests.ViewModels
{
    /// <summary>The Help and feedback screen (docs/spec/screens/help.md).</summary>
    public sealed class HelpViewModelTests : IDisposable
    {
        private readonly ConfigurationTestContext _context = new();
        private readonly INavigationService _navigation = Substitute.For<INavigationService>();

        public void Dispose() => _context.Dispose();

        private HelpViewModel Create(string? logs = null) => new(_context.Dialogs, _navigation, logs);

        [Fact]
        public void SCRHELP001_TheCommonProblemsEachHaveAPlainFix()
        {
            HelpViewModel viewModel = Create();

            Assert.NotEmpty(viewModel.Problems);
            Assert.All(viewModel.Problems, p =>
            {
                Assert.False(string.IsNullOrWhiteSpace(p.Title));
                Assert.False(string.IsNullOrWhiteSpace(p.Fix));
            });
            Assert.Contains(viewModel.Problems, p => p.Title == "Zwift can't see your controller");
        }

        [Fact]
        public void SCRHELP002_TheFindLinkOpensConnections()
        {
            Create().OpenConnectionsCommand.Execute(null);

            _navigation.Received(1).NavigateToRoot(typeof(ConnectionsViewModel));
        }

        [Fact]
        public void SCRHELP007_SCRHELP008_SetUpAgainShowsOnlyWhereItCanRestartSetup()
        {
            Assert.False(Create().CanRestartSetup);

            int restarts = 0;
            var viewModel = new HelpViewModel(_context.Dialogs, _navigation, restartSetup: () => restarts++);
            viewModel.RestartSetupCommand.Execute(null);

            Assert.True(viewModel.CanRestartSetup);
            Assert.Equal(1, restarts);
        }

        [Fact]
        public void SCRHELP003_OpenLogFolderCreatesAndOpensTheLogFolder()
        {
            string logs = Path.Join(_context.ConfigurationsFolder, "logs-test");

            Create(logs).OpenLogsFolderCommand.Execute(null);

            Assert.True(Directory.Exists(logs));
            Assert.Equal([logs], _context.Dialogs.OpenedFolders);
        }

        [Fact]
        public void SCRHELP010_DetailedLogsShowsOnlyWhereItCanBeKept()
        {
            Assert.False(Create().CanChangeDetailedLogs);
            Assert.False(Create().DetailedLogs);

            var viewModel = new HelpViewModel(_context.Dialogs, _navigation, settings: _context.Settings, logLevels: new LogLevelSwitch());

            Assert.True(viewModel.CanChangeDetailedLogs);
        }

        [Fact]
        public void LOG005_SCRHELP010_DetailedLogsAppliesRightAwayAndIsKept()
        {
            var levels = new LogLevelSwitch();
            var viewModel = new HelpViewModel(_context.Dialogs, _navigation, settings: _context.Settings, logLevels: levels);
            Assert.False(viewModel.DetailedLogs);

            viewModel.DetailedLogs = true;

            Assert.True(levels.Detailed);
            Assert.True(_context.Settings.GetDetailedLogs());

            viewModel.DetailedLogs = false;

            Assert.False(levels.Detailed);
            Assert.False(_context.Settings.GetDetailedLogs());
        }

        [Fact]
        public void LOG005_DetailedLogsStartsAsTheSwitchIs()
        {
            var viewModel = new HelpViewModel(_context.Dialogs, _navigation, settings: _context.Settings, logLevels: new LogLevelSwitch(detailed: true));

            Assert.True(viewModel.DetailedLogs);
        }

        [Fact]
        public void SCRHELP004_SCRHELP006_ReportAProblemAndSendFeedbackOpenGitHub()
        {
            HelpViewModel viewModel = Create();

            viewModel.ReportProblemCommand.Execute(null);
            viewModel.SendFeedbackCommand.Execute(null);

            Assert.Equal([ProjectLinks.NewIssue, ProjectLinks.Issues], _context.Dialogs.OpenedUrls);
            Assert.Equal("https://github.com/VoltageSolutions/GameControllerForZwift/issues", ProjectLinks.Issues);
        }
    }
}
