using System.Security.Principal;

namespace GameControllerForZwift.UI.WPF.Startup
{
    /// <summary>
    /// Keeps one copy of the app running for each user in a Windows session (INST-041). The first copy owns a named
    /// mutex and waits on a named event. A later copy sets the event, so the first copy brings its window back, and
    /// then ends. Two copies would advertise two controllers to Zwift and listen on two ports.
    /// </summary>
    public sealed class SingleInstance : IDisposable
    {
        private readonly Mutex _mutex;
        private readonly EventWaitHandle _activate;
        private RegisteredWaitHandle? _registration;
        private bool _disposed;

        private SingleInstance(Mutex mutex, EventWaitHandle activate)
        {
            _mutex = mutex;
            _activate = activate;
        }

        // The event a later copy sets to ask the running copy to bring its window back.
        private static EventWaitHandle ActivateEvent(string name) =>
            new(false, EventResetMode.AutoReset, @"Local\" + name + "-activate");

        /// <summary>
        /// The name for this user: the app name and the user's SID. The names live in the session's Local\ namespace,
        /// so another user, or the same user in another session, runs a copy of their own.
        /// </summary>
        public static string NameForCurrentUser()
        {
            using var identity = WindowsIdentity.GetCurrent();
            return "GameControllerForZwift-" + (identity.User?.Value ?? identity.Name.Replace('\\', '-'));
        }

        /// <summary>
        /// Claims the name. Returns the claim when no other copy holds it. Otherwise asks the copy that holds it to
        /// bring its window back, and returns null: the caller then ends.
        /// </summary>
        public static SingleInstance? TryClaim(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            var mutex = new Mutex(initiallyOwned: true, @"Local\" + name, out bool createdNew);
            if (createdNew)
            {
                try
                {
                    return new SingleInstance(mutex, ActivateEvent(name));
                }
                catch
                {
                    // The claim never took the mutex over, so close it here.
                    mutex.Dispose();
                    throw;
                }
            }

            // Another copy holds the name: wake it, then close both handles, also when signaling throws.
            using (mutex)
            using (EventWaitHandle activate = ActivateEvent(name))
            {
                activate.Set();
            }

            return null;
        }
        }

        /// <summary>
        /// Calls <paramref name="onActivate"/> on a thread-pool thread each time a later copy starts. Call it once.
        /// </summary>
        public void ListenForActivation(Action onActivate)
        {
            ArgumentNullException.ThrowIfNull(onActivate);
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_registration is not null)
            {
                throw new InvalidOperationException("The app already listens for activation.");
            }

            _registration = ThreadPool.RegisterWaitForSingleObject(_activate, (_, _) => onActivate(), null, Timeout.Infinite, executeOnlyOnce: false);
        }

        /// <summary>Gives the name back, so the next copy that starts becomes the first.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _registration?.Unregister(null);
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Released from a thread that does not own it (the app is ending): Windows releases it with the process.
            }

            _mutex.Dispose();
            _activate.Dispose();
        }
    }
}
