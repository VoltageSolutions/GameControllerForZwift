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
            EventWaitHandle? activate = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + name + "-activate");
            Mutex? mutex = null;
            try
            {
                mutex = new Mutex(initiallyOwned: true, @"Local\" + name, out bool createdNew);
                if (createdNew)
                {
                    var claim = new SingleInstance(mutex, activate);

                    // The claim owns both handles now, so the finally block leaves them open.
                    mutex = null;
                    activate = null;
                    return claim;
                }

                activate.Set();
                return null;
            }
            finally
            {
                // Closes the handles when this copy doesn't keep them, also when signaling or creating the mutex throws.
                mutex?.Dispose();
                activate?.Dispose();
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
