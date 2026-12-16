using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.Core.Configurations;
using GameControllerForZwift.UI.WPF.Dialogs;
using GameControllerForZwift.UI.WPF.Localization;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.WPF.Logging;
using System.IO;

namespace GameControllerForZwift.UI.WPF.ViewModels
{
    /// <summary>One common problem on the Help and feedback screen, with its short plain fix (SCR-HELP-001).</summary>
    /// <param name="Title">The problem, in the words a rider would use.</param>
    /// <param name="Fix">What to do about it.</param>
    public sealed record HelpProblem(string Title, string Fix);

    /// <summary>View model of the Help and feedback screen (docs/spec/screens/help.md).</summary>
    public sealed partial class HelpViewModel : ObservableObject
    {
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;
        private readonly string _logsFolder;
        private readonly Action? _openConnections;
        private readonly Action? _restartSetup;
        private readonly IAppSettingsStore? _settings;
        private readonly LogLevelSwitch? _logLevels;
        private bool _detailedLogs;

        /// <summary>Creates the Help and feedback screen's view model.</summary>
        /// <param name="dialogService">Opens folders and links.</param>
        /// <param name="navigationService">Moves between screens.</param>
        /// <param name="logsFolder">The log folder, or null for the one in the app's data folder.</param>
        /// <param name="openConnections">Where the Connections link goes, or null for the Connections tab.</param>
        /// <param name="restartSetup">Shows first run again, or null where the screen has no Set up again row (SCR-HELP-008).</param>
        /// <param name="settings">Keeps Detailed logs, or null where the screen has no Detailed logs row (SCR-HELP-010).</param>
        /// <param name="logLevels">Applies Detailed logs right away, or null where the screen has no Detailed logs row (SCR-HELP-010).</param>
        public HelpViewModel(
            IDialogService dialogService,
            INavigationService navigationService,
            string? logsFolder = null,
            Action? openConnections = null,
            Action? restartSetup = null,
            IAppSettingsStore? settings = null,
            LogLevelSwitch? logLevels = null)
        {
            _settings = settings;
            _logLevels = logLevels;
            _detailedLogs = logLevels?.Detailed ?? false;
            _openConnections = openConnections;
            _restartSetup = restartSetup;
            ArgumentNullException.ThrowIfNull(dialogService);
            ArgumentNullException.ThrowIfNull(navigationService);
            _dialogs = dialogService;
            _navigation = navigationService;
            _logsFolder = logsFolder ?? AppDataPaths.LogsFolder;

            Problems =
            [
                new(Localizer.Get("HelpProblemSeeTitle"), Localizer.Get("HelpProblemSeeFix")),
                new(Localizer.Get("HelpProblemButtonTitle"), Localizer.Get("HelpProblemButtonFix")),
                new(Localizer.Get("HelpProblemMissingTitle"), Localizer.Get("HelpProblemMissingFix")),
            ];
        }

        /// <summary>The common problems that are answered on this screen, in order (SCR-HELP-001).</summary>
        public IReadOnlyList<HelpProblem> Problems { get; }

        /// <summary>Gets a value indicating whether the Set up again row shows. First run does not offer it (SCR-HELP-008).</summary>
        public bool CanRestartSetup => _restartSetup is not null;

        /// <summary>Gets a value indicating whether the Detailed logs row shows (SCR-HELP-010).</summary>
        public bool CanChangeDetailedLogs => _settings is not null && _logLevels is not null;

        /// <summary>
        /// Gets or sets a value indicating whether Detailed logs is on. A change applies right away and is kept in settings
        /// (LOG-004, LOG-005).
        /// </summary>
        public bool DetailedLogs
        {
            get => _detailedLogs;
            set
            {
                if (!SetProperty(ref _detailedLogs, value))
                {
                    return;
                }

                _settings?.SetDetailedLogs(value);
                if (_logLevels is not null)
                {
                    _logLevels.Detailed = value;
                }
            }
        }

        /// <summary>Shows the first-run steps again. Mappings and settings stay as they are (SCR-HELP-008).</summary>
        [RelayCommand]
        private void RestartSetup() => _restartSetup?.Invoke();

        /// <summary>Opens the Connections tab, where the steps for "Zwift can't find Voltage Gamepad" are (SCR-HELP-002).</summary>
        [RelayCommand]
        private void OpenConnections()
        {
            // First run has no tabs, so it gives its own way back to the steps.
            if (_openConnections is not null)
            {
                _openConnections();
                return;
            }

            _navigation.NavigateToRoot(typeof(ConnectionsViewModel));
        }

        /// <summary>Opens the log folder, creating it first (SCR-HELP-003).</summary>
        [RelayCommand]
        private void OpenLogsFolder()
        {
            try
            {
                Directory.CreateDirectory(_logsFolder);
                _dialogs.OpenFolder(_logsFolder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _dialogs.ShowError(Localizer.Get("SettingsOpenFolderErrorTitle"), ex.Message);
            }
        }

        /// <summary>Opens GitHub to start an issue. The row says what to attach (SCR-HELP-004).</summary>
        [RelayCommand]
        private void ReportProblem() => _dialogs.OpenUrl(ProjectLinks.NewIssue);

        /// <summary>Opens the Issues page of the project on GitHub (SCR-HELP-006).</summary>
        [RelayCommand]
        private void SendFeedback() => _dialogs.OpenUrl(ProjectLinks.Issues);
    }
}
