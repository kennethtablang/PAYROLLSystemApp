using PAYROLLSystemApp.Data;
using PAYROLLSystemApp.Models;

namespace PayrollChecks;

/// <summary>A small, known set of people to pay.</summary>
internal static class Seed
{
    public sealed record Staff(PayPeriod Period, Detachment Detachment, IReadOnlyList<Employee> Employees, EmployeeLoan? Loan);

    /// <summary>
    /// This year's pay calendar, a detachment at ₱700 a day, two regular
    /// employees on it, and optionally an SSS loan of ₱5,000 at ₱500 a cut-off
    /// for the first. <see cref="Staff.Period"/> is the open period paid nearest today.
    /// </summary>
    public static async Task<Staff> AddStaffAsync(App app, User admin, bool withLoan)
    {
        var c = await app.Database.GetConnectionAsync();
        var year = DateTime.Today.Year;

        await app.Config.GenerateYearAsync(year, admin);

        var period = (await app.Config.GetPayPeriodsAsync(year))
            .Where(p => p.Status != PayPeriodStatus.Closed)
            .OrderBy(p => Math.Abs((p.PayDate - DateTime.Today).TotalDays))
            .First();

        var detachment = new Detachment { Code = "TST", Name = "Test post", IsActive = true };
        await c.InsertAsync(detachment);
        await c.InsertAsync(new DetachmentRate
        {
            DetachmentId = detachment.Id, DailyRate = 700m, EffectiveFrom = new DateTime(year, 1, 1), IsActive = true
        });

        var employees = new List<Employee>();

        foreach (var (number, last, first) in new[] { ("T-0001", "Santos", "Ana"), ("T-0002", "Reyes", "Ben") })
        {
            var employee = new Employee
            {
                EmployeeNumber = number, LastName = last, FirstName = first,
                HireDate = new DateTime(year - 2, 1, 1), EmploymentStatus = EmploymentStatus.Regular,
                DetachmentId = detachment.Id, PayType = PayType.Monthly, BasicRate = 20000m, IsActive = true
            };

            await c.InsertAsync(employee);
            employees.Add(employee);
        }

        EmployeeLoan? loan = null;

        if (withLoan)
        {
            loan = new EmployeeLoan
            {
                EmployeeId = employees[0].Id, DeductionCode = "SSS_LOAN", DeductionName = "SSS salary loan",
                PrincipalAmount = 5000m, AmortisationAmount = 500m, OutstandingBalance = 5000m,
                StartDate = new DateTime(year, 1, 1), Status = LoanStatus.Active
            };
            await c.InsertAsync(loan);
        }

        return new Staff(period, detachment, employees, loan);
    }

    /// <summary>The <c>seed</c> command: a database to try the screens on.</summary>
    public static async Task<int> RunAsync(string folder)
    {
        var path = Path.Combine(folder, PayrollDatabase.DatabaseFileName);

        if (File.Exists(path))
        {
            Console.Error.WriteLine($"{path} already exists. Seed only makes new databases.");
            return 1;
        }

        var app = App.Fresh(path);
        var c = await app.Database.GetConnectionAsync();
        var admin = await c.Table<User>().Where(u => u.Username == "admin").FirstAsync();

        var staff = await AddStaffAsync(app, admin, withLoan: false);
        await app.Database.CloseAsync();

        Console.WriteLine($"Made {path}: {staff.Employees.Count} employees at {staff.Detachment.Code}, " +
                          $"pay calendar {DateTime.Today.Year}.");
        Console.WriteLine($"Open it with:  $env:PAYROLL_TEST_DATA = '{folder}'  then start the Debug build.");
        Console.WriteLine($"Accounts: {PayrollDatabase.SeedAdminUsername} / {PayrollDatabase.SeedAdminPassword}, " +
                          $"{PayrollDatabase.SeedOfficerUsername} / {PayrollDatabase.SeedOfficerPassword}.");
        return 0;
    }
}
