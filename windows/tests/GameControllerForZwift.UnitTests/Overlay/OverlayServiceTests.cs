using GameControllerForZwift.UI.WPF.Overlay;

namespace GameControllerForZwift.UnitTests
{
    /// <summary>Opening and closing the mini overlay, and where the main window goes meanwhile (docs/spec/screens/overlay.md).</summary>
    public class OverlayServiceTests
    {
        private sealed class FakeOverlayWindow : IOverlayWindow
        {
            public event EventHandler? WindowClosed;

            public int Opened { get; private set; }

            public void Open() => Opened++;

            public void Dismiss() => WindowClosed?.Invoke(this, EventArgs.Empty);
        }

        private sealed class FakeShell : IShellWindow
        {
            public List<string> Calls { get; } = [];

            public void Minimize() => Calls.Add("minimize");

            public void BringBack() => Calls.Add("bring back");
        }

        private readonly List<FakeOverlayWindow> _created = [];
        private readonly FakeShell _shell = new();
        private readonly OverlayService _service;

        public OverlayServiceTests()
        {
            _service = new OverlayService(() =>
            {
                var window = new FakeOverlayWindow();
                _created.Add(window);
                return window;
            })
            {
                Shell = _shell,
            };
        }

        [Fact]
        public void SCROVL010_ShowingTheOverlayOpensItAndMinimizesTheMainWindow()
        {
            _service.Show();

            Assert.True(_service.IsShowing);
            Assert.Equal(1, Assert.Single(_created).Opened);
            Assert.Equal(["minimize"], _shell.Calls);
        }

        [Fact]
        public void SCROVL010_ShowingItAgainWhileItShowsDoesNothing()
        {
            _service.Show();
            _service.Show();

            Assert.Single(_created);
            Assert.Equal(["minimize"], _shell.Calls);
        }

        [Fact]
        public void SCROVL011_ClosingTheOverlayBringsTheMainWindowBack()
        {
            _service.Show();

            _service.Close();

            Assert.False(_service.IsShowing);
            Assert.Equal(["minimize", "bring back"], _shell.Calls);
        }

        [Fact]
        public void SCROVL011_TheOverlayCanOpenAgainAfterItClosed()
        {
            _service.Show();
            _service.Close();

            _service.Show();

            Assert.Equal(2, _created.Count);
            Assert.True(_service.IsShowing);
        }

        [Fact]
        public void SCROVL011_ClosingWhileNothingShowsDoesNothing()
        {
            _service.Close();

            Assert.Empty(_shell.Calls);
        }

        [Fact]
        public void WithoutAMainWindowTheOverlayStillOpensAndCloses()
        {
            var alone = new OverlayService(() => new FakeOverlayWindow());

            alone.Show();
            Assert.True(alone.IsShowing);
            alone.Close();

            Assert.False(alone.IsShowing);
        }

        [Fact]
        public void TheConstructorRefusesANullFactory()
        {
            Assert.Throws<ArgumentNullException>(() => new OverlayService(null!));
        }
    }
}
