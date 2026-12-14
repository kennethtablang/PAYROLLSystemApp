using PAYROLLSystemApp.Data;
using PAYROLLSystemApp.Security;
using PAYROLLSystemApp.Services;

namespace PayrollChecks;

/// <summary>Prints PASS/FAIL lines and counts them.</summary>
internal static class Check
{
    private static int _passed;
    private static int _failed;

    public static void Section(string title) => Console.WriteLine($"\n== {title}");

    public static void That(string name, bool ok, string detail = "")
    {
        if (ok) _passed++; else _failed++;
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}{(detail.Length > 0 ? "  -- " + detail : "")}");
    }

    public static void Crashed(Exception ex)
    {
        _failed++;
        Console.WriteLine($"FAIL  the checks stopped on an error:\n{ex}");
    }

    public static int Summary()
    {
        Console.WriteLine($"\n{_passed} passed, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }
}

/// <summary>The app's services, built by hand the way MauiProgram wires them.</summary>
internal sealed class App
{
    public App(string databasePath)
    {
        Database = new PayrollDatabase(new PasswordHasher(), databasePath);
        Audit = new AuditService(Database);
        Organization = new OrganizationService(Database, Audit);
        Holidays = new HolidayService(Database, Audit);
        Attendance = new AttendanceService(Database, Organization, Holidays, Audit);
        Config = new PayrollConfigService(Database, Audit);
        Statutory = new StatutoryTableService(Database, Audit);
        Employees = new EmployeeService(Database, Audit);
        Detachments = new DetachmentService(Database, Audit);
        Timesheets = new TimesheetService(Database, Detachments, Audit);
        Leave = new LeaveService(Database, Attendance, Audit);
        Runs = new PayrollRunService(Database, Config, Statutory, Organization, Employees, Detachments,
            Attendance, Timesheets, Leave, Audit);
        Data = new DataManagementService(Database, new SessionService(Audit), Audit);
    }

    /// <summary>A brand-new database file: anything already at the path is removed first.</summary>
    public static App Fresh(string databasePath)
    {
        // File.Delete ignores a missing file but not a missing folder, so make the folder first.
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

        foreach (var suffix in new[] { "", "-journal", "-wal", "-shm" })
            File.Delete(databasePath + suffix);
        return new App(databasePath);
    }

    public PayrollDatabase Database { get; }
    public AuditService Audit { get; }
    public OrganizationService Organization { get; }
    public HolidayService Holidays { get; }
    public AttendanceService Attendance { get; }
    public PayrollConfigService Config { get; }
    public StatutoryTableService Statutory { get; }
    public EmployeeService Employees { get; }
    public DetachmentService Detachments { get; }
    public TimesheetService Timesheets { get; }
    public LeaveService Leave { get; }
    public PayrollRunService Runs { get; }
    public DataManagementService Data { get; }
}
