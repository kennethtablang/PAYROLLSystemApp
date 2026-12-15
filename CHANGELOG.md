# Changelog

What changed in each version. `publish-release.ps1` copies the section for the
version being published into the GitHub release, and the app shows that text
under **Help & Updates → What's new** — so write it for the payroll staff, not
for developers. Name the request each change answers (`REQ-…`).

Format for a new version (newest at the top, heading must be `## <version>`):

```
## 1.2

### Fixed
- Night differential now counts the hour after midnight (REQ-261012-0915).

### Changed
- ...
```

## 1.9

### Added
- **The user manual opens from Help & Updates.** Click **Open the manual**
  at the top of Help & Updates. It opens in your web browser, where Ctrl+F
  searches it and Ctrl+P prints it. The manual comes with the app, so it
  always matches the version you have installed, and it now describes
  version 1.8 and later: the Payroll Officer account, the shorter payroll
  steps, the policy choices, fixed contribution amounts, updates and
  reporting a problem.

### Changed
- **No title line above the app.** The strip at the very top of the window no
  longer repeats "Payroll Management System"; the sidebar already shows it.
  The minimise, maximise and close buttons stay where they were, and the
  taskbar still shows the app's name.

## 1.8

### Added
- **Fixed contribution amounts, per employee.** On the employee form, under
  the government numbers, SSS, PhilHealth and Pag-IBIG can each be switched
  to a fixed monthly amount (employee and employer share) instead of the
  agency's table, as the previous system did. Off for everyone unless you
  turn it on, so nothing changes by itself. The amounts follow the
  contribution schedule in Company & rules, the payslip says the amount is
  fixed, and every change is written to the audit log. A fixed amount below
  the table means remitting less than the law requires, so check with the
  agency or your accountant before using it.

## 1.7

### Fixed
- **A damaged database no longer locks everyone out.** If the payroll data on
  this PC cannot be opened, the sign-in screen now says so and lists the
  backups, newest first, so one can be restored without signing in. The damaged
  file is kept in `Documents\Payroll MS\Damaged`, not deleted. A backup on a USB
  drive or from another PC can be chosen too.
- **Status colours are readable in dark mode.** Green, amber and red text
  (Open, Posted, Pending, error and success messages, leave balances) and the
  indigo "Approved" were the light-mode shades, too dark to read on the dark
  background. Dark mode now uses lighter versions. Light mode is unchanged.
  Rows already on screen pick up a theme change the next time their list loads.
- **Locking a pay period now freezes everyone's attendance in it.** Before,
  an employee whose own pay frequency differed from the calendar's could still
  have days changed inside a locked cut-off.

### Added
- **Three payroll policies are now choices, not fixed rules.** Each one starts
  on what the system already did, so nothing changes until someone picks
  differently.
  - **Payroll Setup → Company & rules → "If an employee's own pay frequency is
    different":** pay them on the calendar with no warning (as before), pay
    them and flag the payslip for review, or don't pay them until it is
    corrected.
  - **Payroll Setup → Company & rules → "Who accrues it"** (5Days Inc.):
    everyone (as before), or daily- and hourly-paid only. Monthly staff left
    out keep their service incentive leave as credits, and final pay converts
    what is unused.
  - **Leave → Leave types → "Prorate for someone hired during the year":**
    per leave type. On, someone hired in September gets 4 of 12 months'
    credits; off (as before), the full year's.

### Changed
- **Fewer clicks from new run to posted payslips.**
  - **New run** goes straight to that run's timesheet after **Create**.
  - **Save & calculate** on Timesheets saves the sheet and recalculates the run
    there, showing gross, net and anything flagged. No trip back to Payroll Runs
    to press Calculate.
  - **Submit for approval** is now on the Timesheets screen too. It saves
    anything unsaved first.
  - On Approvals, **Approve & post** does both with one confirmation. Whoever
    submitted a run still cannot approve it.
  - Posting opens the whole run's payslips as a PDF for printing straight away.
- **Every backup now also has a SQL copy.** Beside each `.db3` backup there is
  now a `.sql` file: the same data as plain text that any SQLite tool can read.
  If a backup file is ever damaged, Restore rebuilds the database from its SQL
  copy instead.
- **Regression checks are back in the repository.** `tests/PayrollChecks`
  runs a payroll from creation to posting, plus transactions, SQL backups,
  sign-in recovery and the three policy choices, all on throwaway data
  (74 checks). See `tests/README.md`.

## 1.6

### Fixed
- **Fewer sudden closes.** An unexpected error now shows a message and the app
  stays open, instead of the window disappearing. This covers opening a screen,
  the sign-in screen, and errors inside buttons and lists.
