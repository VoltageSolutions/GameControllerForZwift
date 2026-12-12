using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Localization;
using System.Collections.Specialized;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>A kind of controller to pair, with its drawing and pairing-mode steps.</summary>
    public sealed record PairingKind(string Name, ControllerKind Kind, IReadOnlyList<string> Steps);

    /// <summary>Pair a new Bluetooth controller (SCR-SETUP-010 and SCR-SETUP-011).</summary>
    public sealed partial class PairBluetoothStepViewModel : SetupStepViewModel
    {
        private readonly SetupFlowViewModel _flow;

        public PairBluetoothStepViewModel(SetupFlowViewModel flow)
        {
            ArgumentNullException.ThrowIfNull(flow);
            _flow = flow;
            Kinds =
            [
                Create("SetupKindXbox", ControllerKind.Xbox,
                    "SetupPairXbox1", "SetupPairXbox2", "SetupPairXbox3"),
                Create("SetupKindPlayStation", ControllerKind.PlayStationDualSense,
                    "SetupPairPlayStation1", "SetupPairPlayStation2", "SetupPairPlayStation3"),
                Create("SetupKindSwitch", ControllerKind.SwitchPro,
                    "SetupPairSwitch1", "SetupPairSwitch2", "SetupPairSwitch3"),
                Create("SetupKindOther", ControllerKind.Generic,
                    "SetupPairOther1", "SetupPairOther2", "SetupPairOther3"),
            ];
            _selectedKind = Kinds[0];
            _flow.Controllers.Controllers.CollectionChanged += OnControllersChanged;
        }

        public override int StepNumber => 1;

        public IReadOnlyList<PairingKind> Kinds { get; }

        [ObservableProperty]
        private PairingKind _selectedKind;

        /// <summary>Hands off to Windows to finish pairing (SCR-SETUP-011).</summary>
        [RelayCommand]
        private void OpenBluetooth() => _flow.OpenUri(ConnectionsViewModel.BluetoothSettingsUri);

        // The new controller sends you back to Connect to press a button on it.
        private void OnControllersChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add && ReferenceEquals(_flow.Current, this))
            {
                _flow.Back();
            }
        }

        private static PairingKind Create(string nameKey, ControllerKind kind, params string[] stepKeys) =>
            new(Localizer.Get(nameKey), kind, [.. stepKeys.Select((key, i) => $"{i + 1}. {Localizer.Get(key)}")]);

        protected override void Release()
        {
            _flow.Controllers.Controllers.CollectionChanged -= OnControllersChanged;
            base.Release();
        }
    }
}
