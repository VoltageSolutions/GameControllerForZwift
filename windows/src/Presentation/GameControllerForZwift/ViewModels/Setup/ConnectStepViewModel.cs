using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Localization;
using System.Collections.Specialized;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>Connect controller: shows that the app can see the controller (SCR-SETUP-001 to SCR-SETUP-006).</summary>
    public sealed partial class ConnectStepViewModel : SetupStepViewModel
    {
        private readonly SetupFlowViewModel _flow;
        private IController? _pressedController;

        public ConnectStepViewModel(SetupFlowViewModel flow)
        {
            ArgumentNullException.ThrowIfNull(flow);
            _flow = flow;
            _flow.Controllers.Controllers.CollectionChanged += OnControllersChanged;
        }

        public override int StepNumber => 1;

        /// <summary>The button that lights on the illustration, or null before the first press.</summary>
        [ObservableProperty]
        private ControllerInput? _pressedInput;

        /// <summary>"Got it. That's your left bumper." after the first press, and it stays (SCR-SETUP-003).</summary>
        [ObservableProperty]
        private string _pressedStatus = string.Empty;

        public bool HasController => _flow.Controllers.Controllers.Count > 0;

        public bool IsLooking => !HasController;

        /// <summary>The kind of controller drawn: the one pressed, or else the selected one.</summary>
        public ControllerKind Kind => _pressedController?.Kind ?? _flow.Controllers.ControllerKind;

        public override void OnPress(IController controller, ControllerInput input)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _pressedController = controller;
            OnPropertyChanged(nameof(Kind));
            PressedInput = input;
            if (PressedStatus.Length == 0)
            {
                PressedStatus = Localizer.Format("SetupPressedStatus",
                    Localizer.Get(ButtonsCatalog.Input(input).NameKey).ToLower(Localizer.Instance.Culture));
                ContinueCommand.NotifyCanExecuteChanged();
            }
        }

        private bool CanContinue() => PressedStatus.Length > 0 && HasController;

        [RelayCommand(CanExecute = nameof(CanContinue))]
        private void Continue()
        {
            if (_flow.Controllers.Controllers.Count > 1)
            {
                _flow.GoTo(new ChooseStepViewModel(_flow));
                return;
            }

            _flow.Controllers.SelectedController = _flow.Controllers.Controllers[0];
            _flow.GoTo(new NetworkStepViewModel(_flow));
        }

        [RelayCommand]
        private void PairBluetooth() => _flow.GoTo(new PairBluetoothStepViewModel(_flow));

        private void OnControllersChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_pressedController is not null && !ControllerListChange.Contains(_flow.Controllers.Controllers, _pressedController))
            {
                _pressedController = null;
                PressedInput = null;
                PressedStatus = string.Empty;
            }

            OnPropertyChanged(nameof(HasController));
            OnPropertyChanged(nameof(IsLooking));
            OnPropertyChanged(nameof(Kind));
            ContinueCommand.NotifyCanExecuteChanged();
        }

        protected override void Release()
        {
            _flow.Controllers.Controllers.CollectionChanged -= OnControllersChanged;
            base.Release();
        }
    }
}
