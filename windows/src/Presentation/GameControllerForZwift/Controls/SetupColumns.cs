using System.Windows;
using System.Windows.Controls;

namespace GameControllerForZwift.UI.WPF.Controls
{
    /// <summary>
    /// The layout of a first-run screen, for three children: the header, the card, and the actions. On a wide window the
    /// header and the actions form the left column and the card sits beside them. On a narrow one they stack in order, so
    /// the card sits above the actions.
    /// </summary>
    public class SetupColumns : Panel
    {
        /// <summary>Identifies <see cref="SideWidth"/>.</summary>
        public static readonly DependencyProperty SideWidthProperty = DependencyProperty.Register(
            nameof(SideWidth), typeof(double), typeof(SetupColumns),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Identifies <see cref="Gap"/>.</summary>
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            nameof(Gap), typeof(double), typeof(SetupColumns),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Identifies <see cref="StackBelow"/>.</summary>
        public static readonly DependencyProperty StackBelowProperty = DependencyProperty.Register(
            nameof(StackBelow), typeof(double), typeof(SetupColumns),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Creates the panel with its column width, gap, and breakpoint from the tokens.</summary>
        public SetupColumns()
        {
            SetResourceReference(SideWidthProperty, "Size.SideColumn");
            SetResourceReference(GapProperty, "Space.32");
            SetResourceReference(StackBelowProperty, "Size.Breakpoint.TwoColumn");
        }

        /// <summary>Gets or sets the width of the card's column.</summary>
        public double SideWidth
        {
            get => (double)GetValue(SideWidthProperty);
            set => SetValue(SideWidthProperty, value);
        }

        /// <summary>Gets or sets the space between the parts.</summary>
        public double Gap
        {
            get => (double)GetValue(GapProperty);
            set => SetValue(GapProperty, value);
        }

        /// <summary>Gets or sets the width below which the parts stack.</summary>
        public double StackBelow
        {
            get => (double)GetValue(StackBelowProperty);
            set => SetValue(StackBelowProperty, value);
        }

        private bool IsSideBySide(double width) => !double.IsInfinity(width) && width >= StackBelow && InternalChildren.Count == 3;

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = availableSize.Width;
            if (IsSideBySide(width))
            {
                double mainWidth = Math.Max(0, width - SideWidth - Gap);
                InternalChildren[0].Measure(new Size(mainWidth, double.PositiveInfinity));
                InternalChildren[1].Measure(new Size(SideWidth, double.PositiveInfinity));
                InternalChildren[2].Measure(new Size(mainWidth, double.PositiveInfinity));
                double left = InternalChildren[0].DesiredSize.Height + Gap + InternalChildren[2].DesiredSize.Height;
                return new Size(width, Math.Max(left, InternalChildren[1].DesiredSize.Height));
            }

            double height = 0;
            double widest = 0;
            foreach (UIElement child in InternalChildren)
            {
                child.Measure(new Size(width, double.PositiveInfinity));
                height += child.DesiredSize.Height + (height > 0 ? Gap : 0);
                widest = Math.Max(widest, child.DesiredSize.Width);
            }

            return new Size(double.IsInfinity(width) ? widest : width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (IsSideBySide(finalSize.Width))
            {
                double mainWidth = Math.Max(0, finalSize.Width - SideWidth - Gap);
                double headerHeight = InternalChildren[0].DesiredSize.Height;
                InternalChildren[0].Arrange(new Rect(0, 0, mainWidth, headerHeight));
                InternalChildren[1].Arrange(new Rect(mainWidth + Gap, 0, SideWidth, InternalChildren[1].DesiredSize.Height));
                InternalChildren[2].Arrange(new Rect(0, headerHeight + Gap, mainWidth, InternalChildren[2].DesiredSize.Height));
                return finalSize;
            }

            double y = 0;
            foreach (UIElement child in InternalChildren)
            {
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                y += child.DesiredSize.Height + Gap;
            }

            return finalSize;
        }
    }
}
