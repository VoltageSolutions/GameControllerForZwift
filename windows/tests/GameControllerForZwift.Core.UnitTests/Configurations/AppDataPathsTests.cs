using GameControllerForZwift.Core.Configurations;

namespace GameControllerForZwift.Core.Tests.Configurations
{
    public sealed class AppDataPathsTests
    {
        [Fact]
        public void INST011_LogsFolder_IsInTheAppDataFolder()
        {
            Assert.Equal(Path.Join(AppDataPaths.AppDataFolder, "logs"), AppDataPaths.LogsFolder);
        }

        [Fact]
        public void SCRSET002_SettingsAndMappings_AreInTheAppDataFolder()
        {
            Assert.Equal(Path.Join(AppDataPaths.AppDataFolder, "settings.json"), AppDataPaths.SettingsFile);
            Assert.Equal(Path.Join(AppDataPaths.AppDataFolder, "Profiles"), AppDataPaths.ConfigurationsFolder);
        }

        [Fact]
        public void AppDataFolder_IsUnderLocalAppData()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            Assert.Equal(Path.Join(local, "GameControllerForZwift"), AppDataPaths.AppDataFolder);
        }
    }
}
