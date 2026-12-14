using PAYROLLSystemApp.Models;

namespace PayrollChecks;

/// <summary>
/// The seeded statutory tables against figures worked out by hand from the
/// published rules, and the engine applying them on a payslip.
///
/// <para>The expected figures are the 2025–2026 rules: SSS 15% (5% employee)
/// on a ₱5,000–₱35,000 monthly salary credit with the part above ₱20,000 going
/// to WISP; PhilHealth 5% on ₱10,000–₱100,000, shared equally; Pag-IBIG 1% or
/// 2% employee and 2% employer on at most ₱10,000; the TRAIN withholding tables
/// in force from 2023. If a law changes, these figures change with it.</para>
/// </summary>
internal static class StatutoryChecks
{
    public static async Task RunAsync(string root)
    {
        var app = App.Fresh(Path.Combine(root, "statutory.db3"));
        var snapshot = await app.Statutory.GetSnapshotAsync(new DateTime(2026, 12, 31));

        Check.Section("Statutory tables in force on 31 Dec 2026");
        Check.That("all four tables are present", snapshot.IsComplete, string.Join(", ", snapshot.Missing));

        Sss(snapshot);
        PhilHealth(snapshot);
        PagIbig(snapshot);
        Tax(snapshot);

        await OnAPayslipAsync(app);
        await app.Database.CloseAsync();
    }

    private static void Sss(PAYROLLSystemApp.Services.StatutorySnapshot s)
    {
        void Expect(decimal pay, decimal msc, decimal employee, decimal employer)
        {
            var b = s.SssFor(pay);
            Check.That($"SSS at ₱{pay:N2}: credit ₱{msc:N0}, employee ₱{employee:N2}, employer ₱{employer:N2}",
                b is not null && b.MonthlySalaryCredit == msc && b.EmployeeTotal == employee && b.EmployerTotal == employer,
                b is null ? "no bracket" : $"credit {b.MonthlySalaryCredit:N0}, employee {b.EmployeeTotal:N2}, employer {b.EmployerTotal:N2}");
        }

        // Employer: 10% of the credit, plus EC of ₱10 below a ₱15,000 credit and ₱30 from it.
        Expect(4_000m, 5_000m, 250m, 510m);
        Expect(14_749.99m, 14_500m, 725m, 1_460m);
        Expect(14_750m, 15_000m, 750m, 1_530m);
        Expect(20_000m, 20_000m, 1_000m, 2_030m);
        Expect(20_250m, 20_500m, 1_025m, 2_080m);
        Expect(30_000m, 30_000m, 1_500m, 3_030m);
        Expect(80_000m, 35_000m, 1_750m, 3_530m);

        // Every peso from 0 to ₱40,000 lands in exactly one bracket.
        var gaps = new List<decimal>();
        for (var pay = 0m; pay <= 40_000m; pay += 0.5m)
        {
            // A bracket runs from its lower limit up to, not including, its upper one.
            if (s.SssSchedule.Count(b => b.Covers(pay)) != 1)
                gaps.Add(pay);
        }

        Check.That("SSS: every amount from ₱0 to ₱40,000 is in exactly one bracket", gaps.Count == 0,
            gaps.Count == 0 ? "" : $"first problem at ₱{gaps[0]:N2}");
    }

    private static void PhilHealth(PAYROLLSystemApp.Services.StatutorySnapshot s)
    {
        void Expect(decimal basic, decimal premium)
        {
            var got = s.PhilHealth?.PremiumFor(basic);
            Check.That($"PhilHealth on ₱{basic:N0} basic: ₱{premium:N2} a month, half each", got == premium, $"{got:N2}");
        }

        Expect(8_000m, 500m);      // the ₱10,000 floor
        Expect(20_000m, 1_000m);
        Expect(150_000m, 5_000m);  // the ₱100,000 ceiling
    }

    private static void PagIbig(PAYROLLSystemApp.Services.StatutorySnapshot s)
    {
        void Expect(decimal pay, decimal employee, decimal employer)
        {
            var got = s.PagIbig?.SharesFor(pay);
            Check.That($"Pag-IBIG on ₱{pay:N0}: employee ₱{employee:N2}, employer ₱{employer:N2}",
                got is { } g && g.Employee == employee && g.Employer == employer, $"{got}");
        }

        Expect(1_500m, 15m, 30m);   // 1% at ₱1,500 and below
        Expect(5_000m, 100m, 100m);
        Expect(20_000m, 200m, 200m); // capped at ₱10,000
    }

