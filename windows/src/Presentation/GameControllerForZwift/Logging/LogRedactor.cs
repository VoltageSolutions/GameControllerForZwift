using System.Text.RegularExpressions;

namespace GameControllerForZwift.WPF.Logging;

/// <summary>
/// Masks private details in a log line before it is written: network addresses, MAC addresses, the user profile folder, and
/// the Windows user name (LOG-030, LOG-031).
/// </summary>
public sealed partial class LogRedactor
{
    private const string UserProfile = "%USERPROFILE%";
    private const int ShortestUserName = 3;

    private readonly string? _profile;
    private readonly string? _userName;

    /// <summary>Creates a redactor.</summary>
    /// <param name="userProfile">The user profile folder to replace, or null or empty for none.</param>
    /// <param name="userName">The Windows user name to mask, or null or empty for none.</param>
    public LogRedactor(string? userProfile, string? userName)
    {
        _profile = string.IsNullOrWhiteSpace(userProfile) ? null : userProfile.TrimEnd('\\', '/');
        _userName = string.IsNullOrWhiteSpace(userName) || userName.Length < ShortestUserName ? null : userName;
    }

    /// <summary>Gets a redactor for the signed-in user of this computer.</summary>
    public static LogRedactor ForCurrentUser { get; } = new(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.UserName);

    /// <summary>Masks the private details in <paramref name="text"/>.</summary>
    /// <param name="text">The text to mask.</param>
    /// <returns>The text with the private details replaced.</returns>
    public string Redact(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return text;
        }

        string result = text;
        if (_profile is not null)
        {
            result = result.Replace(_profile, UserProfile, StringComparison.OrdinalIgnoreCase);
            result = result.Replace(_profile.Replace('\\', '/'), UserProfile, StringComparison.OrdinalIgnoreCase);
        }

        result = ProfileFolderPattern().Replace(result, UserProfile);
        if (_userName is not null)
        {
            result = Regex.Replace(
                result, @"(?<![0-9A-Za-z])" + Regex.Escape(_userName) + @"(?![0-9A-Za-z])", "<user>",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        }

        result = Ipv6Pattern().Replace(result, "<ip>");
        result = Ipv4Pattern().Replace(result, "<ip>");
        return MacPattern().Replace(result, "<mac>");
    }

    [GeneratedRegex(@"[A-Za-z]:[\\/]Users[\\/][^\\/\s""'<>|]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ProfileFolderPattern();

    [GeneratedRegex(@"(?<![\d.])(?:(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)\.){3}(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(?![\d])", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Ipv4Pattern();

    [GeneratedRegex(@"(?<![0-9A-Fa-f])[0-9A-Fa-f]{2}(?:[:-][0-9A-Fa-f]{2}){5}(?![0-9A-Fa-f])", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex MacPattern();

    // Full form, then every compressed form with "::". A time such as 12:30:45 has neither, so it stays.
    [GeneratedRegex(
        @"(?<![0-9A-Za-z:])(?:(?:[0-9A-Fa-f]{1,4}:){7}[0-9A-Fa-f]{1,4}"
        + @"|(?:[0-9A-Fa-f]{1,4}:){1,7}:"
        + @"|(?:[0-9A-Fa-f]{1,4}:){1,6}:[0-9A-Fa-f]{1,4}"
        + @"|(?:[0-9A-Fa-f]{1,4}:){1,5}(?::[0-9A-Fa-f]{1,4}){1,2}"
        + @"|(?:[0-9A-Fa-f]{1,4}:){1,4}(?::[0-9A-Fa-f]{1,4}){1,3}"
        + @"|(?:[0-9A-Fa-f]{1,4}:){1,3}(?::[0-9A-Fa-f]{1,4}){1,4}"
        + @"|(?:[0-9A-Fa-f]{1,4}:){1,2}(?::[0-9A-Fa-f]{1,4}){1,5}"
        + @"|[0-9A-Fa-f]{1,4}:(?::[0-9A-Fa-f]{1,4}){1,6}"
        + @"|:(?::[0-9A-Fa-f]{1,4}){1,7})(?:%[0-9A-Za-z_.-]+)?(?![0-9A-Za-z:])",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Ipv6Pattern();
}
