using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.Core;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Localization;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>A shift that the app passed to a connected Zwift.</summary>
    public sealed record SentShift(string Function, DateTimeOffset At);

    /// <summary>Try a shift (SCR-SETUP-025, SCR-SETUP-026, SCR-SETUP-036).</summary>
    public sealed partial class TryShiftStepViewModel(SetupFlowViewModel flow) : ZwiftStepViewModel(flow)
    {
        private SentShift? _lastSent;

        /// <summary>Says which button to press, from the current mapping.</summary>
        public string Instruction
        {
            get
            {
                var mappings = Flow.Controllers.GetCurrentMappings();
                ControllerInput[] inputs = ButtonsCatalog.Inputs.Select(i => i.Input)
                    .Where(i => mappings.TryGetValue(i, out ZwiftFunction f) && f == ZwiftFunction.ShiftUp)
                    .ToArray();
                if (inputs.Length == 0)
                {
                    return Localizer.Get("SetupTryBodyUnmapped");
                }

                // The right bumper is where a shift up usually is, so it is named when it is one of several.
                ControllerInput named = inputs.Contains(ControllerInput.RightBumper) ? ControllerInput.RightBumper : inputs[0];
                return Localizer.Format("SetupTryBody", SetupFlowViewModel.Chip(named));
            }
        }

        /// <summary>The short label of the last shift button pressed, or empty.</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasPress), nameof(HasNoPress))]
        private string _pressedChip = string.Empty;

        /// <summary>What the last shift button does, for example "Shift up".</summary>
        [ObservableProperty]
        private string _pressedFunction = string.Empty;

        public bool HasPress => PressedChip.Length > 0;

        public bool HasNoPress => !HasPress;

        public override void OnPress(IController controller, ControllerInput input)
        {
            // Only the selected controller's presses go to Zwift.
            if (!ReferenceEquals(controller, Flow.Controllers.SelectedController)
                || !Flow.Controllers.GetCurrentMappings().TryGetValue(input, out ZwiftFunction function)
                || function is not (ZwiftFunction.ShiftUp or ZwiftFunction.ShiftDown))
            {
                return;
            }

            PressedFunction = Localizer.Get(ButtonsCatalog.Function(function).TitleKey);
            PressedChip = SetupFlowViewModel.Chip(input);
            if (IsZwiftConnected)
            {
                _lastSent = new SentShift(PressedFunction, Flow.Time.GetUtcNow());
            }
        }

        [RelayCommand]
        private void Yes() => Flow.Finish();

        [RelayCommand]
        private void NotYet() => Flow.GoTo(new ChecksStepViewModel(Flow, _lastSent));

        [RelayCommand]
        private void Skip() => Flow.Finish();

        public override void Returned()
        {
            PressedChip = PressedFunction = string.Empty;
            _lastSent = null;
        }
    }

    /// <summary>Why the shift did not work (SCR-SETUP-027 to SCR-SETUP-029).</summary>
    public sealed partial class ChecksStepViewModel : SetupStepViewModel
    {
        private readonly SetupFlowViewModel _flow;
        private readonly SentShift? _sent;

        public ChecksStepViewModel(SetupFlowViewModel flow, SentShift? sent)
        {
            ArgumentNullException.ThrowIfNull(flow);
            _flow = flow;
            _sent = sent;
            _summary = Describe();
        }

        public override int StepNumber => 2;

        /// <summary>What the app knows, such as "Shift up sent to Zwift, 2 seconds ago" (SCR-SETUP-028).</summary>
        [ObservableProperty]
        private string _summary;

        public IReadOnlyList<string> Checks { get; } =
        [
            "1. " + Localizer.Get("SetupCheckPedaling"),
            "2. " + Localizer.Get("SetupCheckControls"),
            "3. " + Localizer.Get("SetupCheckPowerSource"),
            "4. " + Localizer.Get("SetupCheckShifting"),
        ];

        public override void Tick() => Summary = Describe();

        [RelayCommand]
        private void TryAgain() => _flow.Back();

        [RelayCommand]
        private void Skip() => _flow.Finish();

        private string Describe() => _sent is null
            ? Localizer.Get("SetupChecksNothing")
            : Localizer.Format("SetupChecksSent", _sent.Function, Ago(_flow.Time.GetUtcNow() - _sent.At));

        private static string Ago(TimeSpan elapsed)
        {
            int seconds = (int)elapsed.TotalSeconds;
            return seconds switch
            {
                < 1 => Localizer.Get("SetupAgoNow"),
                1 => Localizer.Get("SetupAgoSecond"),
                < 60 => Localizer.Format("SetupAgoSeconds", seconds),
                < 120 => Localizer.Get("SetupAgoMinute"),
                _ => Localizer.Format("SetupAgoMinutes", seconds / 60),
            };
        }
    }
}
