using CommunityToolkit.Mvvm.Input;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>
    /// Welcome: the first screen of first run. It sits outside the two numbered steps, so it has no step indicator and no
    /// Back (SCR-SETUP-046).
    /// </summary>
    public sealed partial class WelcomeStepViewModel : SetupStepViewModel
    {
        private readonly SetupFlowViewModel _flow;

        public WelcomeStepViewModel(SetupFlowViewModel flow)
        {
            ArgumentNullException.ThrowIfNull(flow);
            _flow = flow;
        }

        /// <summary>Zero: Welcome is not one of the two steps (SCR-SETUP-046).</summary>
        public override int StepNumber => 0;

        /// <summary>Opens Connect controller (SCR-SETUP-047).</summary>
        [RelayCommand]
        private void GetStarted() => _flow.GoTo(new ConnectStepViewModel(_flow));
    }
}
