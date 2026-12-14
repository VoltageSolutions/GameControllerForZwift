using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Localization;

namespace GameControllerForZwift.UI.WPF.ViewModels
{
    /// <summary>
    /// Names an input the way the controller in hand prints it: Cross on a PlayStation controller, ZL on a Switch
    /// controller, A on an Xbox or unknown one (SCR-BTN-049 to SCR-BTN-053). This is the one place where a name is looked up.
    /// </summary>
    public static class ControllerButtonNames
    {
        private sealed record NameKeys(string ShortKey, string FullKey);

        private static readonly Dictionary<ControllerInput, NameKeys> PlayStationKeys = new()
        {
            [ControllerInput.A] = new("ButtonsInputAChip_PlayStation", "ButtonsInputAName_PlayStation"),
            [ControllerInput.B] = new("ButtonsInputBChip_PlayStation", "ButtonsInputBName_PlayStation"),
            [ControllerInput.X] = new("ButtonsInputXChip_PlayStation", "ButtonsInputXName_PlayStation"),
            [ControllerInput.Y] = new("ButtonsInputYChip_PlayStation", "ButtonsInputYName_PlayStation"),
            [ControllerInput.Menu] = new("ButtonsInputMenuChip_PlayStation", "ButtonsInputMenuName_PlayStation"),
            [ControllerInput.View] = new("ButtonsInputViewChip_PlayStation", "ButtonsInputViewName_PlayStation"),
            [ControllerInput.LeftBumper] = new("ButtonsInputLeftBumperChip_PlayStation", "ButtonsInputLeftBumperName_PlayStation"),
            [ControllerInput.RightBumper] = new("ButtonsInputRightBumperChip_PlayStation", "ButtonsInputRightBumperName_PlayStation"),
            [ControllerInput.LeftTrigger] = new("ButtonsInputLeftTriggerChip_PlayStation", "ButtonsInputLeftTriggerName_PlayStation"),
            [ControllerInput.RightTrigger] = new("ButtonsInputRightTriggerChip_PlayStation", "ButtonsInputRightTriggerName_PlayStation"),
            [ControllerInput.LeftThumbstickClick] = new("ButtonsInputLeftThumbstickClickChip_PlayStation", "ButtonsInputLeftThumbstickClickName_PlayStation"),
            [ControllerInput.RightThumbstickClick] = new("ButtonsInputRightThumbstickClickChip_PlayStation", "ButtonsInputRightThumbstickClickName_PlayStation"),
        };

        private static readonly Dictionary<ControllerInput, NameKeys> DualSenseKeys = new()
        {
            [ControllerInput.View] = new("ButtonsInputViewChip_DualSense", "ButtonsInputViewName_DualSense"),
        };

        private static readonly Dictionary<ControllerInput, NameKeys> SwitchKeys = new()
        {
            [ControllerInput.A] = new("ButtonsInputAChip_Switch", "ButtonsInputAName_Switch"),
            [ControllerInput.B] = new("ButtonsInputBChip_Switch", "ButtonsInputBName_Switch"),
            [ControllerInput.X] = new("ButtonsInputXChip_Switch", "ButtonsInputXName_Switch"),
            [ControllerInput.Y] = new("ButtonsInputYChip_Switch", "ButtonsInputYName_Switch"),
            [ControllerInput.Menu] = new("ButtonsInputMenuChip_Switch", "ButtonsInputMenuName_Switch"),
            [ControllerInput.View] = new("ButtonsInputViewChip_Switch", "ButtonsInputViewName_Switch"),
            [ControllerInput.LeftBumper] = new("ButtonsInputLeftBumperChip_Switch", "ButtonsInputLeftBumperName_Switch"),
            [ControllerInput.RightBumper] = new("ButtonsInputRightBumperChip_Switch", "ButtonsInputRightBumperName_Switch"),
            [ControllerInput.LeftTrigger] = new("ButtonsInputLeftTriggerChip_Switch", "ButtonsInputLeftTriggerName_Switch"),
            [ControllerInput.RightTrigger] = new("ButtonsInputRightTriggerChip_Switch", "ButtonsInputRightTriggerName_Switch"),
            [ControllerInput.LeftThumbstickClick] = new("ButtonsInputLeftThumbstickClickChip_Switch", "ButtonsInputLeftThumbstickClickName_Switch"),
            [ControllerInput.RightThumbstickClick] = new("ButtonsInputRightThumbstickClickChip_Switch", "ButtonsInputRightThumbstickClickName_Switch"),
        };

        /// <summary>The short name for a chip, for example ✕, L1, or RB (SCR-BTN-050).</summary>
        /// <param name="kind">The kind of the controller in hand.</param>
        /// <param name="input">The input.</param>
        public static string ShortName(ControllerKind kind, ControllerInput input) =>
            Localizer.Get(KeysFor(kind, input)?.ShortKey ?? ButtonsCatalog.Input(input).ChipKey);

        /// <summary>The full name for a sentence, for example "Cross button" or "Left bumper" (SCR-BTN-051).</summary>
        /// <param name="kind">The kind of the controller in hand.</param>
        /// <param name="input">The input.</param>
        public static string FullName(ControllerKind kind, ControllerInput input) =>
            Localizer.Get(KeysFor(kind, input)?.FullKey ?? ButtonsCatalog.Input(input).NameKey);

        /// <summary>
        /// The keys of a family's name for an input, or null when the input is named the same everywhere or the controller
        /// uses the Xbox names, which are the catalog's own keys (SCR-BTN-052).
        /// </summary>
        private static NameKeys? KeysFor(ControllerKind kind, ControllerInput input)
        {
            Dictionary<ControllerInput, NameKeys>? family = kind switch
            {
                ControllerKind.PlayStationDualShock4 => PlayStationKeys,
                ControllerKind.PlayStationDualSense => DualSenseKeys.ContainsKey(input) ? DualSenseKeys : PlayStationKeys,
                ControllerKind.SwitchPro or ControllerKind.JoyConLeft or ControllerKind.JoyConRight or ControllerKind.JoyConPair => SwitchKeys,
                _ => null,
            };
            return family is not null && family.TryGetValue(input, out NameKeys? keys) ? keys : null;
        }
    }
}
