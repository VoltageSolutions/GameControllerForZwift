using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.UI.WPF.Localization;
using System.ComponentModel;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>Windows network permission: says why before Windows asks (SCR-SETUP-014 to SCR-SETUP-016).</summary>
    public sealed partial class NetworkStepViewModel(SetupFlowViewModel flow) : SetupStepViewModel
    {
        public override int StepNumber => 2;

        /// <summary>Starts the network side, so the Windows firewall prompt follows this screen (SCR-SETUP-038).</summary>
        [RelayCommand]
        private void Continue()
        {
            flow.Network.Start();
            flow.GoTo(new PairZwiftStepViewModel(flow));
        }
    }

    /// <summary>A screen that shows whether Zwift is connected, live.</summary>
    public abstract class ZwiftStepViewModel : SetupStepViewModel
    {
        protected ZwiftStepViewModel(SetupFlowViewModel flow)
        {
            ArgumentNullException.ThrowIfNull(flow);
            Flow = flow;
            Flow.Zwift.PropertyChanged += OnZwiftChanged;
        }

        protected SetupFlowViewModel Flow { get; }

        public override int StepNumber => 2;

        public bool IsZwiftConnected => Flow.Zwift.IsConnected;

        /// <summary>"Waiting for Zwift..." or "Zwift is connected" (SCR-SETUP-018). It never names a step (SCR-SETUP-020).</summary>
        public string ZwiftStatusText => Localizer.Get(IsZwiftConnected ? "SetupZwiftConnected" : "SetupZwiftWaiting");

        private void OnZwiftChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ZwiftStatus.IsConnected))
            {
                OnPropertyChanged(nameof(IsZwiftConnected));
                OnPropertyChanged(nameof(ZwiftStatusText));
            }
        }

        protected override void Release()
        {
            Flow.Zwift.PropertyChanged -= OnZwiftChanged;
            base.Release();
        }
    }

    /// <summary>Pair with Zwift (SCR-SETUP-017 to SCR-SETUP-024, SCR-SETUP-034, SCR-SETUP-035).</summary>
    public sealed partial class PairZwiftStepViewModel(SetupFlowViewModel flow) : ZwiftStepViewModel(flow)
    {
        /// <summary>The three steps, in order. They are instructions only (SCR-SETUP-019).</summary>
        public IReadOnlyList<string> Steps { get; } =
        [
            Localizer.Get("ZwiftStepPowerSource"),
            Localizer.Get("ZwiftStepControls"),
            Localizer.Get("ZwiftStepTrainer"),
        ];

        /// <summary>Available with or without Zwift, so no one gets stuck (SCR-SETUP-034).</summary>
        [RelayCommand]
        private void Continue() => Flow.GoTo(new TryShiftStepViewModel(Flow));

        [RelayCommand]
        private void Help() => Flow.GoTo(new HelpStepViewModel(Flow.CreateHelp()));
    }

    /// <summary>The Help screen inside first run.</summary>
    public sealed class HelpStepViewModel(HelpViewModel help) : SetupStepViewModel
    {
        public HelpViewModel Help { get; } = help;

        public override int StepNumber => 2;
    }
}
