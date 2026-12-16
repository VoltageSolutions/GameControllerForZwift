using CommunityToolkit.Mvvm.ComponentModel;
using GameControllerForZwift.UI.WPF.Localization;
using System.ComponentModel;

namespace GameControllerForZwift.UI.WPF.ViewModels
{
    /// <summary>
    /// View model of the mini overlay (docs/spec/screens/overlay.md). It shows the riding view's last press and its
    /// connection problems, and it fades when nothing has happened for a while.
    /// </summary>
    public sealed partial class OverlayViewModel : ObservableObject, IDisposable
    {
        private readonly RideViewModel _ride;
        private readonly TimeProvider _time;
        private DateTimeOffset _lastActivity;

        public OverlayViewModel(RideViewModel ride, TimeProvider? timeProvider = null)
        {
            ArgumentNullException.ThrowIfNull(ride);
            _ride = ride;
            _time = timeProvider ?? TimeProvider.System;
            _lastActivity = _time.GetUtcNow();
            _ride.PropertyChanged += OnRideChanged;
            _ride.PressShown += OnPressShown;
        }

        /// <summary>How long without a press or a problem before the overlay fades (SCR-OVL-015).</summary>
        public static TimeSpan FadeDelay { get; } = TimeSpan.FromSeconds(5);

        /// <summary>True once a press shows (SCR-OVL-002).</summary>
        public bool HasLastPress => _ride.HasLastPress;

        /// <summary>The short name of the last input pressed, for example "RB" (SCR-OVL-002, SCR-OVL-003).</summary>
        public string LastPressKey => _ride.LastPressKey;

        /// <summary>The function of the last press, for example "Shift up", or "Nothing yet" before a press (SCR-OVL-002).</summary>
        public string LastPressAction => _ride.LastPressAction;

        /// <summary>The last press in words for screen readers, for example "Shift up, Right bumper" (SCR-OVL-020).</summary>
        public string LastPressName => _ride.LastPressText;

        /// <summary>True while the controller is disconnected or Zwift cannot see it (SCR-OVL-004).</summary>
        public bool HasStatus => !_ride.HasController || !_ride.IsZwiftConnected;

        /// <summary>The problem in words, or empty when there is none (SCR-OVL-004).</summary>
        public string StatusText => !_ride.HasController
            ? Localizer.Get("RideChipControllerGone")
            : !_ride.IsZwiftConnected ? Localizer.Get("RideChipZwiftLost") : string.Empty;

        /// <summary>True while the overlay shows at its faded opacity (SCR-OVL-015).</summary>
        [ObservableProperty]
        private bool _isFaded;

        /// <summary>Brings the overlay back to full opacity and starts the wait again (SCR-OVL-016).</summary>
        public void Wake()
        {
            _lastActivity = _time.GetUtcNow();
            IsFaded = false;
        }

        /// <summary>Fades the overlay when it has been quiet for <see cref="FadeDelay"/> and shows no problem (SCR-OVL-015).</summary>
        public void CheckFade()
        {
            if (!IsFaded && !HasStatus && _time.GetUtcNow() - _lastActivity >= FadeDelay)
            {
                IsFaded = true;
            }
        }

        private void OnPressShown(object? sender, EventArgs e) => Wake();

        private void OnRideChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(RideViewModel.LastPressKey):
                    OnPropertyChanged(nameof(LastPressKey));
                    OnPropertyChanged(nameof(HasLastPress));
                    break;
                case nameof(RideViewModel.LastPressAction):
                    OnPropertyChanged(nameof(LastPressAction));
                    break;
                case nameof(RideViewModel.LastPressText):
                    OnPropertyChanged(nameof(LastPressName));
                    break;
                case nameof(RideViewModel.HasController):
                case nameof(RideViewModel.IsZwiftConnected):
                    OnPropertyChanged(nameof(HasStatus));
                    OnPropertyChanged(nameof(StatusText));
                    Wake();
                    break;
            }
        }

        public void Dispose()
        {
            _ride.PropertyChanged -= OnRideChanged;
            _ride.PressShown -= OnPressShown;
        }
    }
}
