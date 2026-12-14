using System.Text;
using PAYROLLSystemApp.Models;
using PAYROLLSystemApp.Services;
using SQLite;

namespace PayrollChecks;

/// <summary>The SQL copy of a backup, and restoring at the sign-in screen when the database is damaged.</summary>
internal static class BackupRecoveryChecks
{
    public static async Task RunAsync(string root, string flowDatabase)
    {
        Check.Section("SQL copy of a backup");

        Check.That("backups go to the test folder, not Documents",
            DataManagementService.BackupFolder().StartsWith(root, StringComparison.OrdinalIgnoreCase),
            DataManagementService.BackupFolder());

        var work = Path.Combine(root, "sql");
        Directory.CreateDirectory(work);

        var sql = Path.Combine(work, "flow.sql");
        SqlDump.Write(flowDatabase, sql);
        var rebuilt = Path.Combine(work, "rebuilt.db3");
        SqlDump.Rebuild(sql, rebuilt);

        var original = Fingerprint(flowDatabase);
        var copy = Fingerprint(rebuilt);
        Check.That("same tables, indexes and columns", original.Schema == copy.Schema);
        Check.That("every row identical in every table", original.Data == copy.Data,
            $"{original.Data.Length} vs {copy.Data.Length} characters");
        Check.That("the rebuilt database passes integrity_check", Integrity(rebuilt) == "ok");
        Check.That("it holds the payslips", Count(rebuilt, "payslips") > 0 && Count(rebuilt, "payslip_lines") > 0);

        var text = File.ReadAllText(sql);
        Check.That("the copy is plain SQL text", text.Contains("CREATE TABLE") && text.Contains("INSERT INTO"));

        // Awkward values: quotes, a line break, ₱ and Ñ, SQL in a string, doubles, a blob, NULL.
        var odd = Path.Combine(work, "odd.db3");
        using (var c = new SQLiteConnection(odd))
        {
            c.Execute("CREATE TABLE t (id INTEGER PRIMARY KEY AUTOINCREMENT, s TEXT, r REAL, b BLOB, n TEXT)");
            c.Execute("INSERT INTO t (s, r, b, n) VALUES (?, ?, ?, NULL)",
                "O'Neil \"Ñoño\" ₱1,234\nline2; DROP TABLE t; --", 0.1 + 0.2, new byte[] { 0, 1, 255 });
            c.Execute("INSERT INTO t (s, r) VALUES ('x', 12345678.905)");
        }

        var oddSql = Path.Combine(work, "odd.sql");
        SqlDump.Write(odd, oddSql);
        var oddBack = Path.Combine(work, "odd-back.db3");
        SqlDump.Rebuild(oddSql, oddBack);

        Check.That("quotes, line breaks, ₱, Ñ, blobs and NULLs survive", Fingerprint(odd).Data == Fingerprint(oddBack).Data);
        Check.That("doubles survive to the last bit", Reals(odd).SequenceEqual(Reals(oddBack)));
        using (var c = new SQLiteConnection(oddBack))
            Check.That("the AUTOINCREMENT counter is kept",
                c.ExecuteScalar<int>("SELECT seq FROM sqlite_sequence WHERE name='t'") == 2);

        Check.Section("Restoring at the sign-in screen");

        var backups = DataManagementService.BackupFolder();
        Directory.CreateDirectory(backups);

        // A backup pair, the way CreateBackupAsync leaves one.
        var good = Path.Combine(backups, "payroll_2026-12-01_080000_manual.db3");
        File.Copy(flowDatabase, good);
        SqlDump.Write(good, Path.ChangeExtension(good, ".sql"));

        // One whose .db3 is damaged but whose SQL copy is sound.
        var halfBad = Path.Combine(backups, "payroll_2026-12-02_080000_auto.db3");
        File.Copy(flowDatabase, halfBad);
        SqlDump.Write(halfBad, Path.ChangeExtension(halfBad, ".sql"));
        Damage(halfBad);

        var live = Path.Combine(root, "live", "payroll.db3");
        Directory.CreateDirectory(Path.GetDirectoryName(live)!);
        File.Copy(flowDatabase, live);
        Damage(live);
        var damagedBytes = File.ReadAllBytes(live);

        var app = new App(live);

        var health = await app.Data.CheckDatabaseAsync();
        Check.That("a damaged database is detected", !health.IsHealthy, health.Problem);

        var listed = (await app.Data.GetBackupsAsync()).Single(b => b.FilePath == halfBad);
        Check.That("a backup with a damaged .db3 but a SQL copy is offered", !listed.IsReadable && listed.IsRestorable,
            listed.StatusDisplay);

        var recovered = await app.Data.RecoverAsync(halfBad);
        Check.That("recovery through the SQL copy succeeds", recovered.Succeeded, recovered.Message);
        Check.That("the database opens afterwards", (await app.Data.CheckDatabaseAsync()).IsHealthy);

        var c2 = await app.Database.GetConnectionAsync();
        Check.That("all the data is back",
            await c2.Table<Payslip>().CountAsync() == Count(flowDatabase, "payslips") &&
            await c2.Table<Employee>().CountAsync() == Count(flowDatabase, "employees"));

        var entry = await c2.Table<AuditEntry>().OrderByDescending(a => a.Id).FirstAsync();
        Check.That("the audit log names the sign-in screen and the SQL rebuild",
            entry.Actor == "sign-in screen" && entry.Details.Contains("rebuilt from its SQL copy"), entry.Details);

        var kept = Directory.GetFiles(DataManagementService.DamagedFolder(), "*.db3");
        Check.That("the damaged file is kept, byte for byte",
            kept.Length == 1 && File.ReadAllBytes(kept[0]).SequenceEqual(damagedBytes));

        var refused = await app.Data.RecoverAsync(good);
        Check.That("refused while the database opens normally", !refused.Succeeded, refused.Message);

        await app.Database.CloseAsync();
        Damage(live);

        var outside = await app.Data.RecoverAsync(flowDatabase);
        Check.That("refuses a file outside the backup folder", !outside.Succeeded, outside.Message);

        var usb = Path.Combine(root, "usb");
        Directory.CreateDirectory(usb);
        File.Copy(flowDatabase, Path.Combine(usb, "payroll_copy.db3"));

        var imported = await app.Data.ImportBackupAsync(Path.Combine(usb, "payroll_copy.db3"));
        Check.That("a backup from elsewhere is copied into the backup folder",
            imported.FilePath.StartsWith(backups, StringComparison.OrdinalIgnoreCase) && imported.IsReadable,
            imported.FileName);

        var fromUsb = await app.Data.RecoverAsync(imported.FilePath);
        Check.That("and restores", fromUsb.Succeeded, fromUsb.Message);
        Check.That("both damaged files are kept, neither overwritten",
            Directory.GetFiles(DataManagementService.DamagedFolder(), "*.db3").Length == 2);

        await app.Database.CloseAsync();
    }

