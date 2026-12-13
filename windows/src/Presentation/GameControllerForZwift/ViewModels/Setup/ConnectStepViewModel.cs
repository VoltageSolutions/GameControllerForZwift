using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Localization;
using System.Collections.Specialized;
using System.ComponentModel;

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
            _flow.Controllers.PropertyChanged += OnControllersPropertyChanged;
        }

        public override int StepNumber => 1;

        /// <summary>The button that lights on the illustration, or null before the first press.</summary>
        [ObservableProperty]
        private ControllerInput? _pressedInput;

        /// <summary>"Got it. That's the Left bumper." for the latest press (SCR-SETUP-003).</summary>
        [ObservableProperty]
        private string _pressedStatus = string.Empty;

        public bool HasController => _flow.Controllers.Controllers.Count > 0;

        public bool IsLooking => !HasController;

        /// <summary>The live stick and trigger values the illustration draws, as on the Buttons screen (SCR-SETUP-049).</summary>
        public ControllerData? ControllerValues => _flow.Controllers.CurrentControllerValues;

        /// <summary>The title: "Let's check your controller" with a controller, "Connect your controller" without (SCR-SETUP-043).</summary>
        public string Title => Localizer.Get(HasController ? "SetupConnectedTitle" : "SetupConnectTitle");

        /// <summary>
        /// With a controller, "Your {name} is connected. Press any button so we know the app can see it.", with the
        /// name the Buttons screen shows. Without one, "Looking for your controller..." (SCR-SETUP-043).
        /// </summary>
        public string Body => HasController
            ? Localizer.Format("SetupConnectedBody", (_pressedController ?? _flow.Controllers.SelectedController ?? _flow.Controllers.Controllers[0]).Name)
            : Localizer.Get("SetupLooking");

        /// <summary>The hint beside Continue while it is disabled, empty once it is enabled (SCR-SETUP-045).</summary>
        public string ContinueHint => CanContinue() ? string.Empty : Localizer.Get("SetupContinueHint");

        public bool ShowContinueHint => !CanContinue();

        /// <summary>The kind of controller drawn: the one pressed, or else the selected one.</summary>
        public ControllerKind Kind => _pressedController?.Kind ?? _flow.Controllers.ControllerKind;

        public override void OnPress(IController controller, ControllerInput input)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _pressedController = controller;
            OnPropertyChanged(nameof(Kind));
            PressedInput = input;
            PressedStatus = Localizer.Format("SetupPressedStatus", ControllerButtonNames.FullName(controller.Kind, input));
            OnPropertyChanged(nameof(Body));
            NotifyContinue();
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
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Body));
            NotifyContinue();
        }

        private void OnControllersPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ControllerSetupViewModel.CurrentControllerValues))
            {
                OnPropertyChanged(nameof(ControllerValues));
            }
        }

        private void NotifyContinue()
        {
            ContinueCommand.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(ContinueHint));
            OnPropertyChanged(nameof(ShowContinueHint));
        }

        protected override void Release()
        {
            _flow.Controllers.Controllers.CollectionChanged -= OnControllersChanged;
            _flow.Controllers.PropertyChanged -= OnControllersPropertyChanged;
            base.Release();
        }
    }
}
