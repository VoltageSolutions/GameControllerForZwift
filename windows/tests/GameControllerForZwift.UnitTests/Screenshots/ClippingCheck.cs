using GameControllerForZwift.UI.WPF.Controls;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace GameControllerForZwift.UI.WPF.Tests.Screenshots
{
    /// <summary>One element whose content is cut off by the space its parent gave it, and by how many pixels.</summary>
    internal sealed record Clip(string Element, double Width, double Height)
    {
        public override string ToString()
        {
            string wide = Width > 0 ? string.Create(CultureInfo.InvariantCulture, $"{Width:0.#} px wide") : string.Empty;
            string high = Height > 0 ? string.Create(CultureInfo.InvariantCulture, $"{Height:0.#} px high") : string.Empty;
            return $"{Element}: {string.Join(", ", new[] { wide, high }.Where(part => part.Length > 0))}";
        }
    }

    /// <summary>
    /// Finds content that does not fit in the space its parent gave it (docs/spec/ux/style-system.md, UX-S-021). It walks the
    /// visual tree of a rendered screen and checks the controller drawing, text, images, and viewboxes.
    /// </summary>
    internal static class ClippingCheck
    {
        // Layout rounds to device pixels, so a fraction of a pixel is not a clip.
        private const double Tolerance = 0.5;

        public static IReadOnlyList<Clip> Find(DependencyObject root)
        {
            var clips = new List<Clip>();
            Visit(root, clips);
            return clips;
        }

        private static void Visit(DependencyObject node, List<Clip> clips)
        {
            if (node is FrameworkElement { IsVisible: true } element)
            {
                Clip? clip = element switch
                {
                    ControllerDiagramView or TextBlock or Image or Viewbox => Check(element),
                    _ => null,
                };
                if (clip is not null)
                {
                    clips.Add(clip);
                }
            }

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
            {
                Visit(VisualTreeHelper.GetChild(node, i), clips);
            }
        }

        // The parent's slot is the space it gave the element. The element is clipped when it is larger than the slot, less its margin.
        private static Clip? Check(FrameworkElement element)
        {
            Rect slot = LayoutInformation.GetLayoutSlot(element);
            double width = element.RenderSize.Width - (slot.Width - element.Margin.Left - element.Margin.Right);
            double height = element.RenderSize.Height - (slot.Height - element.Margin.Top - element.Margin.Bottom);

            // A viewbox that does not stretch cuts off a child larger than itself.
            if (element is Viewbox { Stretch: Stretch.None, Child: FrameworkElement child })
            {
                width = Math.Max(width, child.RenderSize.Width - element.RenderSize.Width);
                height = Math.Max(height, child.RenderSize.Height - element.RenderSize.Height);
            }

            width = width > Tolerance ? width : 0;
            height = height > Tolerance ? height : 0;
            return width > 0 || height > 0 ? new Clip(NameOf(element), width, height) : null;
        }

        private static string NameOf(FrameworkElement element)
        {
            string id = AutomationProperties.GetAutomationId(element);
            string label = id.Length > 0 ? id : element.Name;
            string text = element is TextBlock textBlock ? $" \"{Shorten(textBlock.Text)}\"" : string.Empty;
            return $"{element.GetType().Name}{(label.Length > 0 ? " " + label : string.Empty)}{text}";
        }

        private static string Shorten(string text) => text.Length <= 40 ? text : text[..40] + "...";
    }
}
