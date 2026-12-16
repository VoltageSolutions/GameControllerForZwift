using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace GameControllerForZwift.UnitTests.Theme
{
    /// <summary>
    /// Keeps the layout, type, spacing, and radius tokens equal to the tables in docs/spec/ux/visual-system.md
    /// (UX-S-007, UX-S-015). Change a value in the spec and in the Layout.*.xaml or Space.xaml files together, or these
    /// tests fail. A failure names the spec rule, the token, and both values.
    /// </summary>
    public partial class LayoutSpecTests
    {
        private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
        private static readonly string[] Classes = ["Phone", "Tablet", "Desktop"];

        public static TheoryData<string> SizeClasses => new() { "Phone", "Tablet", "Desktop" };

        // The spec item, the token, and the part of the token that holds the value.
        private static readonly (string Item, string Key, string Part, string Rule)[] LayoutItems =
        [
            ("Page side margin", "Layout.PagePadding", "Left", "UX-V-051"),
            ("Page side margin", "Layout.PagePadding", "Right", "UX-V-051"),
            ("Page top padding", "Layout.PagePadding", "Top", "UX-V-051"),
            ("Page bottom padding", "Layout.PagePadding", "Bottom", "UX-V-051"),
            ("Gap between sections", "Layout.SectionGap", "", "UX-V-051"),
            ("Gap from a group label to its rows", "Layout.LabelGap", "", "UX-V-051"),
            ("Gap between list rows", "Layout.RowGap", "", "UX-V-051"),
            ("Gap between cards", "Layout.CardGap", "", "UX-V-051"),
            ("Card padding", "Layout.CardPadding", "Left", "UX-V-051"),
            ("Card padding", "Layout.CardPadding", "Top", "UX-V-051"),
            ("Gap between buttons in a group", "Layout.ButtonGap", "", "UX-V-031"),
            ("Status chip height", "Layout.ChipHeight", "", "UX-V-056"),
            ("Status chip padding, left and right", "Layout.ChipPadding", "Left", "UX-V-056"),
            ("Segmented pill padding, left and right", "Layout.SegmentPadding", "Left", "UX-V-029"),
            ("Segmented pill padding, left and right", "Layout.SegmentPadding", "Right", "UX-V-029"),
            ("Segmented pill padding, top and bottom", "Layout.SegmentPadding", "Top", "UX-V-029"),
            ("Segmented pill padding, top and bottom", "Layout.SegmentPadding", "Bottom", "UX-V-029"),
        ];

        private static readonly (string Role, string Key)[] TypeRoles =
        [
            ("Display", "Layout.DisplaySize"),
            ("Readout (big number)", "Layout.ReadoutSize"),
            ("Screen title", "Layout.PageTitleSize"),
            ("Title", "Layout.TitleSize"),
            ("Body", "Layout.BodySize"),
            ("Caption", "Layout.CaptionSize"),
        ];

        // A row of the component size tables, and the tokens whose values its cell lists in order.
        private static readonly (string Item, string[] Keys)[] ComponentSizes =
        [
            ("Minimum target (UX-V-020)", ["Size.Target"]),
            ("Focus ring width, offset, and the thickness it is drawn with", ["Size.Focus.Width", "Size.Focus.Offset", "Border.Focus"]),
            ("Focus ring distance outside the control", ["Inset.Focus"]),
            ("Focus ring radius: controls, fields", ["Radius.Focus", "Radius.Focus.Field"]),
            ("Icon grid and small icon", ["Size.Icon", "Size.IconSmall"]),
            ("Icon sizes: external link, More menu", ["Size.Icon.External", "Size.Icon.Menu"]),
            ("Icon stroke, heavy icon stroke", ["Stroke.Icon", "Stroke.Icon.Heavy"]),
            ("Icon scale: in a button, More button, close", ["Scale.Icon.Button", "Scale.Icon.More", "Scale.Icon.Close"]),
            ("Gap after a button icon", ["Inset.ButtonIcon"]),
            ("Button height: secondary, standard, primary", ["Size.Button.Height", "Size.Button.Standard.Height", "Size.Button.Primary.Height"]),
            ("Button minimum width: secondary, primary", ["Size.Button.MinWidth", "Size.Button.Primary.MinWidth"]),
            ("Button padding: secondary", ["Inset.Button"]),
            ("Button padding: standard", ["Inset.Button.Standard"]),
            ("Button padding: primary", ["Inset.Button.Primary"]),
            ("Full-width button limit, padding beside a dialog button", ["Size.ButtonMaxWidth", "Inset.DialogButton"]),
            ("Row minimum height, content height", ["Size.Row.Height", "Size.Row.ContentHeight"]),
            ("Row: margin over the second line", ["Inset.Row.Line"]),
            ("Row: margin before the trailing word", ["Inset.Row.Trailing"]),
            ("Row: margin before the trailing mark", ["Inset.Row.Mark"]),
            ("Row text width, row minimum column width", ["Size.RowTextWidth", "Size.RowMinWidth"]),
            ("Segmented track padding", ["Inset.Track"]),
            ("Segmented radius: pill, track", ["Radius.Segment", "Radius.Track"]),
            ("Tab padding", ["Inset.Tab"]),
            ("Tab minimum width", ["Size.TabMinWidth"]),
            ("Field height, minimum width, radius (UX-V-039)", ["Size.Field.Height", "Size.Field.MinWidth", "Radius.Field"]),
            ("Dropdown field padding", ["Inset.Field.Dropdown"]),
            ("Text box padding", ["Inset.Field.Text"]),
            ("Dropdown chevron margin", ["Inset.Field.Chevron"]),
            ("Dropdown list radius, padding (UX-V-040)", ["Radius.Dropdown", "Inset.Dropdown"]),
            ("Dropdown list shadow room, offset across, offset down, greatest height", ["Inset.Dropdown.Shadow", "Offset.Dropdown.X", "Offset.Dropdown.Y", "Size.Dropdown.MaxHeight"]),
            ("Dropdown item height, radius", ["Size.DropdownItem.Height", "Radius.DropdownItem"]),
            ("Dropdown item padding", ["Inset.DropdownItem"]),
            ("Picker width: least, greatest, floor", ["Size.PickerMinWidth", "Size.PickerMaxWidth", "Size.PickerFloorWidth"]),
            ("Number box width", ["Size.NumberBoxWidth"]),
            ("Checkbox and radio size, radius, dot, check", ["Size.Choice.Box", "Radius.Choice", "Size.Choice.Dot", "Size.Choice.Check"]),
            ("Choice outline, radio stroke (UX-V-043)", ["Border.Choice", "Stroke.Choice"]),
            ("Check mark margin", ["Inset.Choice.Check"]),
            ("Margin between a choice and its label", ["Inset.Choice.Label"]),
            ("Margin between a switch label and the switch", ["Inset.Switch.Label"]),
            ("Switch width, height, radius, knob", ["Size.Switch.Width", "Size.Switch.Height", "Radius.Switch", "Size.Switch.Knob"]),
            ("Switch knob margin", ["Inset.Switch.Knob"]),
            ("Status dot", ["Size.StatusDot"]),
            ("Check mark column width", ["Size.Check"]),
            ("Chip height", ["Size.Chip.Height"]),
            ("Chip padding", ["Inset.Chip"]),
            ("Key chip width, height", ["Size.KeyChipWidth", "Size.KeyChipHeight"]),
            ("Live key chip minimum width, height", ["Size.LiveChip.MinWidth", "Size.LiveChip.Height"]),
            ("Step badge size, radius", ["Size.StepBadge", "Radius.StepBadge"]),
            ("Step line width, height", ["Size.StepLineWidth", "Size.StepLineHeight"]),
            ("Segment label padding", ["Inset.Segment"]),
            ("Live key chip padding", ["Inset.LiveChip"]),
            ("Dialog width", ["Size.DialogWidth"]),
            ("Dialog body padding", ["Inset.Dialog.Body"]),
            ("Dialog footer padding", ["Inset.Dialog.Footer"]),
            ("Sheet width", ["Size.SheetWidth"]),
            ("Sheet radius", ["Radius.Sheet"]),
            ("Sheet padding", ["Inset.Sheet"]),
            ("Sheet header padding", ["Inset.SheetHeader"]),
            ("Reader margin", ["Inset.Reader"]),
            ("Picker item radius", ["Radius.PickerItem"]),
            ("Picker item padding", ["Inset.PickerItem"]),
            ("Sidebar width, rail width", ["Size.Sidebar.Width", "Size.Rail.Width"]),
            ("Sidebar padding", ["Inset.Sidebar"]),
            ("Rail padding", ["Inset.Rail"]),
            ("Bottom bar margin", ["Inset.BottomBar.Margin"]),
            ("Bottom bar padding", ["Inset.BottomBar"]),
            ("Sidebar tab height, radius", ["Size.Nav.Sidebar.Height", "Radius.Nav.Sidebar"]),
            ("Sidebar tab padding", ["Inset.Nav.Sidebar"]),
            ("Sidebar tab margin below", ["Inset.Nav.SidebarItem"]),
            ("Sidebar label margin", ["Inset.Nav.SidebarLabel"]),
            ("Rail tab width, height", ["Size.Nav.Rail.Width", "Size.Nav.Rail.Height"]),
            ("Rail tab margin below", ["Inset.Nav.RailItem"]),
            ("Margin over a label under an icon", ["Inset.Nav.StackedLabel"]),
            ("Bottom tab height, radius", ["Size.Nav.Bottom.Height", "Radius.Nav.Bottom"]),
            ("Bottom tab margin", ["Inset.Nav.BottomItem"]),
            ("Connections dot size, ring", ["Size.Nav.Dot", "Stroke.Nav.Dot"]),
            ("Connections dot margin", ["Inset.Nav.Dot"]),
            ("More button circle, radius", ["Size.More.Circle", "Radius.More"]),
            ("Back button size, radius", ["Size.Back", "Radius.Back"]),
            ("More menu pill height", ["Size.Menu.Height"]),
            ("More menu pill padding", ["Inset.Menu"]),
            ("Title bar height, window button width and height", ["Size.TitleBarHeight", "Size.Caption.Width", "Size.Caption.Height"]),
            ("Title bar dot", ["Size.TitleBar.Dot"]),
            ("Title bar brand margin", ["Inset.TitleBar.Brand"]),
            ("Title bar name margin", ["Inset.TitleBar.Name"]),
            ("Close button hover color, label color", ["Brush.caption-close", "Brush.on-caption-close"]),
            ("Two columns from width, side column, gap (UX-V-049)", ["Size.Breakpoint.TwoColumn", "Size.SideColumn", "Size.ColumnGap"]),
            ("Controller drawing width, height", ["Size.DiagramWidth", "Size.DiagramHeight"]),
            ("Color tile radius, border", ["Radius.Tile", "Border.Hairline"]),
            ("Window starting width, height", ["Size.Window.InitialWidth", "Size.Window.InitialHeight"]),
            ("Window minimum width, height", ["Size.Window.MinWidth", "Size.Window.MinHeight"]),
            ("Window width from which the layout is desktop, tablet (UX-N-010)", ["Size.Breakpoint.Sidebar", "Size.Breakpoint.Rail"]),
            ("Icon size: navigation, back button (UX-V-054)", ["Size.Icon.Nav", "Size.Icon.Back"]),
            ("Seconds a notice stays on screen (CFG-031)", ["Duration.Notice.Seconds"]),
            ("Film over a pill button: hover, press", ["Opacity.Button.Hover", "Opacity.Button.Pressed"]),
            ("Film over a row or picker item: hover, press", ["Opacity.Row.Hover", "Opacity.Row.Pressed"]),
            ("Opacity of a choice under the pointer, of a disabled choice", ["Opacity.Choice.Hover", "Opacity.Disabled"]),
            ("Opacity of the accent tint of a selected row", ["Opacity.Selected"]),
            ("Opacity of a faded controller drawing", ["Opacity.Art.Faded"]),
            ("Opacity of the faded mini overlay", ["Opacity.Overlay.Faded"]),
            ("Mini overlay width, height", ["Size.Overlay.Width", "Size.Overlay.Height"]),
            ("Mini overlay padding, distance from the screen edge", ["Inset.Overlay", "Size.Overlay.Margin"]),
            ("Body typeface, and the typeface of the system controls (UX-V-011)", ["Font.Figtree", "ContentControlThemeFontFamily"]),
            ("Monospace typeface", ["Font.Mono"]),
        ];

        private static readonly (string Item, string[] Keys)[] FixedTypeSizes =
        [
            ("Weights: regular, semibold, bold, heavy", ["Type.Weight.Regular", "Type.Weight.SemiBold", "Type.Weight.Bold", "Type.Weight.Heavy"]),
            ("Section label size, row title size, row caption size", ["Type.Section.Size", "Type.RowTitle.Size", "Type.RowCaption.Size"]),
            ("Section label indent", ["Inset.Section.Label"]),
            ("Lead size, line height", ["Type.Lead.Size", "Type.Lead.LineHeight"]),
            ("Changed mark, stat, chip label", ["Type.Mark.Size", "Type.Stat.Size", "Type.Chip.Size"]),
            ("Button label: secondary, standard, primary", ["Type.Button.Size", "Type.Button.Standard.Size", "Type.Button.Primary.Size"]),
            ("Field text, segment label, tab label", ["Type.Field.Size", "Type.Segment.Size", "Type.Tab.Size"]),
            ("Navigation label: sidebar, rail and bottom bar, More menu", ["Type.Nav.Size", "Type.Nav.Compact.Size", "Type.Menu.Size"]),
            ("Title bar name, window button glyph", ["Type.TitleBar.Size", "Type.Glyph.Size"]),
            ("Document headings: level 2, level 3 and below", ["Type.Heading2.Size", "Type.Heading3.Size"]),
            ("Document heading margin, level 2 and above", ["Inset.Heading"]),
            ("Document heading margin, level 3 and below", ["Inset.Heading.Minor"]),
            ("Code block padding", ["Inset.CodeBlock"]),
            ("Small, body, subtitle, title, and large title of the Fluent text styles", ["CaptionFontSize", "BodyFontSize", "SubtitleFontSize", "TitleFontSize", "TitleLargeFontSize"]),
        ];

        [Theory]
        [MemberData(nameof(SizeClasses))]
        public void UXV051_LayoutTableMatchesTheLayoutTokens(string sizeClass)
        {
            Dictionary<string, string[]> table = Table("## Layout and spacing", 4);
            Dictionary<string, string> tokens = Tokens($"Layout.{sizeClass}.xaml");
            int column = Array.IndexOf(Classes, sizeClass);

            foreach ((string item, string key, string part, string rule) in LayoutItems)
            {
                Assert.True(table.ContainsKey(item), $"{rule}: the spec table has no row \"{item}\".");
                double expected = Parse(table[item][column]);
                double actual = Part(tokens, key, part);
                Assert.True(expected == actual, $"{rule} {key}{(part.Length > 0 ? "." + part : string.Empty)} ({sizeClass}): spec \"{item}\" says {expected}, Layout.{sizeClass}.xaml has {actual}.");
            }
        }

        [Theory]
        [MemberData(nameof(SizeClasses))]
        public void UXV051_RowPaddingMatchesTheSpec(string sizeClass)
        {
            // "12, 20" is the vertical and then the horizontal padding.
            string cell = Table("## Layout and spacing", 4)["Row padding (vertical, horizontal)"][Array.IndexOf(Classes, sizeClass)];
            double[] spec = cell.Split(',').Select(Parse).ToArray();
            Dictionary<string, string> tokens = Tokens($"Layout.{sizeClass}.xaml");

            Assert.True(spec[0] == Part(tokens, "Layout.RowPadding", "Top") && spec[0] == Part(tokens, "Layout.RowPadding", "Bottom"),
                $"UX-V-051 Layout.RowPadding vertical ({sizeClass}): spec says {spec[0]}, Layout.{sizeClass}.xaml has {Part(tokens, "Layout.RowPadding", "Top")}.");
            Assert.True(spec[1] == Part(tokens, "Layout.RowPadding", "Left") && spec[1] == Part(tokens, "Layout.RowPadding", "Right"),
                $"UX-V-051 Layout.RowPadding horizontal ({sizeClass}): spec says {spec[1]}, Layout.{sizeClass}.xaml has {Part(tokens, "Layout.RowPadding", "Left")}.");
        }

        [Theory]
        [MemberData(nameof(SizeClasses))]
        public void UXV050_TypeTableMatchesTheTypeTokens(string sizeClass)
        {
            Dictionary<string, string[]> table = Table("## Type", 3);
            Dictionary<string, string> tokens = Tokens($"Layout.{sizeClass}.xaml");

            // Desktop uses the tablet column.
            int column = sizeClass == "Phone" ? 0 : 1;
            foreach ((string role, string key) in TypeRoles)
            {
                Assert.True(table.ContainsKey(role), $"UX-V-050: the type table has no row \"{role}\".");
                string[] range = table[role][column].Split(" to ", StringSplitOptions.TrimEntries);
                double low = Parse(range[0]);
                double high = Parse(range[^1]);
                double actual = Part(tokens, key, string.Empty);
                Assert.True(actual >= low && actual <= high, $"UX-V-050 {key} ({sizeClass}): spec \"{role}\" says {table[role][column]}, Layout.{sizeClass}.xaml has {actual}.");
            }
        }

        [Fact]
        public void UXS007_TheThreeLayoutFilesHoldTheSameKeys()
        {
            string[] phone = Tokens("Layout.Phone.xaml").Keys.Order(StringComparer.Ordinal).ToArray();

            Assert.Equal(phone, Tokens("Layout.Tablet.xaml").Keys.Order(StringComparer.Ordinal));
            Assert.Equal(phone, Tokens("Layout.Desktop.xaml").Keys.Order(StringComparer.Ordinal));
        }

        [Fact]
        public void UXV015_SpacingScaleMatchesTheSpaceTokens()
        {
            string row = Regex.Match(SpecText(), @"^\| Spacing scale \| (?<values>[^|]+) \| UX-V-015 \|", RegexOptions.Multiline).Groups["values"].Value;
            double[] spec = row.Split(',').Select(Parse).ToArray();
            Assert.NotEmpty(spec);

            Dictionary<string, string> space = Tokens("Space.xaml");
            double[] actual = space.Keys.Where(k => k.StartsWith("Space.", StringComparison.Ordinal)).Select(k => Parse(space[k])).Order().ToArray();

            Assert.True(spec.SequenceEqual(actual), $"UX-V-015 Space.*: spec says {string.Join(", ", spec)}, Space.xaml has {string.Join(", ", actual)}.");
        }

        [Theory]
        [InlineData("Radius.Row", "Rows", "UX-V-017")]
        [InlineData("Radius.Card", "Cards", "UX-V-018")]
        [InlineData("Radius.Panel", "Panels", "UX-V-019")]
        public void UXV017_RadiiFallInTheSpecRange(string key, string item, string rule)
        {
            string cell = Regex.Match(SpecText(), $@"^\| {item} \| Radius (?<value>[^|]+?) \| {rule} \|", RegexOptions.Multiline).Groups["value"].Value;
            Assert.False(string.IsNullOrEmpty(cell), $"{rule}: the spec has no \"{item}\" radius row.");

            double[] range = Regex.Matches(cell, @"\d+").Select(m => Parse(m.Value)).ToArray();
            double actual = Parse(Tokens("Space.xaml")[key]);

            Assert.True(actual >= range[0] && actual <= range[^1], $"{rule} {key}: spec says \"{cell}\", Space.xaml has {actual}.");
        }

        [Fact]
        public void UXV070_ComponentSizeTablesMatchTheTokens()
        {
            Dictionary<string, string[]> table = Table("## Component sizes", 2);
            Dictionary<string, string> tokens = SharedTokens();

            foreach ((string item, string[] keys) in ComponentSizes.Concat(FixedTypeSizes))
            {
                Assert.True(table.ContainsKey(item), $"UX-V-070: the spec tables have no row \"{item}\".");
                string[] spec = table[item][0].Split(',', StringSplitOptions.TrimEntries);
                string[] actual = keys.SelectMany(key =>
                {
                    Assert.True(tokens.ContainsKey(key), $"UX-V-070: the tokens have no key {key}.");
                    // A typeface token is a font URI that ends in the family name.
                    string value = tokens[key];
                    value = value.StartsWith("pack:", StringComparison.Ordinal) ? value[(value.IndexOf('#') + 1)..] : value;
                    return value.Split(',', StringSplitOptions.TrimEntries);
                }).ToArray();

                Assert.True(spec.SequenceEqual(actual, StringComparer.OrdinalIgnoreCase),
                    $"UX-V-070 {string.Join(", ", keys)}: spec \"{item}\" says {table[item][0]}, the tokens have {string.Join(", ", actual)}.");
            }
        }

        [Fact]
        public void UXV070_EverySharedTokenIsInASpecTable()
        {
            // The spacing scale, the gaps made from it, and the three surface radii have their own spec rows and tests.
            IEnumerable<string> missing = Tokens("Space.xaml").Keys
                .Where(k => !k.StartsWith("Space.", StringComparison.Ordinal) && !k.StartsWith("Gap.", StringComparison.Ordinal))
                .Except(["Radius.Row", "Radius.Card", "Radius.Panel"])
                .Except(ComponentSizes.Concat(FixedTypeSizes).SelectMany(row => row.Keys));

            Assert.Empty(missing);
        }

        [Fact]
        public void UXV015_EveryGapTokenIsItsNumber()
        {
            foreach ((string key, string value) in Tokens("Space.xaml").Where(t => t.Key.StartsWith("Gap.", StringComparison.Ordinal)))
            {
                Assert.Equal(key["Gap.".Length..], value);
            }
        }

        [Theory]
        [InlineData("Row, dialog, and secondary actions", "Size.Button.Height", "Inset.Button", "Type.Button.Size", "Type.Weight.Bold")]
        [InlineData("Standard", "Size.Button.Standard.Height", "Inset.Button.Standard", "Type.Button.Standard.Size", "Type.Weight.Bold")]
        [InlineData("The screen's one primary action", "Size.Button.Primary.Height", "Inset.Button.Primary", "Type.Button.Primary.Size", "Type.Weight.Heavy")]
        public void UXV026_ButtonTableMatchesTheButtonTokens(string kind, string height, string inset, string size, string weight)
        {
            string[] row = Table("## Buttons", 4)[kind];
            Dictionary<string, string> tokens = Tokens("Space.xaml");
            string[] heights = row[0].Split(" to ");
            double[] sizes = Regex.Matches(row[2], @"\d+").Select(m => Parse(m.Value)).ToArray();

            Assert.InRange(Parse(tokens[height]), Parse(heights[0]), Parse(heights[^1]));
            Assert.Equal(Parse(row[1]), Part(tokens, inset, "Left"));
            Assert.InRange(Parse(tokens[size]), sizes[0], sizes[1]);
            var converted = (System.Windows.FontWeight)new System.Windows.FontWeightConverter().ConvertFromInvariantString(tokens[weight])!;
            Assert.Equal(sizes[2], converted.ToOpenTypeWeight());
        }

        [Fact]
        public void UXV054_IconSizesMatchTheSpecRule()
        {
            Dictionary<string, string> tokens = Tokens("Space.xaml");

            Assert.InRange(Parse(tokens["Size.Icon"]) * Parse(tokens["Scale.Icon.Button"]), 18, 20);
            Assert.InRange(Parse(tokens["Size.IconSmall"]), 18, 20);

            Match rule = Regex.Match(SpecText(), @"Icons must be (?<nav>\d+) px in the navigation.*and (?<back>\d+) px for the back button");
            Assert.True(rule.Success, "UX-V-054: the spec states no navigation and back icon sizes.");
            Assert.Equal(Parse(rule.Groups["nav"].Value), Parse(tokens["Size.Icon.Nav"]));
            Assert.Equal(Parse(rule.Groups["back"].Value), Parse(tokens["Size.Icon.Back"]));
        }

        [Fact]
        public void UXN010_TheViewModelBreakpointsMatchTheTokens()
        {
            Dictionary<string, string> tokens = Tokens("Space.xaml");

            Assert.Equal(UI.WPF.MainWindowViewModel.SidebarMinWidth, Parse(tokens["Size.Breakpoint.Sidebar"]));
            Assert.Equal(UI.WPF.MainWindowViewModel.RailMinWidth, Parse(tokens["Size.Breakpoint.Rail"]));
        }

        [Fact]
        public void UXV021_TheFocusRingSitsOutsideTheControlByOffsetPlusWidth()
        {
            Dictionary<string, string> tokens = Tokens("Space.xaml");
            string row = Regex.Match(SpecText(), @"^\| Focus ring \| (?<width>\d+) px, (?<offset>\d+) px offset \|", RegexOptions.Multiline).Value;
            double[] spec = Regex.Matches(row, @"\d+").Select(m => Parse(m.Value)).ToArray();

            Assert.Equal([Parse(tokens["Size.Focus.Width"]), Parse(tokens["Size.Focus.Offset"])], spec);
            Assert.Equal(-(spec[0] + spec[1]), Parse(tokens["Inset.Focus"]));
        }

        // The shared tokens, and the colors of the token sets that the component tables list.
        private static Dictionary<string, string> SharedTokens()
        {
            Dictionary<string, string> tokens = Tokens("Space.xaml");
            foreach (string mode in new[] { "Dark", "Light" })
            {
                XDocument document = XDocument.Load(RepoPaths.Resource($"Theme/Tokens.{mode}.xaml"));
                foreach (XElement brush in document.Root!.Elements().Where(e => ((string?)e.Attribute(Xaml + "Key"))?.Contains("caption-close", StringComparison.Ordinal) == true))
                {
                    string key = (string)brush.Attribute(Xaml + "Key")!;
                    string color = (string)brush.Attribute("Color")!;
                    Assert.True(!tokens.TryGetValue(key, out string? other) || other == color, $"UX-V-070: {key} differs between Tokens.Dark.xaml and Tokens.Light.xaml.");
                    tokens[key] = color;
                }
            }

            return tokens;
        }

        // The rows of the table that follows a heading, keyed by the first cell.
        private static Dictionary<string, string[]> Table(string heading, int columns)
        {
            string text = SpecText();
            int start = text.IndexOf(heading + "\n", StringComparison.Ordinal);
            Assert.True(start >= 0, "The spec has no section " + heading);
            string section = text[start..];
            int next = section.IndexOf("\n## ", heading.Length, StringComparison.Ordinal);
            if (next > 0)
            {
                section = section[..next];
            }

            var rows = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (Match match in TableRow().Matches(section))
            {
                string[] cells = match.Groups["cells"].Value.Split('|', StringSplitOptions.TrimEntries);
                if (cells.Length == columns && !cells[0].StartsWith("---", StringComparison.Ordinal) && cells[0] is not ("Item" or "Role"))
                {
                    rows.TryAdd(cells[0], cells[1..]);
                }
            }

            return rows;
        }

        // The value of each x:Key in a resource dictionary, as text.
        private static Dictionary<string, string> Tokens(string file)
        {
            XDocument document = XDocument.Load(RepoPaths.Resource(file));
            return document.Root!.Elements()
                .Where(e => e.Attribute(Xaml + "Key") is not null)
                .ToDictionary(e => (string)e.Attribute(Xaml + "Key")!, e => e.Value.Trim(), StringComparer.Ordinal);
        }

        // A number, or one side of a Thickness ("20" for all sides, or "left,top,right,bottom").
        private static double Part(Dictionary<string, string> tokens, string key, string part)
        {
            Assert.True(tokens.TryGetValue(key, out string? value), $"The tokens have no key {key}.");
            string[] sides = value.Split(',', StringSplitOptions.TrimEntries);
            if (part.Length == 0 || sides.Length == 1)
            {
                return Parse(sides[0]);
            }

            int index = part switch { "Left" => 0, "Top" => 1, "Right" => 2, _ => 3 };
            return Parse(sides[index]);
        }

        private static string SpecText() => File.ReadAllText(RepoPaths.VisualSystemSpec()).ReplaceLineEndings("\n");

        private static double Parse(string text) => double.Parse(text.Trim(), CultureInfo.InvariantCulture);

        [GeneratedRegex(@"^\|(?<cells>.+)\|\s*$", RegexOptions.Multiline)]
        private static partial Regex TableRow();
    }
}
