using GameControllerForZwift.Core;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.UI.WPF.ViewModels;
using NSubstitute;
using static GameControllerForZwift.UI.WPF.Tests.ViewModels.ConfigurationTestContext;

namespace GameControllerForZwift.UI.WPF.Tests.ViewModels
{
    /// <summary>The mini overlay's view model (docs/spec/screens/overlay.md).</summary>
    public sealed class OverlayViewModelTests : IDisposable
    {
        private sealed class ManualTime : TimeProvider
        {
            private DateTimeOffset _now = new(2026, 9, 3, 7, 0, 0, TimeSpan.Zero);

            public override DateTimeOffset GetUtcNow() => _now;

            public void Advance(TimeSpan by) => _now += by;
        }

        private readonly ConfigurationTestContext _context = new();
        private readonly IZwiftConnection _connection = Substitute.For<IZwiftConnection>();
        private readonly INavigationService _navigation = Substitute.For<INavigationService>();
        private readonly ManualTime _time = new();
        private ZwiftStatus? _status;
        private ControllerSetupViewModel? _setup;
        private RideViewModel? _ride;
        private OverlayViewModel? _overlay;

        public void Dispose()
        {
            _overlay?.Dispose();
            _ride?.Dispose();
            _status?.Dispose();
            _context.Dispose();
        }

        private OverlayViewModel Create(bool zwiftConnected = true, bool controller = true)
        {
            _connection.IsZwiftConnected.Returns(zwiftConnected);
            _status = new ZwiftStatus(_connection);
            _setup = controller ? _context.CreateViewModel(Controller(Xbox)) : _context.CreateViewModel();
            var connections = new ConnectionsViewModel(_status, _setup, _ => { });
            _ride = new RideViewModel(_status, _setup, _context.Settings, _context.Dialogs, _navigation, connections, _time);
            if (controller)
            {
                _setup.ButtonFunctionMappings.First(m => m.SelectedInput == ControllerInput.X).SelectedZwiftFunction = ZwiftFunction.ShiftUp;
            }

            _overlay = new OverlayViewModel(_ride, _time);
            return _overlay;
        }

        private void RaiseZwift(bool connected) =>
            _connection.ConnectionChanged += Raise.Event<EventHandler<bool>>(_connection, connected);

        private void PressX()
        {
            _setup!.CurrentControllerValues = new ControllerData { X = true };
            _setup.CurrentControllerValues = new ControllerData();
        }

        [Fact]
        public void SCROVL002_BeforeAPressItSaysNothingYetAndShowsNoChip()
        {
            OverlayViewModel overlay = Create();

            Assert.False(overlay.HasLastPress);
            Assert.Equal(string.Empty, overlay.LastPressKey);
            Assert.Equal("Nothing yet", overlay.LastPressAction);
            Assert.Equal("Nothing yet", overlay.LastPressName);
        }

        [Fact]
        public void SCROVL002_SCROVL003_AfterAPressItShowsTheControllersInputNameAndTheFunction()
        {
            OverlayViewModel overlay = Create();
            var changed = new List<string?>();
            overlay.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            PressX();

            Assert.True(overlay.HasLastPress);
            Assert.Equal("X", overlay.LastPressKey);
            Assert.Equal("Shift up", overlay.LastPressAction);
            Assert.StartsWith("Shift up, ", overlay.LastPressName, StringComparison.Ordinal);
            Assert.Contains(nameof(OverlayViewModel.LastPressKey), changed);
            Assert.Contains(nameof(OverlayViewModel.LastPressAction), changed);
            Assert.Contains(nameof(OverlayViewModel.LastPressName), changed);
        }

        [Fact]
        public void SCROVL002_APressOfAnInputWithNoFunctionLeavesTheReadoutAlone()
        {
            OverlayViewModel overlay = Create();
            _setup!.ButtonFunctionMappings.First(m => m.SelectedInput == ControllerInput.A).SelectedZwiftFunction = ZwiftFunction.None;
            PressX();

            _setup.CurrentControllerValues = new ControllerData { A = true };
            _setup.CurrentControllerValues = new ControllerData();

            Assert.Equal("Shift up", overlay.LastPressAction);
        }

        [Fact]
        public void SCROVL004_WithBothConnectedThereIsNoStatusLine()
        {
            OverlayViewModel overlay = Create();

            Assert.False(overlay.HasStatus);
            Assert.Equal(string.Empty, overlay.StatusText);
        }

