using PAYROLLSystemApp.Models;

namespace PayrollChecks;

/// <summary>PayrollDatabase.InTransactionAsync: all-or-nothing, nesting, isolation, reopening.</summary>
internal static class TransactionChecks
{
    public static async Task RunAsync(string root)
    {
        Check.Section("Transactions");

        var path = Path.Combine(root, "transactions.db3");
        var db = App.Fresh(path).Database;
        var main = await db.GetConnectionAsync();

        Check.That("the database is the test one", db.DatabasePath == path, db.DatabasePath);

        async Task<int> AuditCount() => await (await db.GetConnectionAsync()).Table<AuditEntry>().CountAsync();
        static AuditEntry Entry(string action) =>
            new() { Action = action, Entity = "check", Details = action, TimestampUtc = DateTime.UtcNow };

        // An error undoes everything, InsertAll included (it uses a savepoint inside our BEGIN).
        var before = await AuditCount();
        var raised = false;
        try
        {
            await db.InTransactionAsync<int>(async () =>
            {
                var c = await db.GetConnectionAsync();
                await c.InsertAsync(Entry("T1"));
                await c.InsertAllAsync(new[] { Entry("T1b"), Entry("T1c") });
                throw new InvalidOperationException("boom");
            });
        }
        catch (InvalidOperationException)
        {
            raised = true;
        }

        Check.That("an error inside a transaction reaches the caller", raised);
        Check.That("rollback undoes every write, InsertAll included", await AuditCount() == before);

        // Commit.
        var result = await db.InTransactionAsync(async () =>
        {
            var c = await db.GetConnectionAsync();
            Check.That("inside, GetConnectionAsync gives the transaction's connection", !ReferenceEquals(c, main));
            Check.That("which is a separate SQLite handle", !ReferenceEquals(c.GetConnection(), main.GetConnection()));
            await c.InsertAsync(Entry("T2"));
            return 42;
        });

        Check.That("commit keeps the write and returns the result", result == 42 && await AuditCount() == before + 1);
        Check.That("outside again, the main connection", ReferenceEquals(await db.GetConnectionAsync(), main));

        // Nested calls join the outer transaction.
        before = await AuditCount();
        try
        {
            await db.InTransactionAsync<int>(async () =>
            {
                var outer = await db.GetConnectionAsync();
                await db.InTransactionAsync(async () =>
                {
                    var inner = await db.GetConnectionAsync();
                    Check.That("a nested call uses the outer transaction's connection", ReferenceEquals(inner, outer));
                    await inner.InsertAsync(Entry("T3"));
                    return 0;
                });
                throw new InvalidOperationException("outer fails after inner finished");
            });
        }
        catch (InvalidOperationException)
        {
        }

        Check.That("the outer failure undoes the nested write", await AuditCount() == before);

        // Work outside waits for the transaction, then sees its result.
        before = await AuditCount();
        var release = new TaskCompletionSource();
        var inserted = new TaskCompletionSource();
        var transaction = db.InTransactionAsync(async () =>
        {
            await (await db.GetConnectionAsync()).InsertAsync(Entry("T4"));
            inserted.SetResult();
            await release.Task;
            return 0;
        });

        await inserted.Task;
        var outside = Task.Run(AuditCount);
        await Task.Delay(500);
        Check.That("work outside waits while a transaction is open", !outside.IsCompleted);

        release.SetResult();
        await transaction;
        var seen = await outside.WaitAsync(TimeSpan.FromSeconds(10));
        Check.That("and then sees the committed row", seen == before + 1, $"{seen} vs {before + 1}");

        // Closing (what a restore does) and reopening.
        await db.CloseAsync();
        var reopened = await db.GetConnectionAsync();
        Check.That("after CloseAsync the database reopens", !ReferenceEquals(reopened, main));

        var afterReopen = await db.InTransactionAsync(async () =>
            await (await db.GetConnectionAsync()).ExecuteScalarAsync<int>("SELECT 1"));
        Check.That("a transaction works after reopening", afterReopen == 1);

        await db.CloseAsync();
    }
}
