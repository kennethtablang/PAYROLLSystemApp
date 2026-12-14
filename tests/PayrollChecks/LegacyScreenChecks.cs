using PAYROLLSystemApp.Models;
using PAYROLLSystemApp.Services;

namespace PayrollChecks;

/// <summary>
/// The client's legacy DOS screen (Resources/Styles/Sample.jpg) reproduced
/// from its own figures: a guard at a ₱600-a-day detachment, 16–31 August.
///
/// <para>Each sheet column prices the way the old system did: days at the
/// daily rate; special- and legal-holiday hours at only the premium increment
/// (+30%, +100%), because the day under them is already in the days; night
/// shift at 10%; and 5Days Inc. computed as ₱600 × 5 ÷ 365 per day. The
/// earnings add up to ₱8,874.35; the old screen shows ₱8,846.85 because it
/// takes the ₱27.50 late inside gross, where this system deducts it.</para>
/// </summary>
internal static class LegacyScreenChecks
{
    public static async Task RunAsync(string root)
    {
        Check.Section("The legacy screen (Sample.jpg): 13 days at ₱600, 16–31 Aug");

        var app = App.Fresh(Path.Combine(root, "legacy.db3"));
        var c = await app.Database.GetConnectionAsync();
        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
        var staff = await Seed.AddStaffAsync(app, admin, withLoan: false);
        var year = DateTime.Today.Year;

        var cs75 = new Detachment { Code = "CS75", Name = "Legacy screen post", IsActive = true };
        await c.InsertAsync(cs75);
        await c.InsertAsync(new DetachmentRate
        {
            DetachmentId = cs75.Id, DailyRate = 600m, EffectiveFrom = new DateTime(year, 1, 1), IsActive = true
        });

        var guard = staff.Employees[0];
        guard.DetachmentId = cs75.Id;
        guard.PayType = PayType.Daily;
        guard.BasicRate = 600m;
        await c.UpdateAsync(guard);

        var period = (await app.Config.GetPayPeriodsAsync(year))
            .Single(p => p.PayDate.Month == 8 && p.PayDate.Day > 20);

        var created = await app.Runs.CreateRunAsync(period.Id, PayrollRunType.Regular, [guard.Id], "checks", admin);
        Check.That($"a run for {period.Code}", created.Succeeded, created.Message);
        if (!created.Succeeded)
            return;

        var runId = created.Value!.Id;
        var keyed = await app.Timesheets.SaveManyAsync([new PeriodTimesheet
        {
            RunId = runId, EmployeeId = guard.Id, DetachmentId = cs75.Id,
            Days = 13m, SpecialHolidayOtHours = 16m, LegalHolidayOtHours = 8m, NightShiftHours = 1m,
            LateAmount = 27.50m
        }], admin);
        Check.That("key the sheet as on the paper", keyed.Succeeded, keyed.Message);

        var calculated = await app.Runs.CalculateAsync(runId, admin);
        Check.That("calculate", calculated.Succeeded && !calculated.HasBlockers, calculated.Message);

        var slip = (await app.Runs.GetPayslipsAsync(runId)).Single();
        var lines = await app.Runs.GetLinesAsync(slip.Id);
        var earnings = lines.Where(l => l.IsEarning).ToList();
        var shown = string.Join(", ", lines.Where(l => l.Amount != 0m).Select(l => $"{l.Code} {l.Amount:N2}"));

        bool Pays(decimal amount) => earnings.Any(l => l.Amount == amount);

        Check.That("# of days: 13 × ₱600 = ₱7,800.00", Pays(7_800m), shown);
        Check.That("special holiday: 16 h × ₱75 × 0.30 = ₱360.00", Pays(360m), shown);
        Check.That("legal holiday: 8 h × ₱75 × 1.00 = ₱600.00", Pays(600m), shown);
        Check.That("night shift: 1 h × ₱75 × 0.10 = ₱7.50", Pays(7.50m), shown);
        Check.That("5Days Inc.: ₱600 × 5 ÷ 365 × 13 = ₱106.85",
            earnings.Any(l => l.Code == PayComponentCodes.FiveSlip && l.Amount == 106.85m), shown);
        Check.That("earnings total ₱8,874.35", slip.TotalEarnings == 8_874.35m, $"{slip.TotalEarnings:N2}");
        Check.That("late ₱27.50 is a deduction, so the old screen's gross is ₱8,846.85",
            lines.Any(l => l.Code == PayComponentCodes.Tardiness && l.Amount == 27.50m) &&
            slip.TotalEarnings - 27.50m == 8_846.85m, shown);

        decimal Line(IEnumerable<PayslipLine> ls, string code) =>
            ls.Where(l => l.Code == code).Sum(l => l.Amount);

        // Off by default: with no fixed amounts the tables decide, as before.
        Check.That("no fixed amounts: SSS from the table (₱775.00 on ₱15,650)",
            Line(lines, PayComponentCodes.Sss) == 775m, shown);

        await FixedContributionsAsync(app, admin, guard, runId, Line);

        await app.Database.CloseAsync();
    }

