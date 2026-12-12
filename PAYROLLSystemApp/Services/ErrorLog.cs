using System.Diagnostics;

namespace PAYROLLSystemApp.Services;

/// <summary>
/// Keeps a record, on the PC itself, of every error the app recovers from or
/// dies of.
///
/// <para>The client's PC is in Manila and the developer is not. Before this,
/// an error showed "Something went wrong" and its details went to the
/// debugger, which an installed copy does not have, so there was nothing to
/// ask for. The file is small, rolls over at 1 MB, and goes into every request
/// zip from Help &amp; Updates (<see cref="SupportRequestService"/>).</para>
///
/// <para>Static, not a service: it has to work before dependency injection
/// exists and while the app is going down.</para>
/// </summary>
public static class ErrorLog
{
    private const long MaxBytes = 1024 * 1024;

    private static readonly object Gate = new();

    public static string Folder => Path.Combine(FileSystem.AppDataDirectory, "Logs");

    public static string FilePath => Path.Combine(Folder, "errors.log");

    /// <summary>The file before the last roll-over, so a burst cannot erase the start of a problem.</summary>
    public static string PreviousFilePath => Path.Combine(Folder, "errors.old.log");

    public static void Write(string source, Exception exception) => Write(source, exception.ToString());

    public static void Write(string source, string detail)
    {
        Debug.WriteLine($"[{source}] {detail}");

        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);

                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > MaxBytes)
                    File.Move(FilePath, PreviousFilePath, overwrite: true);

                File.AppendAllText(FilePath,
                    $"=== {DateTime.Now:yyyy-MM-dd HH:mm:ss} | v{AppVersion.Display} | {source}{Environment.NewLine}" +
                    $"{detail}{Environment.NewLine}{Environment.NewLine}");
            }
        }
        catch
        {
            // Disk full, folder locked: the log must never become the crash.
        }
    }

    /// <summary>The log files that exist, newest first, for a request zip.</summary>
    public static IReadOnlyList<string> Files() =>
        new[] { FilePath, PreviousFilePath }.Where(File.Exists).ToList();
}
