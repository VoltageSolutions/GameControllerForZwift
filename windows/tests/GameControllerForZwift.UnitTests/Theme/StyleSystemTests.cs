using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace GameControllerForZwift.UnitTests.Theme
{
    /// <summary>
    /// Keeps raw style values in the token files (UX-S-012 to UX-S-014, UX-S-016 to UX-S-020). Screens and components set
    /// no size, spacing, radius, font, opacity, or color of their own. They use tokens. A value that is not a
    /// style decision, such as 0, Auto, a star size, or a binding, is fine. An exception goes in
    /// <c>StyleSystemAllowlist.txt</c> with a reason. The art (the controller drawings and the wordmark) is exempt.
    /// </summary>
    public partial class StyleSystemTests
    {
        private static readonly HashSet<string> SizeAttributes = new(StringComparer.Ordinal)
        {
            "Margin", "Padding", "BorderThickness", "FontSize", "FontWeight", "CornerRadius", "Height", "Width", "MinHeight", "MinWidth", "MaxHeight", "MaxWidth", "LineHeight",
            "StrokeThickness", "MaxDropDownHeight", "HorizontalOffset", "VerticalOffset", "Gap", "SideWidth", "SideOffset", "StackBelow", "MinColumnWidth", "ScaleX", "ScaleY", "Opacity", "FontFamily",
        };

        private static readonly HashSet<string> ColorAttributes = new(StringComparer.Ordinal)
        {
            "Background", "Foreground", "Fill", "Stroke", "BorderBrush", "Color", "OpacityMask",
        };

        // A resource of one of these types is a token, so it belongs in a token file.
        private static readonly HashSet<string> TokenTypes = new(StringComparer.Ordinal)
        {
            "Double", "Int32", "Thickness", "CornerRadius", "FontWeight", "GridLength", "Color", "SolidColorBrush", "FontFamily",
        };

        private static readonly string[] TokenFiles =
        [
            "Resources/Space.xaml", "Resources/Layout.Phone.xaml", "Resources/Layout.Tablet.xaml", "Resources/Layout.Desktop.xaml",
            "Resources/Theme/Tokens.Dark.xaml", "Resources/Theme/Tokens.Light.xaml",
        ];

        private static readonly string[] ArtFiles =
        [
            "Controls/ControllerDiagramView.xaml", "Controls/ControllerDiagramView.xaml.cs", "Controls/ControllerSvgLoader.cs",
            "Controls/VoltageWordmark.xaml", "Controls/VoltageWordmark.xaml.cs",
        ];

        private sealed record Violation(string File, int Line, string Attribute, string Value)
        {
            public override string ToString() => $"{File}:{Line} {Attribute}=\"{Value}\"";
        }

        private sealed record AllowedValue(string File, string Attribute, string Value, string Reason);

        [Fact]
        public void UXS012_ScreensSetNoRawValues() => AssertNone("UX-S-012: raw values in screens", Scan(ScreenFiles()));

        [Fact]
        public void UXS018_ComponentsSetNoRawValues() => AssertNone("UX-S-018: raw values in components", Scan(ComponentFiles()));

        [Fact]
        public void UXS018_ComponentCodeHoldsNoRawValues() => AssertNone("UX-S-018: raw values in component code", CodeViolations());

        [Fact]
        public void UXS014_EveryAllowlistEntryHasAReasonAndMatchesAValue()
        {
            List<Violation> found = [.. Scan(ScreenFiles()), .. Scan(ComponentFiles()), .. CodeViolations()];

            foreach (AllowedValue entry in Allowlist())
            {
                Assert.False(string.IsNullOrWhiteSpace(entry.Reason), $"UX-S-014: the allowlist entry for {entry.File} {entry.Attribute}={entry.Value} has no reason.");
                Assert.True(found.Any(v => Matches(entry, v)), $"UX-S-014: the allowlist entry {entry.File} {entry.Attribute}={entry.Value} matches no raw value. Remove it.");
            }
        }

        [Fact]
        public void UXV072_RowsInsideCardsAreInset()
        {
            List<string> found = [];
            foreach (string path in ScreenFiles())
            {
                XDocument document = XDocument.Load(path, LoadOptions.SetLineInfo);
                foreach (XElement card in document.Descendants().Where(e => e.Name.LocalName == "Card" || HasStyle(e, "Surface.Card") || HasStyle(e, "Surface.Panel")))
                {
                    foreach (XElement row in card.Descendants().Where(e => HasStyle(e, "Surface.Row") || e.Name.LocalName == "ActionRow"))
                    {
                        found.Add($"{Relative(path)}:{((System.Xml.IXmlLineInfo)row).LineNumber}");
                    }
                }
            }

            Assert.True(found.Count == 0, "UX-V-072: rows inside a card must use Surface.Row.Inset: " + string.Join(", ", found));
        }

        [Fact]
        public void UXV072_TheCheckFindsARowInACard()
        {
            const string xaml = "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Border Style=\"{StaticResource Surface.Card}\"><Border Style=\"{StaticResource Surface.Row}\" /></Border><Border Style=\"{StaticResource Surface.Card}\"><Border Style=\"{StaticResource Surface.Row.Inset}\" /></Border></Grid>";
            XDocument document = XDocument.Parse(xaml);

            int rows = document.Descendants()
                .Where(e => HasStyle(e, "Surface.Card"))
                .Sum(card => card.Descendants().Count(e => HasStyle(e, "Surface.Row")));

            Assert.Equal(1, rows);
        }

        // True when the element's Style is exactly the named resource.
        private static bool HasStyle(XElement element, string key) =>
            (string?)element.Attribute("Style") is string style
            && (style == "{StaticResource " + key + "}" || style == "{DynamicResource " + key + "}");

        [Fact]
        public void UXS016_TheTestSeesTheFiles()
        {
            List<string> screens = ScreenFiles().Select(Relative).ToList();
            List<string> components = ComponentFiles().Select(Relative).ToList();
            List<string> code = CodeFiles().Select(Relative).ToList();

            Assert.Contains("MainWindow.xaml", screens);
            Assert.Contains("Views/RidePage.xaml", screens);
            Assert.Contains("Views/ControllerSetupPage.xaml", screens);
            Assert.Contains("Dialogs/MessageDialogWindow.xaml", screens);
            Assert.Contains("Resources/Controls.xaml", components);
            Assert.Contains("Resources/Shell.xaml", components);
            Assert.DoesNotContain("Resources/Space.xaml", components);
            Assert.DoesNotContain("Controls/VoltageWordmark.xaml", components);
            Assert.Contains("Controls/ColumnGrid.cs", code);
            Assert.DoesNotContain("Controls/ControllerSvgLoader.cs", code);
        }

        [Fact]
        public void UXS017_TheTokenAndArtFilesExist()
        {
            foreach (string file in TokenFiles.Concat(ArtFiles))
            {
                Assert.True(File.Exists(Path.Combine(RepoPaths.App(), file)), "UX-S-017: no file " + file);
            }
        }

        [Fact]
        public void UXS019_NoStyleFileIsNamedForAScreen()
        {
            // The screen specs name the screens. A file that several screens share, such as the document styles, is fine.
            IEnumerable<string> screens = Directory.EnumerateFiles(Path.Combine(RepoPaths.Root(), "docs", "spec", "screens"), "*.md")
                .Select(Path.GetFileNameWithoutExtension)
                .OfType<string>();
            List<string> styleFiles = Directory.EnumerateFiles(Path.Combine(RepoPaths.App(), "Resources"), "*.xaml")
                .Select(Path.GetFileNameWithoutExtension).OfType<string>().ToList();

            foreach (string screen in screens)
            {
                Assert.DoesNotContain(styleFiles, file => file.Contains(screen, StringComparison.OrdinalIgnoreCase));
            }
        }

        [Theory]
        [InlineData("Margin", "8,0,0,0", true)]
        [InlineData("Margin", "0,0,0,0", false)]
        [InlineData("Margin", "{DynamicResource Layout.PagePadding}", false)]
        [InlineData("Width", "*", false)]
        [InlineData("Width", "2*", false)]
        [InlineData("Width", "Auto", false)]
        [InlineData("Width", "120", true)]
        [InlineData("FontSize", "16", true)]
        [InlineData("FontWeight", "Bold", true)]
        [InlineData("CornerRadius", "{StaticResource Radius.Card}", false)]
        [InlineData("Fill", "#ED7600", true)]
        [InlineData("Foreground", "White", true)]
        [InlineData("Background", "Transparent", false)]
        [InlineData("Foreground", "{DynamicResource Brush.text}", false)]
        [InlineData("StrokeThickness", "2", true)]
        [InlineData("Opacity", "0.5", true)]
        [InlineData("Opacity", "0", false)]
        [InlineData("FontFamily", "Consolas", true)]
        public void UXS012_TheRuleClassifiesValues(string attribute, string value, bool isRaw)
        {
            Assert.Equal(isRaw, IsRaw(attribute, value));
        }

        [Fact]
        public void UXS016_AFailureNamesTheFileLineAttributeAndValue()
        {
            const string xaml = """
                <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                  <TextBlock FontSize="17" Margin="0" />
                  <Style><Setter Property="Padding" Value="8" /></Style>
                  <Border Background="#FFFFFF" Width="{StaticResource Space.8}" />
                  <CornerRadius>14</CornerRadius>
                </Grid>
                """;

            List<Violation> found = Scan(XDocument.Parse(xaml, LoadOptions.SetLineInfo), "Views/Sample.xaml");

            Assert.Equal(
                ["Views/Sample.xaml:2 FontSize=\"17\"", "Views/Sample.xaml:3 Padding=\"8\"", "Views/Sample.xaml:4 Background=\"#FFFFFF\"", "Views/Sample.xaml:5 CornerRadius=\"14\""],
                found.Select(v => v.ToString()));
        }

        [Theory]
        [InlineData("var a = new Thickness(0, 0, 8, 8);", "Thickness")]
        [InlineData("var a = new CornerRadius(14);", "CornerRadius")]
        [InlineData("label.FontSize = 16;", "FontSize")]
        [InlineData("var b = new Border { MinWidth = 40 };", "MinWidth")]
        [InlineData("new FrameworkPropertyMetadata(320.0, options)", "Metadata")]
        [InlineData("var a = new Thickness(0, 0, gap, gap); box.Width = width; double Height = 0;", null)]
        [InlineData("new FrameworkPropertyMetadata(0.0, options)", null)]
        public void UXS018_TheCodeRuleFindsNumbers(string code, string? attribute)
        {
            Assert.Equal(attribute is null ? [] : new[] { attribute }, ScanCode(code, "Controls/Sample.cs").Select(v => v.Attribute));
        }

        private static void AssertNone(string what, List<Violation> found)
        {
            List<AllowedValue> allowed = Allowlist();
            List<Violation> notAllowed = found.Where(v => !allowed.Any(a => Matches(a, v))).ToList();

            Assert.True(notAllowed.Count == 0,
                what + ". Use a token or a component, or add an allowlist entry with a reason.\n" + string.Join("\n", notAllowed));
        }

        private static bool Matches(AllowedValue entry, Violation violation) =>
            string.Equals(entry.File, violation.File, StringComparison.OrdinalIgnoreCase)
            && entry.Attribute == violation.Attribute
            && entry.Value == violation.Value;

        // A value is raw when it is a literal number, weight, or color that a token or a component should hold.
        private static bool IsRaw(string attribute, string value)
        {
            value = value.Trim();
            if (value.StartsWith('{'))
            {
                return false;
            }

            if (ColorAttributes.Contains(attribute))
            {
                return !value.Equals("Transparent", StringComparison.Ordinal);
            }

            if (!SizeAttributes.Contains(attribute))
            {
                return false;
            }

            return !(value is "Auto" or "*" or "NaN" || Zero().IsMatch(value) || Star().IsMatch(value));
        }

        private static List<Violation> Scan(IEnumerable<string> files) =>
            files.SelectMany(path => Scan(XDocument.Load(path, LoadOptions.SetLineInfo), Relative(path))).ToList();

        private static List<Violation> Scan(XDocument document, string file)
        {
            var found = new List<Violation>();
            foreach (XElement element in document.Descendants())
            {
                int line = ((System.Xml.IXmlLineInfo)element).LineNumber;
                if (element.Name.LocalName == "Setter")
                {
                    string? property = (string?)element.Attribute("Property");
                    string? value = (string?)element.Attribute("Value");
                    if (property is not null && value is not null && IsRaw(property.Split('.')[^1], value))
                    {
                        found.Add(new Violation(file, line, property, value));
                    }

                    continue;
                }

                if (TokenTypes.Contains(element.Name.LocalName) && !element.HasElements)
                {
                    string value = element.Value.Trim().Length > 0 ? element.Value.Trim() : (string?)element.Attribute("Color") ?? string.Empty;
                    if (value.Length > 0 && !value.StartsWith('{'))
                    {
                        found.Add(new Violation(file, line, element.Name.LocalName, value));
                        continue;
                    }
                }

                foreach (XAttribute attribute in element.Attributes())
                {
                    // Namespace declarations, design-time values, and attached properties are not style values.
                    if (attribute.IsNamespaceDeclaration || attribute.Name.Namespace != XNamespace.None || attribute.Name.LocalName.Contains('.'))
                    {
                        continue;
                    }

                    if (IsRaw(attribute.Name.LocalName, attribute.Value))
                    {
                        found.Add(new Violation(file, ((System.Xml.IXmlLineInfo)attribute).LineNumber, attribute.Name.LocalName, attribute.Value));
                    }
                }
            }

            return found;
        }

        private static List<Violation> CodeViolations() =>
            CodeFiles().SelectMany(path => ScanCode(File.ReadAllText(path), Relative(path))).ToList();

        // Numbers passed to new Thickness( or new CornerRadius(, assigned to a size property, or used as the default of a
        // dependency property. Zero is fine.
        private static List<Violation> ScanCode(string code, string file)
        {
            var found = new List<Violation>();
            string[] lines = code.ReplaceLineEndings("\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Match match in Constructor().Matches(lines[i]))
                {
                    if (match.Groups["args"].Value.Split(',').Any(a => IsNonZeroNumber(a)))
                    {
                        found.Add(new Violation(file, i + 1, match.Groups["name"].Value, match.Groups["args"].Value));
                    }
                }

                foreach (Regex rule in new[] { Assignment(), Metadata() })
                {
                    foreach (Match match in rule.Matches(lines[i]))
                    {
                        if (IsNonZeroNumber(match.Groups["value"].Value))
                        {
                            found.Add(new Violation(file, i + 1, match.Groups["name"].Value, match.Groups["value"].Value));
                        }
                    }
                }
            }

            return found;
        }

        private static bool IsNonZeroNumber(string text) =>
            double.TryParse(text.Trim().TrimEnd('d', 'D', 'f', 'F', 'm', 'M'), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && number != 0;

        private static string Relative(string path) => Path.GetRelativePath(RepoPaths.App(), path).Replace(Path.DirectorySeparatorChar, '/');

        private static IEnumerable<string> ScreenFiles()
        {
            string root = RepoPaths.App();
            return Directory.EnumerateFiles(Path.Combine(root, "Views"), "*.xaml", SearchOption.AllDirectories)
                .Concat(Directory.EnumerateFiles(Path.Combine(root, "Dialogs"), "*.xaml"))
                .Append(Path.Combine(root, "MainWindow.xaml"))
                .Order(StringComparer.Ordinal);
        }

        private static IEnumerable<string> ComponentFiles()
        {
            string root = RepoPaths.App();
            return Directory.EnumerateFiles(Path.Combine(root, "Resources"), "*.xaml")
                .Concat(Directory.EnumerateFiles(Path.Combine(root, "Controls"), "*.xaml"))
                .Where(path => !TokenFiles.Contains(Relative(path)) && !ArtFiles.Contains(Relative(path)))
                .Order(StringComparer.Ordinal);
        }

        private static IEnumerable<string> CodeFiles() =>
            Directory.EnumerateFiles(Path.Combine(RepoPaths.App(), "Controls"), "*.cs")
                .Where(path => !ArtFiles.Contains(Relative(path)))
                .Order(StringComparer.Ordinal);

        private static List<AllowedValue> Allowlist()
        {
            var entries = new List<AllowedValue>();
            foreach (string line in File.ReadAllLines(RepoPaths.TestSource("Theme/StyleSystemAllowlist.txt")))
            {
                if (line.Length == 0 || line.TrimStart().StartsWith('#'))
                {
                    continue;
                }

                string[] parts = line.Split('|', 4, StringSplitOptions.TrimEntries);
                Assert.True(parts.Length == 4, "UX-S-014: an allowlist line is \"file | attribute | value | reason\": " + line);
                entries.Add(new AllowedValue(parts[0], parts[1], parts[2], parts[3]));
            }

            return entries;
        }

        [GeneratedRegex(@"^[0,.\s]+$")]
        private static partial Regex Zero();

        [GeneratedRegex(@"^\d*\.?\d*\*$")]
        private static partial Regex Star();

        [GeneratedRegex(@"new (?<name>Thickness|CornerRadius)\((?<args>[^()]*)\)")]
        private static partial Regex Constructor();

        // "double Height = 0;" declares a local, so a type name before the property rules it out.
        [GeneratedRegex(@"(?<!(double|int|var)\s)\b(?<name>FontSize|Width|Height|MinWidth|MinHeight|Margin|Padding)\s*=\s*(?<value>-?[\d.]+[dDfFmM]?)\b")]
        private static partial Regex Assignment();

        [GeneratedRegex(@"(?<name>Metadata)\((?<value>-?[\d.]+[dDfFmM]?)\b")]
        private static partial Regex Metadata();
    }
}
