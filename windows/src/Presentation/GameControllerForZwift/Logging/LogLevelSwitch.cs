using Microsoft.Extensions.Logging;

namespace GameControllerForZwift.WPF.Logging;

/// <summary>
/// Decides the lowest level each category logs. Information and above by default, plus Debug for the app's own categories
/// while <see cref="Detailed"/> is on (LOG-003, LOG-004). It can change while the app runs (LOG-005).
/// </summary>
public sealed class LogLevelSwitch
{
    /// <summary>The name that every app category is, or starts with followed by a dot.</summary>
    public const string AppCategory = "GameControllerForZwift";

    private volatile bool _detailed;

    /// <summary>Creates the switch.</summary>
    /// <param name="detailed">Whether Detailed logs starts on.</param>
    public LogLevelSwitch(bool detailed = false) => _detailed = detailed;

    /// <summary>Gets or sets a value indicating whether Detailed logs is on.</summary>
    public bool Detailed
    {
        get => _detailed;
        set => _detailed = value;
    }

    /// <summary>Returns whether a category is one of the app's own (LOG-004).</summary>
    /// <param name="category">The log category.</param>
    /// <returns>True for <c>GameControllerForZwift</c> and anything under it.</returns>
    public static bool IsAppCategory(string category)
    {
        ArgumentNullException.ThrowIfNull(category);
        return category.Equals(AppCategory, StringComparison.Ordinal)
            || category.StartsWith(AppCategory + ".", StringComparison.Ordinal);
    }

    /// <summary>Returns the lowest level a category logs right now.</summary>
    /// <param name="category">The log category.</param>
    /// <returns>Debug for an app category with Detailed logs on, otherwise Information.</returns>
    public LogLevel MinimumLevelFor(string category) => _detailed && IsAppCategory(category) ? LogLevel.Debug : LogLevel.Information;

    /// <summary>Returns whether an entry of a level in a category is logged right now.</summary>
    /// <param name="category">The log category.</param>
    /// <param name="level">The entry's level.</param>
    /// <returns>True if the entry is logged.</returns>
    public bool IsEnabled(string category, LogLevel level) => level != LogLevel.None && level >= MinimumLevelFor(category);
}
