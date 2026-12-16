using GameControllerForZwift.Core.Configurations;
using GameControllerForZwift.UI.WPF.Overlay;
using System.Windows;

namespace GameControllerForZwift.UnitTests
{
    /// <summary>Where the mini overlay opens (docs/spec/screens/overlay.md).</summary>
    public class OverlayPlacementTests
    {
        private static readonly Size OverlaySize = new(320, 120);
        private static readonly Rect Primary = new(0, 0, 1920, 1080);
        private static readonly Rect Second = new(1920, 0, 1280, 1024);

        [Fact]
        public void SCROVL013_WithoutASavedPositionItOpensAtTheTopRightOfTheWorkArea()
        {
            OverlayPosition place = OverlayPlacement.Resolve(null, OverlaySize, [Primary], new Rect(0, 0, 1920, 1040), 24);

            Assert.Equal(new OverlayPosition(1920 - 320 - 24, 24), place);
        }

        [Fact]
        public void SCROVL014_APositionFullyOnAScreenIsKept()
        {
            OverlayPosition place = OverlayPlacement.Resolve(new OverlayPosition(300, 200), OverlaySize, [Primary, Second], Primary, 24);

            Assert.Equal(new OverlayPosition(300, 200), place);
        }

        [Fact]
        public void SCROVL014_APositionOnASecondScreenIsKept()
        {
            OverlayPosition place = OverlayPlacement.KeepOnScreen(new OverlayPosition(2500, 100), OverlaySize, [Primary, Second]);

            Assert.Equal(new OverlayPosition(2500, 100), place);
        }

        [Fact]
        public void SCROVL014_APositionThatHangsOverTheEdgeMovesInside()
        {
            OverlayPosition place = OverlayPlacement.KeepOnScreen(new OverlayPosition(1800, 1050), OverlaySize, [Primary]);

            Assert.Equal(new OverlayPosition(1920 - 320, 1080 - 120), place);
        }

        [Fact]
        public void SCROVL014_APositionOnAScreenThatIsGoneMovesToTheNearestScreen()
        {
            // The second screen was unplugged, so only the main screen remains.
            OverlayPosition place = OverlayPlacement.KeepOnScreen(new OverlayPosition(2500, 100), OverlaySize, [Primary]);

            Assert.Equal(new OverlayPosition(1920 - 320, 100), place);
        }

        [Fact]
        public void SCROVL014_APositionAboveAndLeftOfEveryScreenMovesToItsCorner()
        {
            OverlayPosition place = OverlayPlacement.KeepOnScreen(new OverlayPosition(-5000, -5000), OverlaySize, [Primary]);

            Assert.Equal(new OverlayPosition(0, 0), place);
        }

        [Fact]
        public void SCROVL014_AnOverlayBetweenTwoScreensMovesOntoTheOneItCoversMost()
        {
            OverlayPosition place = OverlayPlacement.KeepOnScreen(new OverlayPosition(1900, 100), OverlaySize, [Primary, Second]);

            Assert.Equal(new OverlayPosition(1920, 100), place);
        }

        [Fact]
        public void SCROVL014_WithNoScreensTheSavedPositionIsKept()
        {
            Assert.Equal(new OverlayPosition(10, 20), OverlayPlacement.KeepOnScreen(new OverlayPosition(10, 20), OverlaySize, []));
        }

        [Fact]
        public void TheMethodsRefuseNulls()
        {
            Assert.Throws<ArgumentNullException>(() => OverlayPlacement.Resolve(null, OverlaySize, null!, Primary, 24));
            Assert.Throws<ArgumentNullException>(() => OverlayPlacement.KeepOnScreen(null!, OverlaySize, [Primary]));
            Assert.Throws<ArgumentNullException>(() => OverlayPlacement.KeepOnScreen(new OverlayPosition(0, 0), OverlaySize, null!));
        }
    }
}
