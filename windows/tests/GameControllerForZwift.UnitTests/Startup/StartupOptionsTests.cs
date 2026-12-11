using GameControllerForZwift.UI.WPF.Startup;

namespace GameControllerForZwift.UnitTests.Startup
{
    public class StartupOptionsTests
    {
        [Theory]
        [InlineData("--minimized")]
        [InlineData("--MINIMIZED")]
        [InlineData(" --minimized ")]
        public void INST040_MinimizedSwitch_StartsMinimized(string arg)
        {
            Assert.True(StartupOptions.Parse([arg]).StartMinimized);
        }

        [Fact]
        public void INST040_NoArguments_OpensNormally()
        {
            Assert.False(StartupOptions.Parse([]).StartMinimized);
            Assert.False(StartupOptions.Parse(null).StartMinimized);
        }

        [Fact]
        public void INST040_UnknownArguments_AreIgnored()
        {
            Assert.False(StartupOptions.Parse(["--other", "minimized", "-minimized"]).StartMinimized);
            Assert.True(StartupOptions.Parse(["--other", "--minimized"]).StartMinimized);
        }

        [Fact]
        public void INST018_RunValueSwitch_IsTheOneTheAppReads()
        {
            // The installer writes this switch after the quoted path (windows/installer/GameControllerForZwift.iss).
            Assert.Equal("--minimized", StartupOptions.MinimizedSwitch);
        }
    }
}
