using System.IO;

namespace GameControllerForZwift.WPF.Logging;

/// <summary>Deletes old log files so the logs folder stays small (LOG-012, LOG-013).</summary>
public static class LogRetention
{
    /// <summary>How long a log file is kept, by its last write (LOG-012).</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(14);

    /// <summary>The most the logs folder may hold, in bytes (LOG-013).</summary>
    public const long MaxBytes = 20L * 1024 * 1024;

    /// <summary>
    /// Deletes the files that are older than <paramref name="maxAge"/>, then the oldest files first until the folder holds
    /// no more than <paramref name="maxBytes"/>. A file that cannot be deleted is left alone.
    /// </summary>
    /// <param name="directory">The logs folder. A folder that does not exist is ignored.</param>
    /// <param name="now">The current time.</param>
    /// <param name="maxAge">How long a file is kept.</param>
    /// <param name="maxBytes">The most the folder may hold.</param>
    /// <returns>How many files were deleted.</returns>
    public static int Apply(string directory, DateTimeOffset now, TimeSpan maxAge, long maxBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        int deleted = 0;
        try
        {
            var folder = new DirectoryInfo(directory);
            if (!folder.Exists)
            {
                return 0;
            }

            var files = folder.EnumerateFiles("*.log").OrderBy(f => f.LastWriteTimeUtc).ToList();
            DateTime oldest = now.UtcDateTime - maxAge;
            foreach (FileInfo file in files.Where(f => f.LastWriteTimeUtc < oldest).ToList())
            {
                if (TryDelete(file))
                {
                    deleted++;
                    files.Remove(file);
                }
            }

            long total = files.Sum(f => f.Length);
            foreach (FileInfo file in files)
            {
                if (total <= maxBytes)
                {
                    break;
                }

                long size = file.Length;
                if (TryDelete(file))
                {
                    deleted++;
                    total -= size;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // Cleaning up is best effort. A folder that cannot be read keeps its files.
        }

        return deleted;
    }

    private static bool TryDelete(FileInfo file)
    {
        try
        {
            file.Delete();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
