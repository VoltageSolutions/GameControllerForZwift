using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.ViewModels;
using GameControllerForZwift.UI.WPF.ViewModels.Setup;
using NSubstitute;

namespace GameControllerForZwift.UI.WPF.Tests.ViewModels.Setup
{
    /// <summary>The first-run screens and the paths between them (docs/spec/screens/setup.md).</summary>
    [Collection(GameControllerForZwift.UnitTests.WpfWindows.Name)]
    public class SetupFlowViewModelTests
    {
        [Fact]
        public void SCRSETUP046_SCRSETUP048_FirstRunStartsOnWelcomeAndGetStartedOpensConnect()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);

            context.Flow.Start();

            var welcome = context.Step<WelcomeStepViewModel>();
            Assert.Equal(0, welcome.StepNumber);
            Assert.False(context.Flow.ShowsSteps);
            Assert.False(context.Flow.CanGoBack);

            welcome.GetStartedCommand.Execute(null);

            context.Step<ConnectStepViewModel>();
            Assert.True(context.Flow.ShowsSteps);
            Assert.Equal(1, context.Flow.StepNumber);
            Assert.True(context.Flow.CanGoBack);

            context.Flow.Back();
            context.Step<WelcomeStepViewModel>();
            Assert.False(context.Flow.ShowsSteps);
        }

        [Fact]
        public void SCRSETUP001_SCRSETUP002_SCRSETUP003_TheFirstPressLightsAndEnablesContinue()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            var step = context.Step<ConnectStepViewModel>();
            Assert.False(step.ContinueCommand.CanExecute(null));
            Assert.Empty(step.PressedStatus);
            Assert.Equal(ControllerKind.Xbox, step.Kind);

            context.Press(pad, d => d.LeftBumper = true);

            Assert.Equal(ControllerInput.LeftBumper, step.PressedInput);
            Assert.Equal("Got it. That's the Left bumper.", step.PressedStatus);
            Assert.True(step.ContinueCommand.CanExecute(null));

            // Every press moves the light and names the latest button, in the case the Buttons screen uses.
            context.Press(pad, d => d.A = true);
            Assert.Equal(ControllerInput.A, step.PressedInput);
            Assert.Equal("Got it. That's the A button.", step.PressedStatus);
        }

        [Fact]
        public void SCRSETUP051_SCRBTN055_ThePressedLineNamesTheButtonInThePressedControllersWords()
        {
            var pad = new PressableController("DualSense Wireless Controller", ControllerKind.PlayStationDualSense);
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            var step = context.Step<ConnectStepViewModel>();

            context.Press(pad, d => d.B = true);
            Assert.Equal("Got it. That's the Circle button.", step.PressedStatus);

            context.Press(pad, d => d.LeftBumper = true);
            Assert.Equal("Got it. That's the L1 button.", step.PressedStatus);
        }

        [Fact]
        public void SCRSETUP051_TryAShiftNamesTheButtonInTheSelectedControllersWords()
        {
            var pad = new PressableController("DualSense Wireless Controller", ControllerKind.PlayStationDualSense);
            using var context = new SetupTestContext(pad);
            context.MapBumperToShiftUp();
            context.WalkToTryShift(pad);
            var step = context.Step<TryShiftStepViewModel>();

            Assert.Equal("Start pedaling in Zwift, then press R1. Your gear should go up by one.", step.Instruction);

            context.Press(pad, d => d.RightBumper = true);

            Assert.Equal("R1", step.PressedChip);
        }

        [Fact]
        public void SCRSETUP030_APressOnlyFinds_ItNeverMovesOn()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();

            context.Press(pad, d => d.A = true);
            context.Press(pad, d => d.B = true);

            context.Step<ConnectStepViewModel>();
        }

        [Fact]
        public void SCRSETUP030_AButtonHeldFromTheStartIsNotAPress()
        {
            var pad = new PressableController { Data = new ControllerData { A = true } };
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();

            context.Flow.Poll();
            context.Flow.Poll();

            Assert.Null(context.Step<ConnectStepViewModel>().PressedInput);
        }

        [Fact]
        public void SCRSETUP004_WithNoController_ItLooksAndKeepsTheWaysOut()
        {
            using var context = new SetupTestContext();
            context.StartAtConnect();
            var step = context.Step<ConnectStepViewModel>();

            Assert.True(step.IsLooking);
            Assert.False(step.ContinueCommand.CanExecute(null));
            Assert.True(step.PairBluetoothCommand.CanExecute(null));

            context.Connect(new PressableController());
            Assert.False(step.IsLooking);
        }

        [Fact]
        public void SCRSETUP043_SCRSETUP044_TheScreenHasTwoStates()
        {
            using var context = new SetupTestContext();
            context.StartAtConnect();
            var step = context.Step<ConnectStepViewModel>();

            Assert.Equal("Connect your controller", step.Title);
            Assert.Equal("Looking for your controller...", step.Body);
            Assert.True(step.IsLooking);
            Assert.False(step.HasController);

            context.Connect(new PressableController("Xbox Series X Controller"));

            Assert.Equal("Let's check your controller", step.Title);
            Assert.Equal("Your Xbox Series X Controller is connected. Press any button so we know the app can see it.", step.Body);
            Assert.True(step.HasController);
            Assert.False(step.IsLooking);
            Assert.True(step.PairBluetoothCommand.CanExecute(null));
        }

        [Fact]
        public void SCRSETUP043_TheBodyNamesTheControllerYouPressed()
        {
            var first = new PressableController("First pad");
            var second = new PressableController("Second pad");
            using var context = new SetupTestContext(first, second);
            context.StartAtConnect();
            var step = context.Step<ConnectStepViewModel>();

            context.Press(second, d => d.A = true);

            Assert.StartsWith("Your Second pad is connected.", step.Body, StringComparison.Ordinal);
        }

        [Fact]
        public void SCRSETUP045_TheHintShowsWhileContinueIsDisabled()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            var step = context.Step<ConnectStepViewModel>();
            var changed = new List<string?>();
            step.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            Assert.True(step.ShowContinueHint);
            Assert.Equal("Press a button on your controller first.", step.ContinueHint);

            context.Press(pad, d => d.A = true);

            Assert.False(step.ShowContinueHint);
            Assert.Empty(step.ContinueHint);
            Assert.Contains(nameof(ConnectStepViewModel.ContinueHint), changed);
            Assert.Contains(nameof(ConnectStepViewModel.ShowContinueHint), changed);
        }

        [Fact]
        public void SCRSETUP049_TheIllustrationGetsTheLiveValues()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            var step = context.Step<ConnectStepViewModel>();
            var changed = new List<string?>();
            step.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            var values = new ControllerData { LeftTrigger = 20000 };

            context.Controllers.CurrentControllerValues = values;

            Assert.Same(values, step.ControllerValues);
            Assert.Contains(nameof(ConnectStepViewModel.ControllerValues), changed);
        }

        [Fact]
        public void SCRSETUP002_ContinueIsDisabledAgainWhenThePressedControllerLeaves()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            context.Press(pad, d => d.A = true);

            context.Disconnect(pad);

            var step = context.Step<ConnectStepViewModel>();
            Assert.False(step.ContinueCommand.CanExecute(null));
            Assert.Null(step.PressedInput);
        }

        [Fact]
        public void SCRSETUP007_SCRSETUP008_SeveralControllers_AskWhichOne()
        {
            var first = new PressableController("First");
            var second = new PressableController("Second");
            using var context = new SetupTestContext(first, second);
            context.StartAtConnect();
            context.Press(first, d => d.A = true);

            context.Step<ConnectStepViewModel>().ContinueCommand.Execute(null);
            var choose = context.Step<ChooseStepViewModel>();
            Assert.False(choose.ContinueCommand.CanExecute(null));

            context.Press(second, d => d.X = true);

            Assert.Equal(["Second"], choose.Choices.Where(c => c.IsPicked).Select(c => c.Name));
            Assert.Equal("Selected", choose.Choices[1].Detail);
            choose.ContinueCommand.Execute(null);
            Assert.Same(second.Controller, context.Controllers.SelectedController);
            context.Step<NetworkStepViewModel>();
        }

        [Fact]
        public void SCRSETUP008_AControllerCanAlsoBeChosenWithTheMouse()
        {
            var first = new PressableController("First");
            var second = new PressableController("Second");
            using var context = new SetupTestContext(first, second);
            context.StartAtConnect();
            context.Press(first, d => d.A = true);
            context.Step<ConnectStepViewModel>().ContinueCommand.Execute(null);
            var choose = context.Step<ChooseStepViewModel>();

            choose.ChooseCommand.Execute(choose.Choices[0]);
            choose.ChooseCommand.Execute(null);
            context.Connect(new PressableController("Third"));

            Assert.Equal(3, choose.Choices.Count);
            Assert.True(choose.Choices[0].IsPicked);
        }

        [Fact]
        public void SCRSETUP010_SCRSETUP011_PairingShowsStepsAndOpensWindowsSettings()
        {
            using var context = new SetupTestContext();
            context.StartAtConnect();
            context.Step<ConnectStepViewModel>().PairBluetoothCommand.Execute(null);
            var pair = context.Step<PairBluetoothStepViewModel>();

            Assert.Equal(["Xbox", "PlayStation", "Switch Pro", "Something else"], pair.Kinds.Select(k => k.Name));
            Assert.All(pair.Kinds, k => Assert.Equal(3, k.Steps.Count));
            pair.SelectedKind = pair.Kinds[1];
            pair.OpenBluetoothCommand.Execute(null);

            Assert.Equal(["ms-settings:bluetooth"], context.OpenedUris);
        }

        [Fact]
        public void SCRSETUP010_ANewControllerReturnsToConnect()
        {
            using var context = new SetupTestContext();
            context.StartAtConnect();
            context.Step<ConnectStepViewModel>().PairBluetoothCommand.Execute(null);

            context.Connect(new PressableController());

            Assert.False(context.Step<ConnectStepViewModel>().IsLooking);
        }

        [Fact]
        public async Task SCRSETUP038_TheNetworkStartsOnlyWhenContinueIsPressedOnThePermissionScreen()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            context.Press(pad, d => d.A = true);
            context.Step<ConnectStepViewModel>().ContinueCommand.Execute(null);
            Assert.False(context.Network.HasStarted);

            context.Step<NetworkStepViewModel>().ContinueCommand.Execute(null);
            await context.Network.Completion;

            Assert.Equal(1, context.NetworkStarts);
            context.Flow.Back();
            context.Step<NetworkStepViewModel>().ContinueCommand.Execute(null);
            Assert.Equal(1, context.NetworkStarts);
        }

        [Fact]
        public void SCRSETUP018_SCRSETUP019_SCRSETUP020_SCRSETUP034_PairingShowsOnlyTheConnection()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            context.Press(pad, d => d.A = true);
            context.Step<ConnectStepViewModel>().ContinueCommand.Execute(null);
            context.Step<NetworkStepViewModel>().ContinueCommand.Execute(null);
            var pair = context.Step<PairZwiftStepViewModel>();

            Assert.Equal("Waiting for Zwift...", pair.ZwiftStatusText);
            Assert.True(pair.ContinueCommand.CanExecute(null));
            Assert.Equal(3, pair.Steps.Count);
            Assert.Contains("Voltage Gamepad", pair.Steps[0], StringComparison.Ordinal);

            context.SetZwift(true);

            Assert.True(pair.IsZwiftConnected);
            Assert.Equal("Zwift is connected", pair.ZwiftStatusText);
        }

        [Fact]
        public void SCRSETUP035_HelpOpensInsideFirstRunAndItsLinkComesBack()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.StartAtConnect();
            context.Press(pad, d => d.A = true);
            context.Step<ConnectStepViewModel>().ContinueCommand.Execute(null);
            context.Step<NetworkStepViewModel>().ContinueCommand.Execute(null);
            context.Step<PairZwiftStepViewModel>().HelpCommand.Execute(null);

            HelpViewModel help = context.Step<HelpStepViewModel>().Help;
            help.OpenConnectionsCommand.Execute(null);

            context.Step<PairZwiftStepViewModel>();
            context.Navigation.DidNotReceiveWithAnyArgs().NavigateToRoot(default!);
        }

        [Fact]
        public void SCRSETUP025_TryAShiftNamesTheButtonAndShowsThePress()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.MapBumperToShiftUp();
            context.WalkToTryShift(pad);
            var step = context.Step<TryShiftStepViewModel>();

            Assert.Equal("Start pedaling in Zwift, then press RB. Your gear should go up by one.", step.Instruction);
            Assert.True(step.HasNoPress);

            context.Press(pad, d => d.A = true);
            Assert.True(step.HasNoPress);

            context.Press(pad, d => d.RightBumper = true);

            Assert.True(step.HasPress);
            Assert.Equal("RB", step.PressedChip);
            Assert.Equal("Shift up", step.PressedFunction);
        }

        [Fact]
        public void SCRSETUP025_WithNoShiftUpButton_TheInstructionDoesNotNameOne()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.WalkToTryShift(pad);

            Assert.Equal("Start pedaling in Zwift, then shift up. Your gear should go up by one.",
                context.Step<TryShiftStepViewModel>().Instruction);
        }

        [Fact]
        public void SCRSETUP027_SCRSETUP028_SCRSETUP029_ChecksSayWhatWasSent()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.MapBumperToShiftUp();
            context.WalkToTryShift(pad);
            context.SetZwift(true);
            context.Press(pad, d => d.RightBumper = true);
            context.Time.Advance(TimeSpan.FromSeconds(2));

            context.Step<TryShiftStepViewModel>().NotYetCommand.Execute(null);
            var checks = context.Step<ChecksStepViewModel>();

            Assert.Equal("Shift up sent to Zwift, 2 seconds ago", checks.Summary);
            Assert.Equal(4, checks.Checks.Count);
            Assert.Equal("You are pedaling.", checks.Checks[0]);

            checks.TryAgainCommand.Execute(null);
            Assert.True(context.Step<TryShiftStepViewModel>().HasNoPress);
        }

        [Theory]
        [InlineData(0, "just now")]
        [InlineData(1, "1 second ago")]
        [InlineData(59, "59 seconds ago")]
        [InlineData(60, "1 minute ago")]
        [InlineData(180, "3 minutes ago")]
        public void SCRSETUP028_TheAgeOfTheShiftIsInWords(int seconds, string expected)
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.MapBumperToShiftUp();
            context.WalkToTryShift(pad);
            context.SetZwift(true);
            context.Press(pad, d => d.RightBumper = true);
            context.Step<TryShiftStepViewModel>().NotYetCommand.Execute(null);

            context.Time.Advance(TimeSpan.FromSeconds(seconds));
            context.Flow.Poll();

            Assert.EndsWith(expected, context.Step<ChecksStepViewModel>().Summary, StringComparison.Ordinal);
        }

        [Fact]
        public void SCRSETUP028_WithoutZwift_NothingIsClaimedAsSent()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.MapBumperToShiftUp();
            context.WalkToTryShift(pad);
            context.Press(pad, d => d.RightBumper = true);

            context.Step<TryShiftStepViewModel>().NotYetCommand.Execute(null);

            Assert.Equal("No shift has gone to Zwift yet.", context.Step<ChecksStepViewModel>().Summary);
        }

        [Theory]
        [InlineData("yes")]
        [InlineData("skip")]
        [InlineData("skipFromChecks")]
        public void SCRSETUP026_SCRSETUP036_EndingFirstRun_RecordsItAndFinishes(string way)
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            int finished = 0;
            context.Flow.Finished += (_, _) => finished++;
            context.WalkToTryShift(pad);
            var step = context.Step<TryShiftStepViewModel>();

            if (way == "yes")
            {
                step.YesCommand.Execute(null);
            }
            else if (way == "skip")
            {
                step.SkipCommand.Execute(null);
            }
            else
            {
                step.NotYetCommand.Execute(null);
                context.Step<ChecksStepViewModel>().SkipCommand.Execute(null);
            }

            Assert.Equal(1, finished);
            Assert.Null(context.Flow.Current);
            Assert.False(context.Flow.CanGoBack);
        }

        [Fact]
        public void SCRSETUP041_BackWalksThroughTheScreensInReverse()
        {
            var pad = new PressableController();
            using var context = new SetupTestContext(pad);
            context.WalkToTryShift(pad);
            Assert.Equal(2, context.Flow.StepNumber);

            context.Flow.Back();
            context.Step<PairZwiftStepViewModel>();
            context.Flow.BackCommand.Execute(null);
            context.Step<NetworkStepViewModel>();
            context.Flow.Back();
            context.Step<ConnectStepViewModel>();
            Assert.Equal(1, context.Flow.StepNumber);
            Assert.True(context.Flow.CanGoBack);

            context.Flow.Back();
            context.Step<WelcomeStepViewModel>();
            Assert.False(context.Flow.CanGoBack);

            context.Flow.Back();
            context.Step<WelcomeStepViewModel>();
        }
    }
}