        [Fact]
        public void SCROVL004_WhenZwiftCannotSeeTheControllerTheStatusSaysSo()
        {
            OverlayViewModel overlay = Create();
            var changed = new List<string?>();
            overlay.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            RaiseZwift(false);

            Assert.True(overlay.HasStatus);
            Assert.Equal("Zwift can't see your controller", overlay.StatusText);
            Assert.Contains(nameof(OverlayViewModel.StatusText), changed);

            RaiseZwift(true);

            Assert.False(overlay.HasStatus);
            Assert.Equal(string.Empty, overlay.StatusText);
        }

        [Fact]
        public void SCROVL004_WhenTheControllerDisconnectsTheStatusSaysSoEvenIfZwiftIsAlsoGone()
        {
            OverlayViewModel overlay = Create();
            RaiseZwift(false);

            _setup!.SelectedController = null;

            Assert.True(overlay.HasStatus);
            Assert.Equal("Controller disconnected", overlay.StatusText);
        }

        [Fact]
        public void SCROVL004_WithoutAControllerFromTheStartTheStatusSaysItIsDisconnected()
        {
            OverlayViewModel overlay = Create(zwiftConnected: true, controller: false);

            Assert.True(overlay.HasStatus);
            Assert.Equal("Controller disconnected", overlay.StatusText);
        }

        [Fact]
        public void SCROVL015_ItFadesAfterFiveSecondsWithNoPressAndNoProblem()
        {
            OverlayViewModel overlay = Create();

            _time.Advance(OverlayViewModel.FadeDelay - TimeSpan.FromMilliseconds(1));
            overlay.CheckFade();
            Assert.False(overlay.IsFaded);

            _time.Advance(TimeSpan.FromMilliseconds(1));
            overlay.CheckFade();
            Assert.True(overlay.IsFaded);
            Assert.Equal(TimeSpan.FromSeconds(5), OverlayViewModel.FadeDelay);
        }

        [Fact]
        public void SCROVL016_APressBringsItBackAndStartsTheWaitAgain()
        {
            OverlayViewModel overlay = Create();
            _time.Advance(TimeSpan.FromSeconds(6));
            overlay.CheckFade();
            Assert.True(overlay.IsFaded);

            PressX();
            Assert.False(overlay.IsFaded);

            _time.Advance(TimeSpan.FromSeconds(4));
            overlay.CheckFade();
            Assert.False(overlay.IsFaded);

            _time.Advance(TimeSpan.FromSeconds(1));
            overlay.CheckFade();
            Assert.True(overlay.IsFaded);
        }

        [Fact]
        public void SCROVL016_ThePressOfTheSameInputAgainStillBringsItBack()
        {
            OverlayViewModel overlay = Create();
            PressX();
            _time.Advance(TimeSpan.FromSeconds(6));
            overlay.CheckFade();
            Assert.True(overlay.IsFaded);

            PressX();

            Assert.False(overlay.IsFaded);
        }

        [Fact]
        public void SCROVL016_AProblemBringsItBackAndKeepsItFromFading()
        {
            OverlayViewModel overlay = Create();
            _time.Advance(TimeSpan.FromSeconds(6));
            overlay.CheckFade();
            Assert.True(overlay.IsFaded);

            RaiseZwift(false);
            Assert.False(overlay.IsFaded);

            _time.Advance(TimeSpan.FromMinutes(5));
            overlay.CheckFade();
            Assert.False(overlay.IsFaded);

            RaiseZwift(true);
            _time.Advance(TimeSpan.FromSeconds(5));
            overlay.CheckFade();
            Assert.True(overlay.IsFaded);
        }

        [Fact]
        public void SCROVL005_TheOverlayDoesNotChangeTheRide()
        {
            OverlayViewModel overlay = Create();
            Assert.True(_ride!.IsRiding);

            overlay.Wake();
            overlay.CheckFade();

            Assert.True(_ride.IsRiding);
        }

        [Fact]
        public void DisposeStopsFollowingTheRide()
        {
            OverlayViewModel overlay = Create();
            overlay.Dispose();
            var changed = new List<string?>();
            overlay.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            PressX();

            Assert.Empty(changed);
        }

        [Fact]
        public void TheConstructorRefusesANullRide()
        {
            Assert.Throws<ArgumentNullException>(() => new OverlayViewModel(null!));
        }
    }
}
