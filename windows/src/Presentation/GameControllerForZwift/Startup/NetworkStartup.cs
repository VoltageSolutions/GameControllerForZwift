using Microsoft.Extensions.Logging;

namespace GameControllerForZwift.UI.WPF.Startup
{
    /// <summary>
    /// Starts the network side (the Direct Connect server and mDNS advertising) once, in the background. At launch it
    /// runs when first run has finished. During first run it runs when the rider has read why Windows asks about the
    /// network (SCR-SETUP-038).
    /// </summary>
    public sealed partial class NetworkStartup
    {
        private readonly Func<Task> _start;
        private readonly ILogger<NetworkStartup> _logger;
        private Task<bool>? _task;

        public NetworkStartup(Func<Task> start, ILogger<NetworkStartup> logger)
        {
            ArgumentNullException.ThrowIfNull(start);
            ArgumentNullException.ThrowIfNull(logger);
            _start = start;
            _logger = logger;
        }

        /// <summary>True while a start is running or after one succeeded.</summary>
        public bool HasStarted => _task is { IsCompleted: false } or { IsCompletedSuccessfully: true, Result: true };

        /// <summary>The last start, or a finished task before one was asked for.</summary>
        public Task Completion => _task ?? Task.CompletedTask;

        /// <summary>Starts the network side. Calling it again does nothing, unless the last start failed.</summary>
        public void Start()
        {
            if (!HasStarted)
            {
                _task = Task.Run(RunAsync);
            }
        }

        private async Task<bool> RunAsync()
        {
            try
            {
                await _start().ConfigureAwait(false);
                return true;
            }
            catch (Exception ex)
            {
                LogStartFailed(ex);
                return false;
            }
        }

        [LoggerMessage(Level = LogLevel.Error, Message = "Failed to start the Zwift Ride output.")]
        private partial void LogStartFailed(Exception exception);
    }
}
