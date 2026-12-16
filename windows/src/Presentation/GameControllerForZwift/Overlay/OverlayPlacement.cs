using GameControllerForZwift.Core.Configurations;
using System.Windows;

namespace GameControllerForZwift.UI.WPF.Overlay
{
    /// <summary>Where the mini overlay opens, and keeping it on a visible screen (SCR-OVL-013, SCR-OVL-014).</summary>
    public static class OverlayPlacement
    {
        /// <summary>
        /// Returns the saved position when the overlay is fully on a screen with it, and otherwise the nearest position
        /// that is. Without a saved position it returns the top right of the work area, <paramref name="margin"/> from
        /// each edge.
        /// </summary>
        /// <param name="saved">The position the person left the overlay at, or null.</param>
        /// <param name="size">The size of the overlay.</param>
        /// <param name="screens">The visible screens, in device-independent pixels.</param>
        /// <param name="workArea">The work area of the main screen.</param>
        /// <param name="margin">The distance from the screen edge of the default position.</param>
        public static OverlayPosition Resolve(OverlayPosition? saved, Size size, IReadOnlyList<Rect> screens, Rect workArea, double margin)
        {
            ArgumentNullException.ThrowIfNull(screens);
            if (saved is null)
            {
                return new OverlayPosition(workArea.Right - size.Width - margin, workArea.Top + margin);
            }

            return KeepOnScreen(saved, size, screens);
        }

        /// <summary>Moves the overlay to the nearest position where it is fully on one of the screens (SCR-OVL-014).</summary>
        public static OverlayPosition KeepOnScreen(OverlayPosition position, Size size, IReadOnlyList<Rect> screens)
        {
            ArgumentNullException.ThrowIfNull(position);
            ArgumentNullException.ThrowIfNull(screens);
            if (screens.Count == 0)
            {
                return position;
            }

            var window = new Rect(position.Left, position.Top, size.Width, size.Height);
            Rect mostlyUnder = screens.MaxBy(s => Overlap(s, window));
            Rect screen = Overlap(mostlyUnder, window) > 0 ? mostlyUnder : screens.MinBy(s => Distance(s, window));

            double left = Math.Clamp(position.Left, screen.Left, Math.Max(screen.Left, screen.Right - size.Width));
            double top = Math.Clamp(position.Top, screen.Top, Math.Max(screen.Top, screen.Bottom - size.Height));
            return new OverlayPosition(left, top);
        }

        private static double Overlap(Rect screen, Rect window)
        {
            Rect common = Rect.Intersect(screen, window);
            return common.IsEmpty ? 0 : common.Width * common.Height;
        }

        private static double Distance(Rect screen, Rect window)
        {
            Vector between = new Point(screen.Left + (screen.Width / 2), screen.Top + (screen.Height / 2))
                - new Point(window.Left + (window.Width / 2), window.Top + (window.Height / 2));
            return between.LengthSquared;
        }
    }
}
