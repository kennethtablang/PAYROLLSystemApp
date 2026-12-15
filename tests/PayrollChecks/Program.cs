// Regression checks for the payroll app. See README.md.
//
//   PayrollChecks            run every check against throwaway databases
//   PayrollChecks seed DIR   make DIR\payroll.db3 with two employees, for trying
//                            the screens with PAYROLL_TEST_DATA=DIR
//
// The live database is never opened: the app's test-data mode (AppPaths) is
// switched on before any app code runs, and the checks stop if it did not take.
using System.Reflection;
using System.Runtime.Loader;
using PayrollChecks;

var appBin = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
    .First(a => a.Key == "AppBin").Value!;

AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = Path.Combine(appBin, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};

if (args is ["seed", var folder])
{
    folder = Path.GetFullPath(folder);
    Environment.SetEnvironmentVariable("PAYROLL_TEST_DATA", folder);
    return await Seed.RunAsync(folder);
}

var root = Path.Combine(Path.GetTempPath(), $"PayrollChecks-{Guid.NewGuid():N}");
Environment.SetEnvironmentVariable("PAYROLL_TEST_DATA", root);

if (!Safety.TestDataIsOn(root))
{
    Console.Error.WriteLine(
        "Stopped before touching anything: the app's test-data mode is not on. " +
        "Run these checks against a Debug build of the app.");
    return 2;
}

try
{
    await TransactionChecks.RunAsync(root);
    var flowDatabase = await PayrollFlowChecks.RunAsync(root);
    await BackupRecoveryChecks.RunAsync(root, flowDatabase);
    await PolicyChoiceChecks.RunAsync(root);
    await StatutoryChecks.RunAsync(root);
    await LeaveAndRunTypeChecks.RunAsync(root);
    await LegacyScreenChecks.RunAsync(root);
    ManualChecks.Run(appBin);
}
catch (Exception ex)
{
    Check.Crashed(ex);
}
finally
{
    Safety.TryDeleteFolder(root);
}

return Check.Summary();

namespace PayrollChecks
{
    /// <summary>Kept apart from the top-level code so no app type is touched before the variable is set.</summary>
    internal static class Safety
    {
        public static bool TestDataIsOn(string root) =>
            PAYROLLSystemApp.Services.AppPaths.IsTestData &&
            string.Equals(PAYROLLSystemApp.Services.AppPaths.DataDirectory, Path.GetFullPath(root),
                StringComparison.OrdinalIgnoreCase);

        public static void TryDeleteFolder(string folder)
        {
            try
            {
                // Pooled handles keep the files open, and Windows will not delete an open file.
                SQLite.SQLiteAsyncConnection.ResetPool();
                if (Directory.Exists(folder))
                    Directory.Delete(folder, recursive: true);
            }
            catch (IOException ex)
            {
                Console.WriteLine($"(could not remove {folder}: {ex.Message})");
            }
        }
    }
}
