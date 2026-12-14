using PAYROLLSystemApp.Models;
using PAYROLLSystemApp.Services;

namespace PayrollChecks;

/// <summary>Leave credits, a correction (adjustment) run, and final pay.</summary>
internal static class LeaveAndRunTypeChecks
{
    public static async Task RunAsync(string root)
    {
        await LeaveCreditsAsync(root);
        await AdjustmentRunAsync(root);
        await FinalPayAsync(root);
    }

    /// <summary>
    /// The leave module's invariant: used credits always equal the approved
    /// paid days. Filing reserves nothing, approval spends, cancelling refunds.
    /// </summary>
    private static async Task LeaveCreditsAsync(string root)
    {
        Check.Section("Leave credits: file, approve, cancel");

        var app = App.Fresh(Path.Combine(root, "leave.db3"));
        var c = await app.Database.GetConnectionAsync();
        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
        var staff = await Seed.AddStaffAsync(app, admin, withLoan: false);
        var employee = staff.Employees[0];

        var year = DateTime.Today.Year;
        var vacation = (await app.Leave.GetTypesAsync()).Single(t => t.Code == "VL");

        async Task<LeaveBalance> BalanceAsync() =>
            (await app.Leave.GetEntitlementsAsync(employee, year)).Single(e => e.LeaveTypeId == vacation.Id).Balance;

        var start = await BalanceAsync();
        Check.That("an employee starts the year with vacation credits", start.Remaining > 2m, $"{start.Remaining:0.##}");

        // The first Monday and Tuesday of March: no holidays, outside any period this test locks.
        var monday = new DateTime(year, 3, 1);
        while (monday.DayOfWeek != DayOfWeek.Monday)
            monday = monday.AddDays(1);

        var filed = await app.Leave.FileAsync(new LeaveRequest
        {
            EmployeeId = employee.Id, LeaveTypeId = vacation.Id,
            StartDate = monday, EndDate = monday.AddDays(1), Reason = "checks"
        }, admin);
        Check.That("file two days of vacation leave", filed.Succeeded && filed.Request!.Days == 2m, filed.Message);
        if (!filed.Succeeded)
            return;

        Check.That("filing reserves nothing", (await BalanceAsync()).Remaining == start.Remaining);

        var approved = await app.Leave.DecideAsync(filed.Request!.Id, approve: true, "ok", grantAsUnpaid: false, admin);
        Check.That("approve it", approved.Succeeded, approved.Message);
        Check.That("approval spends two days", (await BalanceAsync()).Remaining == start.Remaining - 2m,
            $"{(await BalanceAsync()).Remaining:0.##}");

        var days = await app.Attendance.GetRangeAsync(employee.Id, monday, monday.AddDays(1));
        Check.That("both days show as on leave in attendance",
            days.Count == 2 && days.All(d => d.Status == AttendanceStatus.OnLeave),
            string.Join(", ", days.Select(d => d.Status)));

        var cancelled = await app.Leave.CancelAsync(filed.Request.Id, "checks", admin);
        Check.That("cancel it", cancelled.Succeeded, cancelled.Message);
        Check.That("cancelling refunds the two days", (await BalanceAsync()).Remaining == start.Remaining);

        var used = (await BalanceAsync()).UsedCredits;
        var approvedPaid = (await app.Leave.GetRequestsAsync(new LeaveRequestQuery { EmployeeId = employee.Id }))
            .Where(r => r.Status == LeaveRequestStatus.Approved && r.IsPaid && r.LeaveTypeId == vacation.Id)
            .Sum(r => r.Days);
        Check.That("used credits equal approved paid days", used == approvedPaid, $"{used} vs {approvedPaid}");

        await app.Database.CloseAsync();
    }

    /// <summary>
    /// A correction after a cut-off was paid: the adjustment run pays the
    /// adjustment and nothing the regular run already paid.
    /// </summary>
    private static async Task AdjustmentRunAsync(string root)
    {
        Check.Section("Adjustment run after a posted cut-off");

        var app = App.Fresh(Path.Combine(root, "adjustment.db3"));
        var c = await app.Database.GetConnectionAsync();
        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
        var officer = await c.Table<User>().Where(u => u.Username == "payroll.officer").FirstAsync();
        var staff = await Seed.AddStaffAsync(app, admin, withLoan: false);
        var employee = staff.Employees[0];

        await PostRegularAsync(app, staff, staff.Period, employee, 13m, officer, admin);

        var created = await app.Runs.CreateRunAsync(staff.Period.Id, PayrollRunType.Adjustment, [employee.Id], "checks", officer);
        Check.That("an adjustment run can be made for the closed period", created.Succeeded, created.Message);
        if (!created.Succeeded)
            return;

        var runId = created.Value!.Id;

        var empty = await app.Runs.CalculateAsync(runId, officer);
        Check.That("with no adjustment entered it will not go forward", empty.HasBlockers, empty.Message);

        var added = await app.Runs.SaveAdjustmentAsync(new PayrollAdjustment
        {
            PayrollRunId = runId, EmployeeId = employee.Id, Kind = PayslipLineKind.Earning,
            Code = "BONUS", Name = "Bonus", Amount = 1_000m, Remark = "checks: missed in the regular run"
        }, officer);
        Check.That("enter a ₱1,000 adjustment", added.Succeeded, added.Message);

        var calculated = await app.Runs.CalculateAsync(runId, officer);
        Check.That("calculate", calculated.Succeeded && !calculated.HasBlockers, calculated.Message);

        var slip = (await app.Runs.GetPayslipsAsync(runId)).Single();
        var lines = await app.Runs.GetLinesAsync(slip.Id);
        var codes = string.Join(", ", lines.Where(l => l.Amount != 0m).Select(l => $"{l.Code} {l.Amount:N2}"));

        Check.That("it pays the adjustment: gross ₱1,000.00", slip.GrossPay == 1_000m, codes);
        Check.That("and nothing already paid: no basic pay, contributions or 5Days Inc.",
            !lines.Any(l => l.Amount != 0m && l.Code is PayComponentCodes.BasicPay or PayComponentCodes.Sss
                or PayComponentCodes.PhilHealth or PayComponentCodes.PagIbig or PayComponentCodes.FiveSlip),
            codes);

        await app.Database.CloseAsync();
    }

