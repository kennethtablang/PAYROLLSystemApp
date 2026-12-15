# Tests

Two tools, both built never to touch the real payroll.

## PayrollChecks: automated regression checks

Runs the app's own services against throwaway databases and prints PASS/FAIL
lines. What it covers today:

- **Transactions:** a failure undoes every write; nested calls join; other work
  waits; a transaction still works after a restore reopens the database.
- **A payroll run end to end:** create, key a timesheet, calculate, submit,
  approve, post, with a loan. Failures are forced at the last step of Calculate
  and of Post, to prove neither leaves a run half-saved or takes a loan
  instalment twice. Also checks that the payroll officer cannot approve, and
  that nobody can approve a run they submitted.
- **SQL backup copies:** a database rebuilt from its `.sql` copy matches the
  original row for row, awkward text and exact decimals included.
- **Policy choices:** each choice in Company & rules and on leave types pays
  the way it says, and its default pays the way the system did before the
  choice existed.
- **Statutory tables:** SSS, PhilHealth, Pag-IBIG and withholding tax
  against figures worked out by hand from the published rules, and the
  contributions on an actual payslip.
- **Leave, adjustment runs and final pay:** credits are spent on approval and
  refunded on cancelling; a correction run pays only the correction; final
  pay's 13th month and SIL conversion.
- **The legacy screen (`Sample.jpg`):** every earning on the client's old
  screen reproduced to the centavo. With the old screen's deductions set as
  fixed contribution amounts, the net pay matches it too (₱7,700.85).
- **The user manual:** the copy shipped with the app turns into the page
  Help & Updates opens, and every link in its Contents lands on a heading.
- **Restoring at the sign-in screen:** a damaged database is detected and
  restored from a backup, from a SQL copy, or from a file brought in from
  elsewhere. The damaged file is kept. Restoring is refused while the database
  is healthy.

Run it after any change to payroll, saving or backups, and before every release:

```powershell
dotnet build PAYROLLSystemApp\PAYROLLSystemApp.csproj -f net10.0-windows10.0.19041.0 -c Debug
dotnet run --project tests\PayrollChecks
```

It ends with `N passed, 0 failed` and exit code 0, or lists what failed and
exits 1.

**Why it cannot touch the real data:** before any app code runs, it switches
on the app's test-data mode (`Services/AppPaths.cs`). That points the database,
the error log and every `Documents\Payroll MS` folder at a new temporary
folder, which is deleted at the end. If the mode does not take, for example
against a Release build where it is compiled out, it stops before doing
anything, with exit code 2.

It is not part of `PAYROLLSystemApp.slnx`, so building, publishing or packaging
the app never builds it.

## Trying the screens on test data

1. Make a small database with two employees at one detachment and this year's
   pay calendar:

   ```powershell
   dotnet run --project tests\PayrollChecks -- seed C:\Temp\payroll-try
   ```

2. Start the **Debug** build with that folder:

   ```powershell
   $env:PAYROLL_TEST_DATA = 'C:\Temp\payroll-try'
   & PAYROLLSystemApp\bin\Debug\net10.0-windows10.0.19041.0\win-x64\PAYROLLSystemApp.exe
   ```

   The window title says **TEST DATA** and names the folder. Sign in as
   `admin` / `Admin@123` or `payroll.officer` / `Officer@123`. Backups and
   exported PDFs go under that folder's `Documents`. Per-PC settings (theme,
   text size, start screen) are still shared with the real app.

3. To drive it from a script, use `tests\ui\uia.ps1`. It presses buttons and
   fills in fields through Windows UI Automation, without moving the mouse or
   taking focus, and works only on a window titled TEST DATA.

Delete the folder when done.
