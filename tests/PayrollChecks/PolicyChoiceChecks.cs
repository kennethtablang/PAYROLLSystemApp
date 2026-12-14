using PAYROLLSystemApp.Models;

namespace PayrollChecks;

/// <summary>
/// The company's policy choices: each one pays the way it says, and the
/// default (option zero) pays the way the system did before the choice existed.
/// </summary>
internal static class PolicyChoiceChecks
{
    public static async Task RunAsync(string root)
    {
        LeaveProration();
        await ServiceIncentiveScopeAsync(root);
        await FrequencyMismatchAsync(root);
    }

    private static void LeaveProration()
    {
        Check.Section("Leave credits for someone hired during the year");

        var year = 2026;
        var vacation = new LeaveType { DefaultAnnualCredits = 10m };
        var asOf = new DateTime(year, 12, 1);
        var september = new DateTime(year, 9, 15);

        Check.That("off (the default): hired in September still gets the full 10",
            vacation.CreditsEarnedBy(asOf, september, null) == 10m);

        vacation.ProratesInHiringYear = true;
        Check.That("on: hired in September gets 10 × 4 ÷ 12 = 3.33",
            vacation.CreditsEarnedBy(asOf, september, null) == 3.33m,
            vacation.CreditsEarnedBy(asOf, september, null).ToString());
        Check.That("on: hired in January gets the full 10",
            vacation.CreditsEarnedBy(asOf, new DateTime(year, 1, 20), null) == 10m);
        Check.That("on: hired last year gets the full 10 this year",
            vacation.CreditsEarnedBy(asOf, new DateTime(year - 1, 9, 15), null) == 10m);
        Check.That("on: the share is the same all year, it is a grant, not an accrual",
            vacation.CreditsEarnedBy(new DateTime(year, 9, 30), september, null) == 3.33m);

        var sil = new LeaveType { DefaultAnnualCredits = 5m, AccruesMonthly = true, ProratesInHiringYear = true };
        Check.That("a monthly accrual ignores the switch: 5 × 4 ÷ 12 by December",
            sil.CreditsEarnedBy(asOf, september, null) == 1.67m,
            sil.CreditsEarnedBy(asOf, september, null).ToString());
    }

    private static async Task ServiceIncentiveScopeAsync(string root)
    {
        Check.Section("Who accrues service incentive leave (5Days Inc.)");

        var app = App.Fresh(Path.Combine(root, "sil-scope.db3"));
        var c = await app.Database.GetConnectionAsync();
        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
        var staff = await Seed.AddStaffAsync(app, admin, withLoan: false);

        // One monthly-paid office employee, one daily-paid guard.
        var monthly = staff.Employees[0];
        var daily = staff.Employees[1];
        daily.PayType = PayType.Daily;
        daily.BasicRate = 700m;
        await c.UpdateAsync(daily);

        async Task<(bool Monthly, bool Daily)> FiveSlipAsync(ServiceIncentiveScope scope)
        {
            var settings = await app.Config.GetSettingsAsync();
            settings.ServiceIncentiveLeaveFor = scope;
            var saved = await app.Config.SaveSettingsAsync(settings, admin);
            Check.That($"save the setting: {PayrollEnumNames.Display(scope)}", saved.Succeeded, saved.Message);

            var runId = await CalculatedRunAsync(app, staff, admin);
            var lines = await c.Table<PayslipLine>()
                .Where(l => l.PayrollRunId == runId && l.Code == PayComponentCodes.FiveSlip)
                .ToListAsync();
            var slips = await app.Runs.GetPayslipsAsync(runId);
            bool Has(Employee e) => lines.Any(l => slips.Any(s => s.Id == l.PayslipId && s.EmployeeId == e.Id));

            await app.Runs.DiscardAsync(runId, "checks", admin);
            return (Has(monthly), Has(daily));
        }

        var everyone = await FiveSlipAsync(ServiceIncentiveScope.Everyone);
        Check.That("Everyone (the default): both get 5Days Inc.", everyone.Monthly && everyone.Daily);

        var notMonthly = await FiveSlipAsync(ServiceIncentiveScope.ExceptMonthlyPaid);
        Check.That("Not monthly staff: the guard gets it, the office employee does not",
            !notMonthly.Monthly && notMonthly.Daily);

        var settings = await app.Config.GetSettingsAsync();
        Check.That("a monthly employee left out keeps SIL for final pay to convert",
            !settings.AccruesServiceIncentiveFor(PayType.Monthly) && settings.AccruesServiceIncentiveFor(PayType.Daily));

        await app.Database.CloseAsync();
    }

