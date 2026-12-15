using GameControllerForZwift.UI.WPF.Startup;
using GameControllerForZwift.UI.WPF.ViewModels;
using GameControllerForZwift.UI.WPF.ViewModels.Setup;
using NSubstitute;
using Microsoft.Extensions.Logging.Abstractions;
using System.Windows;

namespace GameControllerForZwift.UI.WPF.Tests.ViewModels.Setup
{
    /// <summary>Whether first run shows, when the network starts, and how it ends (docs/spec/screens/setup.md).</summary>
    [Collection(GameControllerForZwift.UnitTests.WpfWindows.Name)]
    public class FirstRunTests
    {
        private static Window NewWindow(WindowState state = WindowState.Normal) => new()
        {
            WindowState = state,
            ShowActivated = false,
            ShowInTaskbar = false,
            Width = 200,
            Height = 200,
            Left = -20000,
            Top = -20000,
        };

        private static void Run(Action<SetupTestContext> test) => GameControllerForZwift.UnitTests.TestApplication.Run(() =>
        {
            using var context = new SetupTestContext(new PressableController());
            test(context);
        });

        [Fact]
        public void SCRSETUP040_SCRSETUP038_WithNoRecord_FirstRunShowsAndTheNetworkWaits() => Run(context =>
        {
            context.FirstRun.Run(NewWindow());

            Assert.Same(context.Flow, context.Shell.Setup);
            Assert.True(context.Shell.IsFirstRun);
            Assert.IsType<WelcomeStepViewModel>(context.Flow.Current);
            Assert.False(context.Network.HasStarted);
        });

        [Fact]
        public void SCRSETUP038_AfterFirstRun_TheNetworkStartsAtLaunch() => Run(context =>
        {
            context.Configuration.Settings.SetFirstRunFinished(true);

            context.FirstRun.Run(NewWindow());
            context.Network.Completion.Wait(TimeSpan.FromSeconds(5));

            Assert.False(context.Shell.IsFirstRun);
            Assert.Null(context.Flow.Current);
            Assert.Equal(1, context.NetworkStarts);
        });

        [Fact]
        public void SCRSETUP039_StartedMinimized_FirstRunWaitsUntilTheWindowOpens() => Run(context =>
        {
            Window window = NewWindow(WindowState.Minimized);
            window.Show();
            try
            {
                context.FirstRun.Run(window);
                Assert.True(context.Shell.IsFirstRun);
                Assert.Null(context.Flow.Current);
                Assert.Equal(WindowState.Minimized, window.WindowState);

                window.WindowState = WindowState.Normal;

                Assert.IsType<WelcomeStepViewModel>(context.Flow.Current);
                SetupStepViewModel first = context.Flow.Current!;

                // Minimizing and opening again does not restart it.
                window.WindowState = WindowState.Minimized;
                window.WindowState = WindowState.Normal;
                Assert.Same(first, context.Flow.Current);
            }
            finally
            {
                window.Close();
            }
        });

        [Fact]
        public void SCRSETUP026_SCRSETUP040_Finishing_RecordsItAndOpensRide() => Run(context =>
        {
            context.FirstRun.Run(NewWindow());

            context.Flow.Finish();

            Assert.True(context.Configuration.Settings.GetFirstRunFinished());
            Assert.False(context.Shell.IsFirstRun);
            context.Navigation.Received().NavigateToRoot(typeof(RideViewModel));
            Assert.True(context.Network.HasStarted);
        });

        [Fact]
        public void SCRHELP008_SetUpAgain_ShowsFirstRunAgain() => Run(context =>
        {
            context.Configuration.Settings.SetFirstRunFinished(true);
            var help = new HelpViewModel(context.Configuration.Dialogs, context.Navigation, restartSetup: context.FirstRun.Restart);

            help.RestartSetupCommand.Execute(null);

            Assert.False(context.Configuration.Settings.GetFirstRunFinished());
            Assert.True(context.Shell.IsFirstRun);
            Assert.IsType<WelcomeStepViewModel>(context.Flow.Current);
        });

        [Fact]
        public void SCRSETUP041_TheShellsBackGoesToThePreviousScreenOfFirstRun() => Run(context =>
        {
            context.FirstRun.Run(NewWindow());
            Assert.IsType<WelcomeStepViewModel>(context.Flow.Current);
            Assert.False(context.Shell.BackCommand.CanExecute(null));

            ((WelcomeStepViewModel)context.Flow.Current!).GetStartedCommand.Execute(null);
            Assert.True(context.Shell.BackCommand.CanExecute(null));
            ((ConnectStepViewModel)context.Flow.Current!).PairBluetoothCommand.Execute(null);
            Assert.True(context.Shell.BackCommand.CanExecute(null));
            context.Shell.BackCommand.Execute(null);

            Assert.IsType<ConnectStepViewModel>(context.Flow.Current);
            context.Shell.Setup = null;
            context.Shell.Setup = null;
            Assert.False(context.Shell.IsFirstRun);
        });

        [Fact]
        public async Task SCRSETUP038_AFailedNetworkStartCanBeTriedAgain()
        {
            int attempts = 0;
            var network = new NetworkStartup(() =>
            {
                attempts++;
                return attempts == 1 ? Task.FromException(new InvalidOperationException("no port")) : Task.CompletedTask;
            }, NullLogger<NetworkStartup>.Instance);

            network.Start();
            await network.Completion;
            Assert.False(network.HasStarted);

            network.Start();
            await network.Completion;
            network.Start();

            Assert.True(network.HasStarted);
            Assert.Equal(2, attempts);
        }
    }
}
