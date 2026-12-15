namespace GameControllerForZwift.Core.Configurations
{
    /// <summary>
    /// Where the app keeps per-user data.
    /// </summary>
    public static class AppDataPaths
    {
        /// <summary>
        /// Gets the app data folder: %LOCALAPPDATA%\GameControllerForZwift.
        /// </summary>
        public static string AppDataFolder =>
            Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameControllerForZwift");

        /// <summary>
        /// Gets the config folder: %LOCALAPPDATA%\GameControllerForZwift\Profiles.
        /// </summary>
        public static string ConfigurationsFolder => Path.Join(AppDataFolder, "Profiles");

        /// <summary>
        /// Gets the settings file: %LOCALAPPDATA%\GameControllerForZwift\settings.json.
        /// </summary>
        public static string SettingsFile => Path.Join(AppDataFolder, "settings.json");

        /// <summary>
        /// Gets the log folder: %LOCALAPPDATA%\GameControllerForZwift\logs. It is outside the program folder, so an
        /// installed copy keeps its logs apart from the files the installer put there (INST-011).
        /// </summary>
        public static string LogsFolder => Path.Join(AppDataFolder, "logs");
    }
}
