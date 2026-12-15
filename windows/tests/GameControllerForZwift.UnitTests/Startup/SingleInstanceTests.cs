using GameControllerForZwift.UI.WPF.Startup;

namespace GameControllerForZwift.UnitTests.Startup
{
    // Each test uses a name of its own, so tests never meet the running app or each other.
    public class SingleInstanceTests
    {
        private static string UniqueName() => "GameControllerForZwift-test-" + Guid.NewGuid().ToString("N");

        [Fact]
        public void INST041_FirstClaim_Succeeds()
        {
            using var first = SingleInstance.TryClaim(UniqueName());

            Assert.NotNull(first);
        }

        [Fact]
        public void INST041_SecondClaim_FailsWhileTheFirstIsHeld()
        {
            string name = UniqueName();
            using var first = SingleInstance.TryClaim(name);

            var second = SingleInstance.TryClaim(name);

            Assert.NotNull(first);
            Assert.Null(second);
        }

        [Fact]
        public void INST041_SecondClaim_AsksTheFirstToShowItsWindow()
        {
            string name = UniqueName();
            using var first = SingleInstance.TryClaim(name);
            using var activated = new ManualResetEventSlim();
            first!.ListenForActivation(activated.Set);

            Assert.Null(SingleInstance.TryClaim(name));

            Assert.True(activated.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        }

        [Fact]
        public void INST041_EveryLaterStart_AsksAgain()
        {
            string name = UniqueName();
            using var first = SingleInstance.TryClaim(name);
            int count = 0;
            using var twice = new CountdownEvent(2);
            first!.ListenForActivation(() =>
            {
                Interlocked.Increment(ref count);
                twice.Signal();
            });

            Assert.Null(SingleInstance.TryClaim(name));
            // An auto-reset event lets the listener run before the next start sets it again.
            SpinWait.SpinUntil(() => Volatile.Read(ref count) == 1, TimeSpan.FromSeconds(5));
            Assert.Null(SingleInstance.TryClaim(name));

            Assert.True(twice.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        }

        [Fact]
        public void INST041_AfterDispose_TheNameCanBeClaimedAgain()
        {
            string name = UniqueName();
            var first = SingleInstance.TryClaim(name);
            first!.Dispose();

            using var next = SingleInstance.TryClaim(name);

            Assert.NotNull(next);
        }

        [Fact]
        public void INST041_DisposeTwice_DoesNothingMore()
        {
            var first = SingleInstance.TryClaim(UniqueName());
            first!.Dispose();

            first.Dispose();
        }

        [Fact]
        public void INST041_ListenTwice_Throws()
        {
            using var first = SingleInstance.TryClaim(UniqueName());
            first!.ListenForActivation(() => { });

            Assert.Throws<InvalidOperationException>(() => first.ListenForActivation(() => { }));
        }

        [Fact]
        public void INST041_ListenAfterDispose_Throws()
        {
            var first = SingleInstance.TryClaim(UniqueName());
            first!.Dispose();

            Assert.Throws<ObjectDisposedException>(() => first.ListenForActivation(() => { }));
        }

        [Fact]
        public void INST041_NameForCurrentUser_HoldsTheUser()
        {
            string name = SingleInstance.NameForCurrentUser();

            Assert.StartsWith("GameControllerForZwift-", name, StringComparison.Ordinal);
            Assert.DoesNotContain("\\", name, StringComparison.Ordinal);
            Assert.Equal(name, SingleInstance.NameForCurrentUser());
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void TryClaim_EmptyName_Throws(string name)
        {
            Assert.ThrowsAny<ArgumentException>(() => SingleInstance.TryClaim(name));
        }
    }
}
