using PAYROLLSystemApp.Models;
using SQLite;

namespace PayrollChecks;

/// <summary>
/// One regular run from creation to posting, with a loan, through the real
/// services, and with failures forced at the last step of Calculate and of Post
/// to prove neither can leave a run half-saved.
/// </summary>
internal static class PayrollFlowChecks
{
    /// <returns>The flow's database, left closed, for the backup checks to copy.</returns>
    public static async Task<string> RunAsync(string root)
    {
        Check.Section("Payroll run: create → key → calculate → submit → approve → post");

        var path = Path.Combine(root, "flow.db3");
        var app = App.Fresh(path);
        var c = await app.Database.GetConnectionAsync();

        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
        var officer = await c.Table<User>().Where(u => u.Username == "payroll.officer").FirstAsync();

        var data = await Seed.AddStaffAsync(app, admin, withLoan: true);
        var period = data.Period;
        var employee = data.Employees[0];
        var loan = data.Loan!;

        var created = await app.Runs.CreateRunAsync(period.Id, PayrollRunType.Regular, [employee.Id], "checks", officer);
        Check.That("create a run", created.Succeeded, created.Message);
        if (!created.Succeeded)
            return path;

        var runId = created.Value!.Id;

        var keyed = await app.Timesheets.SaveManyAsync(
            [new PeriodTimesheet { RunId = runId, EmployeeId = employee.Id, DetachmentId = data.Detachment.Id, Days = 13m }],
            officer);
        Check.That("save a timesheet sheet", keyed.Succeeded, keyed.Message);

        var calculated = await app.Runs.CalculateAsync(runId, officer);
        Check.That("calculate", calculated.Succeeded && !calculated.HasBlockers, calculated.Message);

        var slips = await app.Runs.GetPayslipsAsync(runId);
        var slipId = slips.Single().Id;
        var lines = await c.Table<PayslipLine>().Where(l => l.PayrollRunId == runId).CountAsync();
        var loanLines = await c.Table<PayslipLine>().Where(l => l.PayrollRunId == runId && l.Code == "SSS_LOAN").CountAsync();
        var audits = await c.Table<AuditEntry>().CountAsync();

        Check.That("the payslip has lines", lines > 0, $"{lines} lines");
        Check.That("the loan instalment is charged", loanLines == 1);

        // A failure at Calculate's last write (the run's totals).
        await RaiseOnUpdateAsync(c, "payroll_runs", async () =>
        {
            try
            {
                await app.Runs.CalculateAsync(runId, officer);
                Check.That("a forced failure in Calculate is raised", false);
            }
            catch (SQLiteException ex)
            {
                Check.That("a forced failure in Calculate is raised", ex.Message.Contains("forced"), ex.Message);
            }
        });

        var after = await app.Runs.GetPayslipsAsync(runId);
        Check.That("failed Calculate: the run keeps its payslip", after.Count == 1 && after[0].Id == slipId,
            $"{after.Count} payslip(s)");
        Check.That("failed Calculate: its lines are untouched",
            await c.Table<PayslipLine>().Where(l => l.PayrollRunId == runId).CountAsync() == lines);
        Check.That("failed Calculate: no audit entry left behind", await c.Table<AuditEntry>().CountAsync() == audits);

        var submitted = await app.Runs.SubmitForApprovalAsync(runId, officer);
        Check.That("submit for approval", submitted.Succeeded, submitted.Message);

        var officerApproves = await app.Runs.ApproveAsync(runId, officer);
        Check.That("a payroll officer cannot approve", !officerApproves.Succeeded, officerApproves.Message);

        var approved = await app.Runs.ApproveAsync(runId, admin);
        Check.That("approve", approved.Succeeded, approved.Message);
        if (!approved.Succeeded)
            return path;

        // A failure at Post's last write (closing the period), after the loans moved.
        await RaiseOnUpdateAsync(c, "pay_periods", async () =>
        {
            try
            {
                await app.Runs.PostAsync(runId, admin);
                Check.That("a forced failure in Post is raised", false);
            }
            catch (SQLiteException ex)
            {
                Check.That("a forced failure in Post is raised", ex.Message.Contains("forced"), ex.Message);
            }
        });

        Check.That("failed Post: the loan balance is untouched",
            (await c.FindAsync<EmployeeLoan>(loan.Id)).OutstandingBalance == 5000m);
        Check.That("failed Post: no loan payment recorded", await c.Table<LoanPayment>().CountAsync() == 0);
        Check.That("failed Post: the run is still approved",
            (await app.Runs.GetRunAsync(runId))!.Status == PayrollRunStatus.Approved);

        var posted = await app.Runs.PostAsync(runId, admin);
        Check.That("post after the failure", posted.Succeeded, posted.Message);
        Check.That("the loan instalment is taken exactly once",
            (await c.FindAsync<EmployeeLoan>(loan.Id)).OutstandingBalance == 4500m);
        Check.That("one loan payment recorded", await c.Table<LoanPayment>().CountAsync() == 1);
        Check.That("the run is posted", (await app.Runs.GetRunAsync(runId))!.Status == PayrollRunStatus.Posted);
        Check.That("the period is closed",
            (await app.Config.GetPayPeriodsAsync(period.PayDate.Year)).Single(p => p.Id == period.Id).Status
            == PayPeriodStatus.Closed);

        // Separation of duties: even an administrator cannot approve a run they submitted.
        var nextPeriod = (await app.Config.GetPayPeriodsAsync(period.PayDate.Year))
            .Where(p => p.Status != PayPeriodStatus.Closed && p.Id != period.Id)
            .OrderBy(p => p.CutOffStart)
            .First();

        var ownRun = await app.Runs.CreateRunAsync(nextPeriod.Id, PayrollRunType.Regular, [data.Employees[1].Id], "checks", admin);
        await app.Timesheets.SaveManyAsync(
            [new PeriodTimesheet { RunId = ownRun.Value!.Id, EmployeeId = data.Employees[1].Id, DetachmentId = data.Detachment.Id, Days = 10m }],
            admin);
        var ownSubmit = await app.Runs.SubmitForApprovalAsync(ownRun.Value.Id, admin);
        var ownApprove = await app.Runs.ApproveAsync(ownRun.Value.Id, admin);
        Check.That("whoever submitted a run cannot approve it, even an administrator",
            ownSubmit.Succeeded && !ownApprove.Succeeded && ownApprove.Message.Contains("You submitted"),
            ownApprove.Message);

        await app.Database.CloseAsync();
        return path;
    }

    /// <summary>Makes every UPDATE on <paramref name="table"/> fail while <paramref name="body"/> runs.</summary>
    private static async Task RaiseOnUpdateAsync(SQLiteAsyncConnection c, string table, Func<Task> body)
    {
        await c.ExecuteAsync(
            $"CREATE TRIGGER checks_force_failure BEFORE UPDATE ON {table} " +
            "BEGIN SELECT RAISE(ABORT, 'forced failure'); END;");
        try
        {
            await body();
        }
        finally
        {
            await c.ExecuteAsync("DROP TRIGGER checks_force_failure");
        }
    }
}
