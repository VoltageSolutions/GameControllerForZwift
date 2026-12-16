using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace GameControllerForZwift.WPF.Logging;

/// <summary>Logs the facts a bug report needs at the start of each run (LOG-040).</summary>
public static partial class StartupLog
{
    /// <summary>Logs the app version, the Windows version, and the .NET runtime.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="version">The app version.</param>
    /// <param name="detailed">Whether Detailed logs is on.</param>
    public static void Write(ILogger logger, string version, bool detailed)
    {
        ArgumentNullException.ThrowIfNull(logger);
        Started(logger, version, RuntimeInformation.OSDescription, RuntimeInformation.FrameworkDescription, detailed);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Game Controller for Zwift {Version} started. Windows: {Os}. Runtime: {Runtime}. Detailed logs: {Detailed}.")]
    private static partial void Started(ILogger logger, string version, string os, string runtime, bool detailed);
}
