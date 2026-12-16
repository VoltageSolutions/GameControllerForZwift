using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GameControllerForZwift.WPF.Logging;

/// <summary>What <see cref="AppLoggingExtensions.AddAppLogging"/> needs to configure logging.</summary>
/// <param name="LogsFolder">The folder that holds the daily log files (LOG-010).</param>
/// <param name="Levels">Decides the lowest level of each category (LOG-003, LOG-004).</param>
/// <param name="EventLogSource">The event source for the Windows Event Log (LOG-021).</param>
/// <param name="OpenEventLog">Opens the Event Log sink for a source, or returns null to skip it. Null means the system Event Log.</param>
/// <param name="Redactor">Masks private details, or null for the signed-in user (LOG-030).</param>
/// <param name="Time">The clock, or null for the system clock.</param>
public sealed record LoggingOptions(
    string LogsFolder,
    LogLevelSwitch Levels,
    string EventLogSource = SystemEventLogSink.DefaultSource,
    Func<string, IEventLogSink?>? OpenEventLog = null,
    LogRedactor? Redactor = null,
    TimeProvider? Time = null);

/// <summary>The one place that configures logging (LOG-001).</summary>
public static class AppLoggingExtensions
{
    /// <summary>
    /// Adds the file log and the Windows Event Log. Both use the full type name as the category (LOG-002).
    /// </summary>
    /// <param name="builder">The logging builder.</param>
    /// <param name="options">Where the files go and how levels are decided.</param>
    /// <returns>The same builder.</returns>
    public static ILoggingBuilder AddAppLogging(this ILoggingBuilder builder, LoggingOptions options)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        LogRedactor redactor = options.Redactor ?? LogRedactor.ForCurrentUser;
        Func<string, IEventLogSink?> openEventLog = options.OpenEventLog ?? SystemEventLogSink.TryOpen;

        builder.ClearProviders();

        // Debug is the lowest level any provider may want. Each provider then applies the real minimum itself.
        builder.SetMinimumLevel(LogLevel.Debug);
        builder.Services.AddSingleton(options.Levels);
        builder.Services.AddSingleton<ILoggerProvider>(_ =>
            new FileLoggerProvider(options.LogsFolder, options.Levels, redactor, options.Time));
        builder.Services.AddSingleton<ILoggerProvider>(_ =>
            new CustomMessageEventLogLoggerProvider(openEventLog(options.EventLogSource), redactor));
        return builder;
    }
}
