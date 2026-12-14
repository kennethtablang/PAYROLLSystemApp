namespace PAYROLLSystemApp.Services;

/// <summary>
/// Where the application keeps its own files: the database and the error log.
///
/// <para><b>Test data, Debug builds only.</b> When the environment variable
/// <c>PAYROLL_TEST_DATA</c> names a folder, a Debug build keeps its database,
/// log, backups and damaged files there instead, so a developer can try
/// something destructive (a damaged database, a restore) without going near
/// the real payroll. The check is compiled out of Release builds, so an
/// installed copy cannot be pointed elsewhere by an environment variable.
/// Per-PC preferences (theme, text size, start screen) are not redirected:
/// a test session that changes one changes it for the real app too.</para>
/// </summary>
public static class AppPaths
{
    public const string TestDataVariable = "PAYROLL_TEST_DATA";

    private static readonly string? TestRoot = ResolveTestRoot();

    /// <summary>True when a Debug build is running on test data.</summary>
    public static bool IsTestData => TestRoot is not null;

    /// <summary>The database and the error log live here.</summary>
    public static string DataDirectory => TestRoot ?? FileSystem.AppDataDirectory;

    /// <summary>Stands in for the Documents folder (backups, exports, damaged files) on test data.</summary>
    public static string? TestDocumentsFolder => TestRoot is null ? null : Path.Combine(TestRoot, "Documents");

    /// <summary>
    /// A folder under <c>Documents\Payroll MS</c>: backups, exports, archives.
    /// Documents rather than beside the database, because the application's
    /// data directory is what an uninstall removes. Where there is no Documents
    /// folder (Android, iOS) the data directory is the fallback. On test data,
    /// the test folder's own Documents.
    /// </summary>
    public static string DocumentsFolder(string name)
    {
        if (TestDocumentsFolder is { } test)
            return Path.Combine(test, "Payroll MS", name);

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        var root = string.IsNullOrWhiteSpace(documents) || !Directory.Exists(documents)
            ? FileSystem.AppDataDirectory
            : documents;

        return Path.Combine(root, "Payroll MS", name);
    }

    private static string? ResolveTestRoot()
    {
#if DEBUG
        var folder = Environment.GetEnvironmentVariable(TestDataVariable);

        if (!string.IsNullOrWhiteSpace(folder))
        {
            Directory.CreateDirectory(folder);
            return Path.GetFullPath(folder);
        }
#endif
        return null;
    }
}