    private static async Task FrequencyMismatchAsync(string root)
    {
        Check.Section("An employee whose own pay frequency differs from the calendar");

        var app = App.Fresh(Path.Combine(root, "frequency.db3"));
        var c = await app.Database.GetConnectionAsync();
        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
        var staff = await Seed.AddStaffAsync(app, admin, withLoan: false);

        // The calendar is semi-monthly; this one's record says weekly.
        var odd = staff.Employees[1];
        odd.PayFrequency = PayFrequency.Weekly;
        await c.UpdateAsync(odd);

        async Task<(bool Calculated, bool Flagged, string Note)> RunWithAsync(FrequencyMismatchRule rule)
        {
            var settings = await app.Config.GetSettingsAsync();
            settings.FrequencyMismatch = rule;
            await app.Config.SaveSettingsAsync(settings, admin);

            var created = await app.Runs.CreateRunAsync(
                staff.Period.Id, PayrollRunType.Regular, staff.Employees.Select(e => e.Id).ToList(), "checks", admin);
            var runId = created.Value!.Id;
            await KeyDaysAsync(app, staff, runId, admin);

            var result = await app.Runs.CalculateAsync(runId, admin);
            var slip = (await app.Runs.GetPayslipsAsync(runId)).FirstOrDefault(s => s.EmployeeId == odd.Id);

            await app.Runs.DiscardAsync(runId, "checks", admin);
            return (result.Succeeded && !result.HasBlockers, slip?.IsFlaggedForReview ?? false, slip?.ReviewNote ?? result.Message);
        }

        var silent = await RunWithAsync(FrequencyMismatchRule.PayOnCalendar);
        Check.That("Pay on the calendar (the default): calculates, nothing flagged",
            silent.Calculated && !silent.Flagged, silent.Note);

        var flagged = await RunWithAsync(FrequencyMismatchRule.FlagForReview);
        Check.That("Flag: calculates, and the payslip is flagged with the reason",
            flagged.Calculated && flagged.Flagged && flagged.Note.Contains("weekly"), flagged.Note);

        var stopped = await RunWithAsync(FrequencyMismatchRule.StopCalculation);
        Check.That("Stop: the run cannot go forward until it is corrected",
            !stopped.Calculated && stopped.Note.Contains("weekly"), stopped.Note);

        // Locking a period freezes this employee's attendance too, frequency or not.
        var locked = await app.Config.SetPayPeriodStatusAsync(staff.Period.Id, PayPeriodStatus.Locked, admin);
        Check.That("lock the period", locked.Succeeded, locked.Message);

        var save = await app.Attendance.SaveAsync(new AttendanceRecord
        {
            EmployeeId = odd.Id, Date = staff.Period.CutOffStart, TimeInMinutes = 8 * 60, TimeOutMinutes = 17 * 60
        }, admin);
        Check.That("a locked period refuses attendance for an employee with a different frequency",
            !save.Succeeded && save.Message.Contains("locked"), save.Message);

        await app.Database.CloseAsync();
    }

    private static async Task<int> CalculatedRunAsync(App app, Seed.Staff staff, User admin)
    {
        var created = await app.Runs.CreateRunAsync(
            staff.Period.Id, PayrollRunType.Regular, staff.Employees.Select(e => e.Id).ToList(), "checks", admin);
        var runId = created.Value!.Id;
        await KeyDaysAsync(app, staff, runId, admin);

        var calculated = await app.Runs.CalculateAsync(runId, admin);
        Check.That("the run calculates", calculated.Succeeded && !calculated.HasBlockers, calculated.Message);
        return runId;
    }

    private static Task KeyDaysAsync(App app, Seed.Staff staff, int runId, User admin) =>
        app.Timesheets.SaveManyAsync(
            staff.Employees
                .Select(e => new PeriodTimesheet { RunId = runId, EmployeeId = e.Id, DetachmentId = staff.Detachment.Id, Days = 13m })
                .ToList(),
            admin);
}