- **No more half-saved payroll.** Calculating, posting and discarding a run,
  creating a run, saving a timesheet sheet, deciding or cancelling leave, and
  saving an employee now save completely or not at all. Before, an error part
  way through could leave a run with no payslips, or move loan balances without
  closing the run, so a second Post took the instalment twice.
- **Opening the app twice no longer runs two copies.** The second click brings
  the window that is already open to the front. Two copies at once could fail
  with "database is locked" in the middle of work.

### Changed
- **Errors are now recorded on this PC.** When something goes wrong, the details
  are saved, and they go with every request file from **Help & Updates**. So
  when you report a problem, the developer can see exactly what happened.

## 1.5

### Changed
- **Updates download by themselves.** When a new version is published, the app
  downloads it in the background while you work. Installing still waits for an
  administrator to choose **Install**, which backs up the database first.
- **The blue update bar is gone.** Updates now live behind the **ⓘ** button in
  the top bar. A red dot shows when a new version is downloading or ready. A thin
  line along the bottom of the top bar shows download progress. Click **ⓘ** to
  see the status and to **Install**, **Cancel download** or **Check now**.

## 1.4

### Fixed
- **File leave:** the empty purple bar under *Half day* is gone. The bar now
  appears only once an employee and leave type are chosen, showing how many
  working days the leave uses and how many remain.
- **Dark mode:** purple text was too dark to read on dark backgrounds. Tabs
  (such as *Requests · Balances · Leave types*), role names in **User
  Accounts**, the badges in **Payroll Setup**, **Employees** and other
  screens, and *Forgot password?* on the sign-in screen are now a lighter
  purple in dark mode. Light mode is unchanged.

## 1.3

### Fixed
- **Dark mode is dark everywhere.** Dropdown lists, date-picker calendars,
  switches, "Are you sure?" messages and the window's title bar used to follow
  the Windows setting instead of **Settings → Theme**, so they could stay light
  in dark mode (or dark in light mode). They now follow the app's theme.
- Selected rows in **Payroll Runs**, **Approvals**, **Payslips** and
  **Reports**, report total rows, flagged rows and report warnings no longer
  show a light background with unreadable text in dark mode.
- Net pay in a run's employee list is readable in dark mode.
- Switches that are on keep their white knob after changing the theme, and
  show it in light mode too.
- **New employee / Edit employee:** the date boxes (birth date, date hired,
  regularised) were cut off and looked split in two, and the birth date and
  regularised boxes sat lower than the fields beside them. The on/off switch
  for those two dates now sits beside the box. The **Notes** box shows its full
  height instead of one clipped line.
- The same date-box fix applies to every date and time field in the app, and
  the **Details** box under **Help & Updates → Report a problem** shows its
  full height.
- Forms no longer leave an empty gap under a field that has no error.

## 1.2

### New
- **Payroll Officer** accounts. An administrator can now choose *Payroll
  Officer* as the role in **User Accounts**. A Payroll Officer enters
  timesheets, attendance and leave, computes payroll runs, and opens payslips
  and reports. They cannot change employees, detachment rates or Payroll
  Setup, and they cannot approve a run. Accounting and Administrator accounts
  work the same as before.
- **Updates announce themselves.** While the PC is connected to the internet,
  the app looks for a new version every half hour (and again soon after the
  internet comes back). When one is found, a blue strip appears at the top:
  click **Download** to fetch it while you keep working, then an administrator
  clicks **Install** when it is a good moment. Nothing is downloaded or
  installed until someone chooses to. If the internet drops during the
  download, it carries on by itself once the connection is back.
- **Notes** box at the bottom of each employee's record, for anything the
  record has no field for yet. It holds about 400 words, keeps line breaks,
  and shows a word count as you type. Notes are never printed on payslips or
  reports.

### Fixed
- Editing an archived employee (from the **Archived** filter) no longer
  restores them to the lists by accident.

## 1.1

### New
- **Help & Updates** screen. The app checks for a new version every time
  someone signs in and shows "Update available" at the top. An administrator
  clicks **Back up and install**. The app backs up the database, installs the
  new version and opens again. Nothing needs to be downloaded or sent by hand.
- **Report a problem or request a change** form under Help & Updates. It saves
  one zip file (with a reference such as `REQ-261006-1430`) to send to the
  developer by Messenger, e-mail or Google Drive.

### Note
- This is the last version that has to be installed by hand. Later versions
  arrive through Help & Updates.

## 1.0

- First version installed at the company.
