using GameControllerForZwift.WPF.Logging;

namespace GameControllerForZwift.UnitTests.Logging
{
    /// <summary>What a log line may hold (docs/spec/features/logging.md, LOG-030 and LOG-031).</summary>
    public sealed class LogRedactorTests
    {
        private static readonly LogRedactor Redactor = new(@"C:\Users\ericl", "ericl");

        [Theory]
        [InlineData("client 192.168.1.20 connected", "client <ip> connected")]
        [InlineData("to 10.0.0.1:21071 ok", "to <ip>:21071 ok")]
        [InlineData("two 8.8.8.8 and 255.255.255.255", "two <ip> and <ip>")]
        public void LOG030_IPv4AddressesAreMasked(string line, string expected) => Assert.Equal(expected, Redactor.Redact(line));

        [Theory]
        [InlineData("host 2001:0db8:85a3:0000:0000:8a2e:0370:7334 up", "host <ip> up")]
        [InlineData("host 2001:db8::1 up", "host <ip> up")]
        [InlineData("loopback ::1 up", "loopback <ip> up")]
        [InlineData("link fe80::1ff:fe23:4567:890a%12 up", "link <ip> up")]
        [InlineData("any fe80:: up", "any <ip> up")]
        public void LOG030_IPv6AddressesAreMasked(string line, string expected) => Assert.Equal(expected, Redactor.Redact(line));

        [Theory]
        [InlineData("pad AA:BB:CC:DD:EE:FF paired", "pad <mac> paired")]
        [InlineData("pad aa-bb-cc-dd-ee-ff paired", "pad <mac> paired")]
        public void LOG030_MacAddressesAreMasked(string line, string expected) => Assert.Equal(expected, Redactor.Redact(line));

        [Theory]
        [InlineData("at 12:30:45.123 on SDL 2.30.1 (abc123)")]
        [InlineData("Controller connected: Xbox Wireless Controller")]
        [InlineData("VID 045E, PID 02FD, port 21071")]
        [InlineData("Namespace::Type is fine")]
        public void LOG030_TimesVersionsAndNamesStay(string line) => Assert.Equal(line, Redactor.Redact(line));

        [Fact]
        public void LOG031_TheProfileFolderBecomesUserProfile()
        {
            Assert.Equal(@"Saved %USERPROFILE%\AppData\Local\X", Redactor.Redact(@"Saved C:\Users\ericl\AppData\Local\X"));
            Assert.Equal("Saved %USERPROFILE%/foo", Redactor.Redact("Saved c:/users/ERICL/foo"));
        }

        [Fact]
        public void LOG031_AnotherUsersProfileFolderBecomesUserProfileToo()
        {
            Assert.Equal(@"Read %USERPROFILE%\Documents\x.json", Redactor.Redact(@"Read D:\Users\someone.else\Documents\x.json"));
        }

        [Fact]
        public void LOG031_TheUserNameIsMasked()
        {
            Assert.Equal("user <user> signed in", Redactor.Redact("user ericl signed in"));
            Assert.Equal("ericlike stays", Redactor.Redact("ericlike stays"));
        }

        [Fact]
        public void LOG031_NoProfileOrNameMeansOnlyAddressesAreMasked()
        {
            var redactor = new LogRedactor(null, " ");

            Assert.Equal("a <ip> b", redactor.Redact("a 1.2.3.4 b"));
            Assert.Equal(string.Empty, redactor.Redact(string.Empty));
        }

        [Fact]
        public void LOG031_TheCurrentUserRedactorMasksTheRealProfileFolder()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            Assert.DoesNotContain(profile, LogRedactor.ForCurrentUser.Redact("file " + profile + @"\x.json"), StringComparison.OrdinalIgnoreCase);
        }
    }
}
