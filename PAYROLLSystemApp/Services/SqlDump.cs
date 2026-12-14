using System.Globalization;
using System.Text;
using SQLite;

namespace PAYROLLSystemApp.Services;

/// <summary>
/// Writes a database out as a plain SQL script, and builds a database back
/// from one.
///
/// <para><b>Why a second copy in text.</b> The <c>.db3</c> backup is the real
/// backup: it restores in one move. But it is one binary file, and a single bad
/// sector can make all of it unreadable. The <c>.sql</c> copy is a list of
/// <c>CREATE TABLE</c> and <c>INSERT</c> statements that any text editor can
/// open and any SQLite tool can run. If the <c>.db3</c> copy is ever damaged,
/// the restore rebuilds the database from this instead.</para>
///
/// <para><b>No second schema.</b> The <c>CREATE</c> statements are copied word
/// for word from the database's own <c>sqlite_master</c>, not written by this
/// class, so the script cannot drift from the tables it came from.</para>
/// </summary>
public static class SqlDump
{
    public const string Extension = ".sql";

    /// <summary>Writes <paramref name="databasePath"/> out as a script at <paramref name="sqlPath"/>.</summary>
    public static void Write(string databasePath, string sqlPath)
    {
        using var source = new SQLiteConnection(databasePath, SQLiteOpenFlags.ReadOnly);

        var temp = sqlPath + ".partial";

        using (var writer = new StreamWriter(temp, false, new UTF8Encoding(false)))
        {
            writer.NewLine = "\n";
            writer.WriteLine("-- Payroll Management System: SQL backup");
            writer.WriteLine($"-- Taken {DateTime.Now:yyyy-MM-dd HH:mm:ss} by version {AppVersion.Display}");
            writer.WriteLine("-- Restore it from Data Management, or run it with any SQLite tool into an empty file.");
            writer.WriteLine();
            writer.WriteLine("PRAGMA foreign_keys=OFF;");
            writer.WriteLine("BEGIN TRANSACTION;");

            var objects = source.Query<SchemaObject>(
                "SELECT type AS Type, name AS Name, sql AS Sql FROM sqlite_master " +
                "WHERE sql IS NOT NULL ORDER BY CASE type WHEN 'table' THEN 0 ELSE 1 END, rowid");

            var hasSequence = false;

            foreach (var table in objects.Where(o => o.Type == "table"))
            {
                if (table.Name == "sqlite_sequence")
                {
                    // SQLite makes this itself with the first AUTOINCREMENT
                    // table; only its rows are written, after the data.
                    hasSequence = true;
                    continue;
                }

                if (table.Name.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase))
                    continue;

                writer.WriteLine();
                writer.WriteLine(table.Sql + ";");
                WriteRows(source, writer, table.Name);
            }

            if (hasSequence)
            {
                writer.WriteLine();
                writer.WriteLine("DELETE FROM sqlite_sequence;");
                WriteRows(source, writer, "sqlite_sequence");
            }

            writer.WriteLine();

            foreach (var other in objects.Where(o => o.Type != "table" &&
                                                     !o.Name.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase)))
            {
                writer.WriteLine(other.Sql + ";");
            }

            var userVersion = source.ExecuteScalar<int>("PRAGMA user_version");
            if (userVersion != 0)
                writer.WriteLine($"PRAGMA user_version={userVersion};");

            writer.WriteLine("COMMIT;");
        }

        File.Move(temp, sqlPath, overwrite: true);
    }

    /// <summary>
    /// Builds a new database at <paramref name="databasePath"/> by running the
    /// script. The target must not exist: this never writes over a database.
    /// </summary>
    public static void Rebuild(string sqlPath, string databasePath)
    {
        if (File.Exists(databasePath))
            throw new IOException($"{databasePath} already exists.");

        var script = File.ReadAllText(sqlPath, Encoding.UTF8);

        try
        {
            using var target = new SQLiteConnection(databasePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create);

            var code = SQLitePCL.raw.sqlite3_exec(target.Handle, script, out var error);

            if (code != SQLitePCL.raw.SQLITE_OK)
                throw new InvalidDataException($"The SQL copy could not be run: {error}");
        }
        catch
        {
            TryDelete(databasePath);
            throw;
        }
    }

    private static void WriteRows(SQLiteConnection source, StreamWriter writer, string table)
    {
        var quoted = QuoteName(table);
        var statement = SQLite3.Prepare2(source.Handle, $"SELECT * FROM {quoted}");

        try
        {
            var columns = SQLite3.ColumnCount(statement);
            var line = new StringBuilder();

            while (SQLite3.Step(statement) == SQLite3.Result.Row)
            {
                line.Clear();
                line.Append("INSERT INTO ").Append(quoted).Append(" VALUES(");

                for (var i = 0; i < columns; i++)
                {
                    if (i > 0)
                        line.Append(',');

                    AppendValue(line, statement, i);
                }

                writer.WriteLine(line.Append(");"));
            }
        }
        finally
        {
            SQLite3.Finalize(statement);
        }
    }

    private static void AppendValue(StringBuilder line, SQLitePCL.sqlite3_stmt statement, int column)
    {
        switch (SQLite3.ColumnType(statement, column))
        {
            case SQLite3.ColType.Integer:
                line.Append(SQLite3.ColumnInt64(statement, column).ToString(CultureInfo.InvariantCulture));
                break;

            case SQLite3.ColType.Float:
                var number = SQLite3.ColumnDouble(statement, column);
                line.Append(double.IsNaN(number) ? "NULL"
                    : double.IsPositiveInfinity(number) ? "1e999"
                    : double.IsNegativeInfinity(number) ? "-1e999"
                    : number.ToString("R", CultureInfo.InvariantCulture));
                break;

            case SQLite3.ColType.Text:
                line.Append('\'')
                    .Append(SQLite3.ColumnString(statement, column).Replace("'", "''"))
                    .Append('\'');
                break;

            case SQLite3.ColType.Blob:
                line.Append("X'").Append(Convert.ToHexString(SQLite3.ColumnByteArray(statement, column))).Append('\'');
                break;

            default:
                line.Append("NULL");
                break;
        }
    }

    private static string QuoteName(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
        }
    }

    private sealed class SchemaObject
    {
        public string Type { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Sql { get; set; } = string.Empty;
    }
}