    /// <summary>
    /// Final pay: the last cut-off, the 13th month on the whole year's basic,
    /// and unused SIL converted only for someone who was not accruing it.
    /// </summary>
    private static async Task FinalPayAsync(string root)
    {
        Check.Section("Final pay");

        foreach (var scope in new[] { ServiceIncentiveScope.Everyone, ServiceIncentiveScope.ExceptMonthlyPaid })
        {
            var app = App.Fresh(Path.Combine(root, $"final-{scope}.db3"));
            var c = await app.Database.GetConnectionAsync();
            var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
            var officer = await c.Table<User>().Where(u => u.Username == "payroll.officer").FirstAsync();
            var staff = await Seed.AddStaffAsync(app, admin, withLoan: false);
            var employee = staff.Employees[0]; // monthly-paid

            var settings = await app.Config.GetSettingsAsync();
            settings.ServiceIncentiveLeaveFor = scope;
            await app.Config.SaveSettingsAsync(settings, admin);

            var periods = (await app.Config.GetPayPeriodsAsync(DateTime.Today.Year))
                .Where(p => p.PayDate.Month == staff.Period.PayDate.Month)
                .OrderBy(p => p.PayDate)
                .ToList();

            await PostRegularAsync(app, staff, periods[0], employee, 13m, officer, admin);

            employee.SeparationDate = periods[1].CutOffStart.AddDays(4);
            await c.UpdateAsync(employee);

            var created = await app.Runs.CreateRunAsync(periods[1].Id, PayrollRunType.FinalPay, [employee.Id], "checks", officer);
            Check.That($"[{scope}] a final-pay run for the separated employee", created.Succeeded, created.Message);
            if (!created.Succeeded)
                continue;

            var runId = created.Value!.Id;
            await app.Timesheets.SaveManyAsync(
                [new PeriodTimesheet { RunId = runId, EmployeeId = employee.Id, DetachmentId = staff.Detachment.Id, Days = 5m }],
                officer);

            var calculated = await app.Runs.CalculateAsync(runId, officer);
            Check.That($"[{scope}] calculate", calculated.Succeeded && !calculated.HasBlockers, calculated.Message);

            var slip = (await app.Runs.GetPayslipsAsync(runId)).Single();
            var lines = await app.Runs.GetLinesAsync(slip.Id);
            var codes = string.Join(", ", lines.Where(l => l.Amount != 0m).Select(l => $"{l.Code} {l.Amount:N2}"));

            // 13 days then 5 days at ₱700: ₱12,600 basic for the year, ÷ 12.
            var thirteenth = lines.Where(l => l.Code == PayComponentCodes.ThirteenthMonth).Sum(l => l.Amount);
            Check.That($"[{scope}] 13th month: (₱9,100 + ₱3,500) ÷ 12 = ₱1,050.00", thirteenth == 1_050m, codes);

            var conversion = lines.Where(l => l.Code == PayComponentCodes.LeaveConversion).Sum(l => l.Amount);
            var fiveSlip = lines.Where(l => l.Code == PayComponentCodes.FiveSlip).Sum(l => l.Amount);

            if (scope == ServiceIncentiveScope.Everyone)
            {
                Check.That($"[{scope}] SIL was paid as 5Days Inc., so it is not converted as well",
                    conversion == 0m && fiveSlip > 0m, codes);
            }
            else
            {
                var sil = (await app.Leave.GetEntitlementsAsync(employee, DateTime.Today.Year))
                    .Single(e => e.Type.Code == LeaveType.ServiceIncentiveLeaveCode).Remaining;
                Check.That($"[{scope}] SIL was not accrued, so the {sil:0.##} unused day(s) are converted at ₱700",
                    fiveSlip == 0m && sil > 0m && conversion == PayrollRounding.Money(sil * 700m),
                    codes);
            }

            await app.Database.CloseAsync();
        }
    }

    private static async Task PostRegularAsync(
        App app, Seed.Staff staff, PayPeriod period, Employee employee, decimal days, User officer, User admin)
    {
        var created = await app.Runs.CreateRunAsync(period.Id, PayrollRunType.Regular, [employee.Id], "checks", officer);
        var runId = created.Value!.Id;
        await app.Timesheets.SaveManyAsync(
            [new PeriodTimesheet { RunId = runId, EmployeeId = employee.Id, DetachmentId = staff.Detachment.Id, Days = days }],
            officer);
        await app.Runs.CalculateAsync(runId, officer);
        await app.Runs.SubmitForApprovalAsync(runId, officer);
        await app.Runs.ApproveAsync(runId, admin);
        var posted = await app.Runs.PostAsync(runId, admin);
        Check.That($"post the regular run for {period.Code}", posted.Succeeded, posted.Message);
    }
}
