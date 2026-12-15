namespace GameControllerForZwift.UI.WPF.Startup
{
    /// <summary>What the command line asks of the app when it starts (docs/spec/features/installer.md).</summary>
    /// <param name="StartMinimized">True when the window opens minimized to the taskbar (INST-040).</param>
    public sealed record StartupOptions(bool StartMinimized)
    {
        /// <summary>The switch the startup entry passes, so the app starts out of the way at sign-in (INST-018).</summary>
        public const string MinimizedSwitch = "--minimized";

        /// <summary>Reads the command line. Arguments the app does not know are ignored.</summary>
        public static StartupOptions Parse(IEnumerable<string>? args)
        {
            bool minimized = args?.Any(a => string.Equals(a.Trim(), MinimizedSwitch, StringComparison.OrdinalIgnoreCase)) ?? false;
            return new StartupOptions(minimized);
        }
    }
}
