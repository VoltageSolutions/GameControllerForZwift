using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Localization;
using GameControllerForZwift.UI.WPF.ViewModels;

namespace GameControllerForZwift.UI.WPF.Tests.ViewModels
{
    /// <summary>The names an input gets in each controller family (SCR-BTN-049 to SCR-BTN-053).</summary>
    public sealed class ControllerButtonNamesTests
    {
        [Fact]
        public void SCRBTN049_EveryKindGivesEveryInputAShortAndAFullName()
        {
            foreach (ControllerKind kind in Enum.GetValues<ControllerKind>())
            {
                foreach (ButtonsInputInfo info in ButtonsCatalog.Inputs)
                {
                    string shortName = ControllerButtonNames.ShortName(kind, info.Input);
                    string fullName = ControllerButtonNames.FullName(kind, info.Input);

                    Assert.False(string.IsNullOrWhiteSpace(shortName), $"{kind} {info.Input} short");
                    Assert.False(string.IsNullOrWhiteSpace(fullName), $"{kind} {info.Input} full");
                    Assert.False(shortName.StartsWith(Localizer.MissingPrefix, StringComparison.Ordinal), $"{kind} {info.Input} short is missing");
                    Assert.False(fullName.StartsWith(Localizer.MissingPrefix, StringComparison.Ordinal), $"{kind} {info.Input} full is missing");
                }
            }
        }

        [Theory]
        [InlineData(ControllerKind.Xbox, ControllerInput.A, "A", "A button")]
        [InlineData(ControllerKind.Xbox, ControllerInput.RightBumper, "RB", "Right bumper")]
        [InlineData(ControllerKind.PlayStationDualShock4, ControllerInput.A, "\u2715", "Cross button")]
        [InlineData(ControllerKind.PlayStationDualShock4, ControllerInput.B, "\u25CB", "Circle button")]
        [InlineData(ControllerKind.PlayStationDualShock4, ControllerInput.X, "\u25A1", "Square button")]
        [InlineData(ControllerKind.PlayStationDualShock4, ControllerInput.Y, "\u25B3", "Triangle button")]
        [InlineData(ControllerKind.PlayStationDualShock4, ControllerInput.View, "Share", "Share button")]
        [InlineData(ControllerKind.PlayStationDualSense, ControllerInput.View, "Create", "Create button")]
        [InlineData(ControllerKind.PlayStationDualSense, ControllerInput.Menu, "Options", "Options button")]
        [InlineData(ControllerKind.PlayStationDualSense, ControllerInput.LeftBumper, "L1", "L1 button")]
        [InlineData(ControllerKind.PlayStationDualSense, ControllerInput.RightTrigger, "R2", "R2 button")]
        [InlineData(ControllerKind.PlayStationDualSense, ControllerInput.LeftThumbstickClick, "L3", "L3 button")]
        [InlineData(ControllerKind.SwitchPro, ControllerInput.A, "A", "A button")]
        [InlineData(ControllerKind.SwitchPro, ControllerInput.Menu, "Plus", "Plus button")]
        [InlineData(ControllerKind.SwitchPro, ControllerInput.View, "Minus", "Minus button")]
        [InlineData(ControllerKind.SwitchPro, ControllerInput.RightBumper, "R", "R button")]
        [InlineData(ControllerKind.SwitchPro, ControllerInput.LeftTrigger, "ZL", "ZL button")]
        [InlineData(ControllerKind.SwitchPro, ControllerInput.RightThumbstickClick, "Right stick", "Right stick click")]
        [InlineData(ControllerKind.JoyConLeft, ControllerInput.LeftTrigger, "ZL", "ZL button")]
        [InlineData(ControllerKind.PlayStationDualSense, ControllerInput.DPadUp, "D-pad \u2191", "D-pad up")]
        public void SCRBTN050_SCRBTN051_SCRBTN053_NamesFollowTheFamily(ControllerKind kind, ControllerInput input, string expectedShort, string expectedFull)
        {
            Assert.Equal(expectedShort, ControllerButtonNames.ShortName(kind, input));
            Assert.Equal(expectedFull, ControllerButtonNames.FullName(kind, input));
        }

        [Fact]
        public void SCRBTN052_AGenericControllerUsesTheXboxNames()
        {
            foreach (ButtonsInputInfo info in ButtonsCatalog.Inputs)
            {
                Assert.Equal(ControllerButtonNames.ShortName(ControllerKind.Xbox, info.Input), ControllerButtonNames.ShortName(ControllerKind.Generic, info.Input));
                Assert.Equal(ControllerButtonNames.FullName(ControllerKind.Xbox, info.Input), ControllerButtonNames.FullName(ControllerKind.Generic, info.Input));
            }
        }

        [Fact]
        public void SCRBTN052_TheJoyConKindsUseTheSwitchNames()
        {
            foreach (ControllerKind kind in new[] { ControllerKind.JoyConLeft, ControllerKind.JoyConRight, ControllerKind.JoyConPair })
            {
                foreach (ButtonsInputInfo info in ButtonsCatalog.Inputs)
                {
                    Assert.Equal(ControllerButtonNames.ShortName(ControllerKind.SwitchPro, info.Input), ControllerButtonNames.ShortName(kind, info.Input));
                }
            }
        }
    }
}