    /// <summary>
    /// The old screen's deductions, from fixed amounts on the employee record:
    /// SSS ₱300 / ₱600, PhilHealth ₱96 / ₱96, Pag-IBIG ₱200 / ₱200, plus the
    /// ₱550 company loan from the sheet. With the company's default schedule
    /// (whole month on the last run) this second-half cut-off carries them all,
    /// and the net lands on the screen's ₱7,700.85.
    /// </summary>
    private static async Task FixedContributionsAsync(
        App app, User admin, Employee guard, int runId,
        Func<IEnumerable<PayslipLine>, string, decimal> line)
    {
        Check.Section("Fixed contribution amounts (the legacy screen's deductions)");

        async Task<EmployeeSaveResult> Save(Action<Employee> change)
        {
            var copy = await app.Employees.GetByIdAsync(guard.Id);
            change(copy!);
            return await app.Employees.SaveAsync(copy!, admin);
        }

        var both = await Save(e => { e.ExemptFromSss = true; e.SssIsFixed = true; e.SssFixedEmployee = 300m; });
        Check.That("refused: exempt from SSS and a fixed SSS amount at once", !both.Succeeded,
            both.Message);

        var empty = await Save(e => e.PhilHealthIsFixed = true);
        Check.That("refused: a fixed PhilHealth amount of nothing", !empty.Succeeded, empty.Message);

        var negative = await Save(e => { e.PagIbigIsFixed = true; e.PagIbigFixedEmployee = -1m; });
        Check.That("refused: a negative fixed Pag-IBIG amount", !negative.Succeeded, negative.Message);

        var saved = await Save(e =>
        {
            e.SssIsFixed = true; e.SssFixedEmployee = 300m; e.SssFixedEmployer = 600m;
            e.PhilHealthIsFixed = true; e.PhilHealthFixedEmployee = 96m; e.PhilHealthFixedEmployer = 96m;
            e.PagIbigIsFixed = true; e.PagIbigFixedEmployee = 200m; e.PagIbigFixedEmployer = 200m;
        });
        Check.That("save the old screen's amounts as fixed", saved.Succeeded, saved.Message);

        var c = await app.Database.GetConnectionAsync();
        var audited = await c.Table<AuditEntry>()
            .Where(a => a.EntityId == guard.Id && a.Action == AuditActions.EmployeeUpdated)
            .ToListAsync();
        Check.That("the audit log records the fixed amounts",
            audited.Any(a => a.Details.Contains("SSS ₱300.00 / ₱600.00")),
            string.Join(" | ", audited.Select(a => a.Details)));

        var sheet = (await app.Timesheets.GetByEmployeeAsync(runId))[guard.Id];
        sheet.CompanyLoan = 550m;
        var keyed = await app.Timesheets.SaveManyAsync([sheet], admin);
        Check.That("add the ₱550 company loan to the sheet", keyed.Succeeded, keyed.Message);

        var calculated = await app.Runs.CalculateAsync(runId, admin);
        Check.That("recalculate", calculated.Succeeded && !calculated.HasBlockers, calculated.Message);

        var slip = (await app.Runs.GetPayslipsAsync(runId)).Single();
        var lines = await app.Runs.GetLinesAsync(slip.Id);
        var shown = string.Join(", ", lines.Where(l => l.Amount != 0m).Select(l => $"{l.Code} {l.Amount:N2}"));

        Check.That("SSS ₱300.00, employer ₱600.00, no separate EC",
            line(lines, PayComponentCodes.Sss) == 300m && slip.EmployerSss == 600m &&
            slip.EmployerEc == 0m && slip.EmployerSssWisp == 0m,
            $"{shown}; Er {slip.EmployerSss:N2} EC {slip.EmployerEc:N2}");
        Check.That("PhilHealth ₱96.00, employer ₱96.00",
            line(lines, PayComponentCodes.PhilHealth) == 96m && slip.EmployerPhilHealth == 96m, shown);
        Check.That("Pag-IBIG ₱200.00, employer ₱200.00",
            line(lines, PayComponentCodes.PagIbig) == 200m && slip.EmployerPagIbig == 200m, shown);
        Check.That("company loan ₱550.00",
            line(lines, PayComponentCodes.CompanyLoan) == 550m, shown);
        Check.That("net pay ₱7,700.85, as on the old screen",
            slip.NetPay == 7_700.85m, $"{slip.NetPay:N2} ({shown})");

        var cleared = await Save(e => e.SssIsFixed = false);
        await app.Runs.CalculateAsync(runId, admin);
        var back = await app.Runs.GetLinesAsync((await app.Runs.GetPayslipsAsync(runId)).Single().Id);
        Check.That("turning fixed SSS off goes back to the table (₱775.00)",
            cleared.Succeeded && line(back, PayComponentCodes.Sss) == 775m &&
            line(back, PayComponentCodes.PhilHealth) == 96m,
            string.Join(", ", back.Where(l => l.Amount != 0m).Select(l => $"{l.Code} {l.Amount:N2}")));
    }
}