    private static void Damage(string path)
    {
        // Overwrites the header and the first pages: "file is not a database".
        using var file = new FileStream(path, FileMode.Open, FileAccess.Write);
        var junk = Encoding.ASCII.GetBytes(new string('X', 8192));
        file.Write(junk, 0, junk.Length);
    }

    private static string Integrity(string path)
    {
        using var c = new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly);
        return c.ExecuteScalar<string>("PRAGMA integrity_check");
    }

    private static int Count(string path, string table)
    {
        using var c = new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly);
        return c.ExecuteScalar<int>($"SELECT COUNT(*) FROM \"{table}\"");
    }

    private static double[] Reals(string path)
    {
        using var c = new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly);
        return c.QueryScalars<double>("SELECT r FROM t ORDER BY id").ToArray();
    }

    /// <summary>The schema, and every row of every table rendered by SQLite's own quote().</summary>
    private static (string Schema, string Data) Fingerprint(string path)
    {
        using var c = new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly);
        var schema = new StringBuilder();
        var data = new StringBuilder();

        foreach (var line in c.QueryScalars<string>(
                     "SELECT type || ' ' || name || ' ' || IFNULL(sql, '') FROM sqlite_master ORDER BY type, name"))
            schema.AppendLine(line);

        foreach (var table in c.QueryScalars<string>("SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name"))
        {
            var columns = c.GetTableInfo(table).Select(col => $"quote(\"{col.Name}\")");
            data.AppendLine("# " + table);

            foreach (var row in c.QueryScalars<string>(
                         $"SELECT {string.Join(" || '|' || ", columns)} FROM \"{table}\" ORDER BY rowid"))
                data.AppendLine(row);
        }

        return (schema.ToString(), data.ToString());
    }
}
