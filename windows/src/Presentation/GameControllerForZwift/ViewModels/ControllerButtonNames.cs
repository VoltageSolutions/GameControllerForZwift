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
        /// <summary>The inputs whose name depends on the controller's family. Every other input is named the same everywhere.</summary>
        private static readonly HashSet<ControllerInput> FamilyInputs =
        [
            ControllerInput.A,
            ControllerInput.B,
            ControllerInput.X,
            ControllerInput.Y,
            ControllerInput.Menu,
            ControllerInput.View,
            ControllerInput.LeftBumper,
            ControllerInput.RightBumper,
            ControllerInput.LeftTrigger,
            ControllerInput.RightTrigger,
            ControllerInput.LeftThumbstickClick,
            ControllerInput.RightThumbstickClick,
        ];

        /// <summary>The short name for a chip, for example ✕, L1, or RB (SCR-BTN-050).</summary>
        /// <param name="kind">The kind of the controller in hand.</param>
        /// <param name="input">The input.</param>
        public static string ShortName(ControllerKind kind, ControllerInput input) =>
            Localizer.Get(KeyFor(kind, input, ButtonsCatalog.Input(input).ChipKey));

        /// <summary>The full name for a sentence, for example "Cross button" or "Left bumper" (SCR-BTN-051).</summary>
        /// <param name="kind">The kind of the controller in hand.</param>
        /// <param name="input">The input.</param>
        public static string FullName(ControllerKind kind, ControllerInput input) =>
            Localizer.Get(KeyFor(kind, input, ButtonsCatalog.Input(input).NameKey));

        /// <summary>The string key of a name. Xbox and unknown controllers use the catalog's own key (SCR-BTN-053).</summary>
        internal static string KeyFor(ControllerKind kind, ControllerInput input, string catalogKey)
        {
            string? family = Family(kind, input);
            return family is null || !FamilyInputs.Contains(input) ? catalogKey : catalogKey + "_" + family;
        }

        private static string? Family(ControllerKind kind, ControllerInput input) => kind switch
        {
            ControllerKind.PlayStationDualShock4 => "PlayStation",
            ControllerKind.PlayStationDualSense => input == ControllerInput.View ? "DualSense" : "PlayStation",
            ControllerKind.SwitchPro or ControllerKind.JoyConLeft or ControllerKind.JoyConRight or ControllerKind.JoyConPair => "Switch",
            _ => null,
        };
    }
}