    private static void Tax(PAYROLLSystemApp.Services.StatutorySnapshot s)
    {
        void Expect(decimal taxable, PayFrequency frequency, bool annual, decimal tax)
        {
            var got = s.TaxOn(taxable, frequency, annual);
            var label = annual ? "annual" : PAYROLLSystemApp.Models.EmployeeEnumNames.Display(frequency).ToLowerInvariant();
            Check.That($"tax ({label}) on ₱{taxable:N2}: ₱{tax:N2}", got == tax, $"{got:N2}");
        }

        Expect(10_417m, PayFrequency.SemiMonthly, false, 0m);
        Expect(16_667m, PayFrequency.SemiMonthly, false, 937.50m);
        Expect(20_000m, PayFrequency.SemiMonthly, false, 1_604.10m);
        Expect(50_000m, PayFrequency.SemiMonthly, false, 8_437.45m);
        Expect(20_833m, PayFrequency.Monthly, false, 0m);
        Expect(40_000m, PayFrequency.Monthly, false, 3_208.40m);
        Expect(250_000m, PayFrequency.Monthly, true, 0m);
        Expect(500_000m, PayFrequency.Monthly, true, 42_500m);
        Expect(1_000_000m, PayFrequency.Monthly, true, 152_500m);
    }

    /// <summary>
    /// An employee at a ₱700-a-day detachment on a semi-monthly payroll,
    /// contributions taken whole on the month's last run: the first half takes
    /// none, the second a full month.
    ///
    /// <para>The detachment sets the rate, so the monthly basis is
    /// ₱700 × 313 ÷ 12 = ₱18,258.33, whatever the employee record says: SSS on
    /// the ₱18,500 credit (₱925), PhilHealth 2.5% (₱456.46), Pag-IBIG capped (₱200).</para>
    /// </summary>
    private static async Task OnAPayslipAsync(App app)
    {
        Check.Section("Contributions on a payslip");

        var c = await app.Database.GetConnectionAsync();
        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();
        var staff = await Seed.AddStaffAsync(app, admin, withLoan: false);

        // 5Days Inc. is part of the contribution base, which would move the
        // brackets off the round figures this check is about.
        var settings = await app.Config.GetSettingsAsync();
        settings.AccrueServiceIncentiveLeave = false;
        settings.ContributionSchedule = ContributionSchedule.LastPayrollOfMonth;
        await app.Config.SaveSettingsAsync(settings, admin);

        var periods = (await app.Config.GetPayPeriodsAsync(DateTime.Today.Year))
            .Where(p => p.PayDate.Month == staff.Period.PayDate.Month)
            .OrderBy(p => p.PayDate)
            .ToList();

        var employee = staff.Employees[0];

        async Task<Dictionary<string, decimal>> DeductionsAsync(PayPeriod period)
        {
            var created = await app.Runs.CreateRunAsync(period.Id, PayrollRunType.Regular, [employee.Id], "checks", admin);
            var runId = created.Value!.Id;
            await app.Timesheets.SaveManyAsync(
                [new PeriodTimesheet { RunId = runId, EmployeeId = employee.Id, DetachmentId = staff.Detachment.Id, Days = 13m }],
                admin);
            var calculated = await app.Runs.CalculateAsync(runId, admin);
            Check.That($"calculate {period.Code}", calculated.Succeeded && !calculated.HasBlockers, calculated.Message);

            var slip = (await app.Runs.GetPayslipsAsync(runId)).Single();
            var lines = await app.Runs.GetLinesAsync(slip.Id);
            await app.Runs.DiscardAsync(runId, "checks", admin);

            return lines.Where(l => l.IsDeduction)
                .GroupBy(l => l.Code)
                .ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));
        }

        static decimal Total(Dictionary<string, decimal> d, string prefix) =>
            d.Where(kv => kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).Sum(kv => kv.Value);

        var first = await DeductionsAsync(periods[0]);
        Check.That("first half: no contributions",
            Total(first, "SSS") + Total(first, "PHIC") + Total(first, "HDMF") == 0m,
            string.Join(", ", first.Select(kv => $"{kv.Key} {kv.Value:N2}")));

        var second = await DeductionsAsync(periods[1]);
        var detail = string.Join(", ", second.Select(kv => $"{kv.Key} {kv.Value:N2}"));
        Check.That("second half: SSS ₱925.00", Total(second, "SSS") == 925m, detail);
        Check.That("second half: PhilHealth ₱456.46", Total(second, "PHIC") == 456.46m, detail);
        Check.That("second half: Pag-IBIG ₱200.00", Total(second, "HDMF") == 200m, detail);
    }
}
