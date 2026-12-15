# Payroll Management System — Tutorial and Complete Workflow

This guide walks through the Payroll Management System from the first sign-in to a posted payroll, its payslips and its government reports. **It describes version 1.8** (December 2026). Your version is shown at the bottom right of the window; **Help & Updates → What's new** lists what changed in each version.

Part 1 explains the three kinds of account. Part 2 is the one-time setup. Part 3 is the routine you repeat every cut-off. The later parts cover special runs, year-end work, administration (including updates and reporting a problem) and troubleshooting.

> **Opening this manual:** in the app, go to **Help & Updates** and click **Open the manual**. It opens in your web browser, always for the version you have installed. **Ctrl+F** searches it and **Ctrl+P** prints it.

---

## Contents

1. [How the system is organised](#1-how-the-system-is-organised)
2. [First sign-in](#2-first-sign-in)
3. [One-time setup](#3-one-time-setup)
4. [The cut-off workflow (every pay period)](#4-the-cut-off-workflow-every-pay-period)
5. [Special runs: 13th month and final pay](#5-special-runs-13th-month-and-final-pay)
6. [Year-end and archiving](#6-year-end-and-archiving)
7. [Administration](#7-administration)
8. [Rules worth knowing](#8-rules-worth-knowing)
9. [Troubleshooting](#9-troubleshooting)
10. [Quick reference](#10-quick-reference)

---

## 1. How the system is organised

### 1.1 The three accounts

The system has three roles.

| Role | What it is for | What it **cannot** do |
|---|---|---|
| **Administrator** | Owns the system and approves what gets paid. | Nothing is withheld. |
| **Accounting** | Sets up and prepares payroll: employees, detachments and their rates, Payroll Setup, timesheets, attendance, leave, runs, payslips and reports. | Approve or post a run, manage user accounts, read the audit log, back up or restore data. |
| **Payroll Officer** | Keys and computes payroll: timesheets, attendance, holidays, leave, loans and standing deductions, payroll runs, payslips and reports. | Everything Accounting cannot do, and also change employees, departments, detachments, detachment rates or Payroll Setup. |

**Accounting and the Payroll Officer prepare; the Administrator approves.** The system also refuses an approval from the same person who submitted the run. That separation is the company's segregation of duties, so keep the accounts with different people.

The Payroll Officer is narrower on purpose: **whoever keys the hours does not set the rate they are multiplied by.** Where the Dashboard points a Payroll Officer at something they cannot open, such as a missing detachment rate, it says *Ask Accounting…* instead of showing a button.

### 1.2 The screen layout

After sign-in you see a fixed sidebar on the left, a top bar with the page title, the **ⓘ** button (version and updates, see 7.5), a live clock and **Sign out**, and a footer showing who is signed in and the version number. The sidebar lists only the sections your role can open, each with an icon. At the bottom of the sidebar, **Settings** holds the theme, your account and password, printing choices and the screen you start on (7.4), and **Help & Updates** holds this manual, updates, release notes and the problem-report form (7.5, 7.6).

The **Dashboard** opens first, unless you chose another start-up screen in **Settings**. Its **Needs attention** list shows what is waiting on you, each item with a button to the screen that deals with it. Amber items stop a payroll from being paid; blue ones are reminders.

| Item | Shown to |
|---|---|
| Runs waiting for approval, approved runs not yet posted | Administrator |
| Detachments with guards but no daily rate in force today | Everyone |
| Draft runs in progress: not calculated, flagged for review, or ready to submit | Everyone |
| A cut-off that has closed with no payroll run yet (amber from three days before its pay date) | Everyone |
| No pay calendar for this year, or (in December) none yet for next year | Everyone |
| Runs with the Administrator | Accounting, Payroll Officer |
| Leave requests waiting for a decision | Everyone |
| No backup since the last posted run, or a scheduled backup due | Administrator |

Above the list are headline figures: active employees, draft runs, runs awaiting approval, the last posted run, and the last backup (Administrator) or last sign-in (the other roles).

| Group | Section | Administrator | Accounting | Payroll Officer |
|---|---|:-:|:-:|:-:|
| MAIN | Dashboard | ✓ | ✓ | ✓ |
| PAYROLL | Employees | ✓ | ✓ | — |
| | Departments & Positions | ✓ | ✓ | — |
| | Detachments | ✓ | ✓ | — |
| | Time & Attendance | ✓ | ✓ | ✓ |
| | Timesheets | ✓ | ✓ | ✓ |
| | Leave | ✓ | ✓ | ✓ |
| | Payroll Setup | ✓ | ✓ | — |
| | Payroll Runs | ✓ | ✓ | ✓ |
| | Approvals | ✓ | — | — |
| | Payslips | ✓ | ✓ | ✓ |
| | Reports | ✓ | ✓ | ✓ |
| ADMINISTRATION | User Accounts | ✓ | — | — |
| | Audit Log | ✓ | — | — |
| | Backup & Archive | ✓ | — | — |
| SYSTEM | Settings | ✓ | ✓ | ✓ |
| | Help & Updates | ✓ | ✓ | ✓ |

### 1.3 The workflow at a glance

```
 ONE-TIME SETUP (Accounting)                      EVERY CUT-OFF                  (who)
 ──────────────                                   ─────────────
 Replace the default passwords                    1. Create a payroll run        (preparer)
 Company profile & payroll rules                     → opens its timesheet
 Pay calendar                                     2. Key timesheets / attendance (preparer)
 Earnings, deductions, premium & statutory        3. Record leave, loans, standing
 Departments, positions, work schedules              deductions                  (preparer)
 Detachments + daily rates                        4. Lock the pay period, optional
 Holidays, leave types                            5. Save & calculate, review    (preparer)
 Employees                                        6. Adjust, then Submit         (preparer)
 User accounts (Administrator)                    7. Approve & post              (Administrator)
                                                     → the payslip PDF opens
                                                  8. Reports                     (anyone)
                                                  9. Back up                     (Administrator)

 "Preparer" means Accounting or the Payroll Officer.
 AFTER POSTING: corrections go on an Adjustment run for the same pay period (Part 5.1).
```

---

## 2. First sign-in

### 2.1 The seeded administrator

A brand-new, empty database comes with two accounts:

| Username | Password | Role |
|---|---|---|
| `admin` | `Admin@123` | Administrator |
| `payroll.officer` | `Officer@123` | Payroll Officer |

These are created only when the database has no accounts at all, so an installation that is already in use never gains them through an update.

> ⚠️ **Change both passwords after the first sign-in** with **Settings → My account → Change password** (2.3). The system does not force it. Keep the new passwords somewhere safe. If the only administrator forgets theirs, nobody can issue a reset.

### 2.2 Signing in

1. Enter your **username or e-mail** and your **password**.
2. Click **Sign in**.

What else to expect:

- **Five wrong passwords in a row lock the account for 15 minutes.** An administrator can unlock it sooner from **User Accounts → Unlock**.
- **Forgot password?** No self-service reset exists. Ask the administrator for a temporary password.
- **Sessions do not time out.** You stay signed in until you click **Sign out**, or until an administrator restores a backup (which signs everyone out).
- Every sign-in, success or failure, goes to the audit trail.
- **If the payroll data on this PC is damaged**, the sign-in screen says *The database can't be opened* and offers to restore a backup instead. See 7.3.
- **Opening the app a second time** does not start a second copy. It brings the window that is already open to the front.

### 2.3 Changing your own password

1. Open **Settings** and, under **My account**, click **Change password**.
2. Enter your current password, then the new one twice. A checklist under the new password shows which rules it meets.
3. Click **Save password**. **Cancel** takes you back to Settings.

The new password must differ from the old one and cannot be `Admin@123`.

### 2.4 Creating the other accounts (Administrator)

1. Open **User Accounts** and click **+ New account**.
2. Fill in the **username**, **e-mail address** and **full name**, then choose the role: **Accounting** or **Payroll Officer** (1.1). Name accounts after the job, such as `accounting` or `payroll.officer`, rather than after a person, so the account can pass to someone else.
3. Type an **initial password** or click **Generate**. A password needs at least 8 characters with an upper case letter, a lower case letter, a digit and a special character.
4. Click **Create account** and give the password to the account holder. Ask them to replace it with a password of their own from **Settings → My account → Change password**.

---

## 3. One-time setup

Do these steps in order, because each one feeds the next. Accounting (or the Administrator) can do all of them. The Payroll Officer can do only Steps 6 and 7, holidays and leave types. Most start with sensible seeded values, so this is mostly **review and correct**, not typing from scratch.

### Step 1 — Company profile and payroll rules

**Payroll Setup → Company & rules**

**Company profile.** This is printed on every payslip and report. Enter the registered name, trade name, address, employer TIN and RDO code, the SSS, PhilHealth and Pag-IBIG employer numbers, a contact number and e-mail, and the authorised signatory. Click **Save company profile**.

**Payroll rules.** Review each rule, then click **Save payroll rules**. The paper reports print on is set separately, in **Settings → Printing and exports** (7.4).

| Setting | Meaning |
|---|---|
| Pay frequency | Generates the pay calendar and picks the withholding-tax table. |
| Working-days factor | **313** = a monthly salary already covers regular holidays. **261** = weekdays only. **365** = every day. |
| Standard hours a day | 8 (Art. 83). Anything beyond is overtime. |
| Cut-off closes (days early) / Pay date (days after) | Lay out the calendar that *Generate year* creates. |
| Where a month's contributions are taken | Which run(s) in the month take SSS, PhilHealth and Pag-IBIG. |
| Settle the year's tax on the final run | Year-end tax adjustment (RR 11-2018). Leave it on. |
| Pay unworked regular holidays | Art. 94, for daily-paid staff. |
| Flag a negative net pay for review | Stops a run that would pay less than zero. |
| If an employee's own pay frequency is different | A run pays at the calendar's frequency above, but each employee record also has a pay frequency. This decides what happens when the two disagree. **Pay them on the calendar, no warning** (the default, and how earlier versions worked). **Pay them on the calendar, and flag the payslip** for review. **Don't pay them until it is corrected**: the run shows a blocker naming the employee. |
| Accrue service incentive leave into every payslip | The legacy **5Days Inc.** column. Pays 5 ÷ 365 of a day's rate for each day rendered. **Do not** also convert SIL to cash at separation, or the same leave is paid twice. |
| Who accrues it | Who is paid 5Days Inc.: **Everyone** (the default), or **Daily- and hourly-paid only, not monthly staff** (Art. 95). Monthly staff left out keep their service incentive leave as credits instead, and final pay converts whatever is unused to cash. |

### Step 2 — Pay calendar

**Payroll Setup → Pay calendar**

1. Choose the **year** and click **Generate year**. This creates every pay period from the payroll rules.
2. Open any period with **Edit** if you need to change it. Each period has four date fields:
   - **Period starts / ends:** the days being paid for.
   - **Cut-off from / to:** the attendance the run is allowed to read.
   - **Pay date:** when the money lands. **The pay date decides which statutory tables and which detachment rates apply.** A period paid in January uses January's tables even when it covers December.

**Period states.** Each period is **Open**, **Locked** or **Closed**.

| State | How it gets there | What it means |
|---|---|---|
| **Open** | Every new period starts here. | Attendance inside the cut-off can be entered and corrected. |
| **Locked** | Click **Lock** on the period once the cut-off's attendance is complete. | Attendance inside the cut-off is frozen for employees paid at that frequency. Until someone clicks **Reopen**, nobody can change or remove a day, approve overtime or fill in missing days. |
| **Closed** | Set automatically when a **regular** run for the period is posted. | No further **regular** run can be created for it. Adjustment, 13th-month and final-pay runs can still be created (see Part 5). |

**Reopen** on a *locked* period lets its attendance be corrected again. **Reopen** on a *closed* period has one use: paying someone the posted run left out, by letting you create a second regular run for them. It does **not** unlock the days the posted run paid, and it does not change a posted payslip.

### Step 3 — Earnings, deductions, premium and statutory tables

**Payroll Setup → Earnings & deductions**

Review the seeded pay components. The system's own components (basic pay, OT Regular/Sunday/Holiday, 5Slip, SSS and others) have a fixed code, category and method. You can change their name and tax treatment only.

To add a company-specific allowance or deduction, click **+ New** and set:

| Flag | Meaning |
|---|---|
| Taxable | Earnings only. The amount enters the withholding base. |
| Counts towards SSS and Pag-IBIG | Earnings only. Added to monthly compensation for the contribution tables. |
| Counts towards 13th month pay | Earnings only. PD 851 counts basic salary only. |
| Paid every period | Earnings only. The amount is applied automatically without being asked for. |
| Reduces taxable income | Deductions only. Taken off before tax is computed. |
| Carries an outstanding balance | Deductions only. Makes it a **loan** type, decremented until the balance is zero. |

Components are **retired, never deleted**, so a payslip already issued keeps its meaning.

**Payroll Setup → Premium rates.** This is the DOLE matrix (overtime, rest day, special and regular holiday, night differential). These are the statutory minimums. Changing a rate that is already in force creates a new row with a later effective date. It never overwrites the old one.

**Payroll Setup → Statutory tables.** SSS, PhilHealth, Pag-IBIG and withholding tax.

> ⚠️ The seeded figures were current when the software was written. **Check them against the latest SSS, PhilHealth, Pag-IBIG and BIR circulars before the first live run.** To enter a new circular, add a new schedule with a later effective date. Do not edit a table that is already in force.

### Step 4 — Departments, positions and work schedules

**Departments & Positions**

- **Departments:** the organisational units. Retire unused ones; they are never deleted.
- **Positions:** tick **Managerial or supervisory** only for Art. 82 staff. They earn **no** overtime, night differential or premium pay.
- **Work schedules:** shift start and end, unpaid break, grace period and working days. A day left unticked is a **rest day**. Attendance needs a schedule to measure lateness and overtime.

> The grace period is all-or-nothing. With 15 minutes' grace, 08:10 is on time, but 08:20 counts as **20** minutes late, not 5.

### Step 5 — Detachments and daily rates

**Detachments**

A detachment is a client post, and it is where a guard's daily rate comes from.

1. Click **+ New** and enter the **code** (e.g. `AYL-7`), **name**, optional **client** and **group code**, **region** (NCR, CAR, I, II, III, IV-A, MIMAROPA or V), **location** and notes. Click **Save detachment**.
2. Select the detachment and click **+ Post rate**. Enter the **daily rate**, the **effective from** date and, optionally, the wage order. Click **Post rate**.

Rules:

- **One code, one daily rate.** A post that pays two rates is two codes, which is how the client's sheet is written.
- **Rates are posted, never edited.** A run uses the rate in force on its **pay date**. You can enter next quarter's wage order today without changing this cut-off's pay.
- Posting a second rate on the same date **corrects** the first one.
- **Withdraw** removes a rate posted by mistake. Posted runs keep their figures. A run recalculated afterwards uses the previous rate, or shows a blocker if there is none.
- A detachment showing *"No rate posted — payroll cannot be computed for this post"* will block every run that includes its people.

### Step 6 — Holidays

**Time & Attendance → Holiday calendar**

Fixed-date holidays are seeded. Movable ones must be added each year as they are proclaimed: Holy Week, the Eid festivals and National Heroes Day. To add one, click **+ New holiday**, choose the type and click **Save holiday**:

- **Regular holiday:** 2.00× for hours worked, and paid even when not worked.
- **Special non-working day:** 1.30× for hours worked, and nothing when not worked.

### Step 7 — Leave types

**Leave → Leave types**

Review the seeded types (vacation, sick, service incentive leave and others). For each type, set the **annual credits**, **Paid**, **Accrues monthly** (for SIL) and **Convertible to cash**. An unpaid type must have zero credits.

**Prorate for someone hired during the year** appears for types granted whole on 1 January (not those that accrue monthly). With it on, someone hired in September gets the credits for the 4 months left, not the full year's. Off is the default, and gives the full year as earlier versions did.

### Step 8 — Employees

**Employees → + New employee**

| Block | Key fields |
|---|---|
| Identity | Employee number, name, sex, civil status, birth date, contact details, emergency contact. |
| Employment | Date hired, employment status, department, position, **detachment**, supervisor, **work schedule**. |
| Compensation | Pay type, basic rate, pay frequency, monthly allowance, **Minimum wage earner** (RA 9504 tax exemption). |
| Government IDs | SSS, PhilHealth, Pag-IBIG MID and TIN. Stored as digits only, so a duplicate is caught. Also the exemption switches for each agency, and the **fixed contribution amounts** (below). |
| Bank | Bank and account number, used for the disbursement file. Masked in lists. |
| Notes | Anything the record has no field for yet, up to about 400 words. Never printed on payslips or reports. |

**Where the rate comes from:**

- An employee **assigned to a detachment** is paid the detachment's posted daily rate.
- Switch on **Pay this employee their own rate** to use the basic rate on the employee record instead. Head-office staff with no detachment always use their own rate.

**Fixed contribution amounts (optional)**

Normally SSS, PhilHealth and Pag-IBIG are read from the agency tables in **Payroll Setup → Statutory tables**, which follow the law and change when a new circular is entered. The previous system instead deducted a set amount per employee. To do the same, switch on **Fixed SSS**, **Fixed PhilHealth** or **Fixed Pag-IBIG** on the employee's record and enter:

- **Employee, a month:** the employee's share for a whole month.
- **Employer, a month:** the company's share. For SSS this includes EC; nothing is added to it.

Each agency is switched separately, so SSS can be fixed while Pag-IBIG still follows the table. Things to know:

- **Off for everyone by default.** Nobody's deductions change until someone switches a fixed amount on.
- **The amounts are a month's worth** and follow *Where a month's contributions are taken* in Company & rules, exactly as table figures do. With the whole month on the last run, a fixed SSS of ₱300 is ₱300 on the second cut-off. To take ₱300 on **every** cut-off, enter ₱600 and set contributions to be split evenly.
- The payslip line reads *Fixed amount of ₱… a month, set on the employee record*, and the remittance reports include the amounts as deducted.
- Every change is written to the audit log with the amounts.
- Saving is refused if an agency is switched to both **Exempt** and **Fixed**, if an amount is negative, or if both amounts are zero. To deduct nothing, use **Exempt**.

> ⚠️ **A fixed amount below the table means remitting less than the law requires.** Check with SSS, PhilHealth, Pag-IBIG or your accountant before using it, and review the amounts whenever a salary or a circular changes.

**Importing many employees at once (Employees → Import…)**

Use this to load a whole roster from a spreadsheet instead of typing each record.

1. Click **Import…**. The first time, click **Save a blank template with every heading**. It saves and opens `Employee import template.csv` in `Documents\Payroll MS\Imports`. Fill it in Excel and save it as CSV or Excel Workbook (.xlsx).
2. Click **Choose file…** and pick the file. A **preview** appears. **Nothing has been written yet.**
3. Check the preview:
   - **Columns read** shows which heading went to which field. If a heading was read as the wrong field, rename it in the file and choose it again.
   - **Rows** lists each line as *New*, *Update*, *No change* or *Rejected*, with rejected rows first and the reason beside each one.
4. Click **Import N row(s)**. Rejected rows are skipped and the others are saved. Click **Save report** to keep a text file of the outcome.

Rules:

- **Only Employee No and a name are required.** Use Last Name and First Name, or a single Employee Name column written *Surname, Given*.
- **An Employee No that already exists updates that employee**, so you can correct a file and import it again. On an existing record, only the columns in the file are changed. A file with just numbers, names and contact numbers changes contact numbers and nothing else. Detachment, own-rate switch and archive state are kept.
- **Department, Position and Detach Code must already exist.** They are matched by name or code. A row naming an unknown detachment is rejected rather than imported without one, because the guard would otherwise be paid their own rate without anyone noticing.
- Dates may be day-first or month-first, but the whole file is read one way. If the file cannot tell which, a warning says day-first was assumed.
- Employment status: Probationary, Regular, Contractual, ProjectBased, PartTime, Seasonal or Consultant. Pay type: Monthly, Daily or Hourly. Minimum Wage: Yes or No.
- Government IDs are checked the same way as on the form, including the duplicate check. A duplicate found only when saving is reported as rejected in the final result.

Other actions in the employee list:

- **History** shows the salary rate history. Every rate change asks for a reason.
- **Separate** records a resignation, end of contract or retirement with an effective date. The employee is left out of runs for later periods. **Reinstate** reverses it.
- **Archive** is the system's "delete". It hides the record from lists and new runs, but keeps every payslip and report. A hard delete does not exist, because paid and filed records depend on the row. **Restore** brings an archived record back.

---

## 4. The cut-off workflow (every pay period)

```
Draft ──Calculate──► Draft (computed) ──Submit──► For approval ──Approve & post──► Posted
  │                                                  │
  └──Discard──► Cancelled                            └──Return to draft──► Draft
```

*Approve & post* does both steps with one confirmation. A run stays **Approved** (not yet posted) only if posting fails after the approval; **Post** then finishes it.

### Step 1 — Create the run (Accounting or Payroll Officer)

**Payroll Runs → + New run**

1. Choose the **pay period**. The window picks the period whose cut-off closed most recently, which is normally the one about to be paid. Check it before you continue.
2. Choose the **kind of run**. **Regular** is the normal kind. See [Part 5](#5-special-runs-13th-month-and-final-pay) for the others.
3. Choose which employees to include. Everyone available starts ticked. Each name shows the person's detachment code, or *head office*.
   - **All** / **None** tick or untick everybody.
   - **Tick one detachment** ticks only the people at the detachment you pick. Use it to make one run per client sheet.
4. Add optional remarks and click **Create run**.

A **Regular** or **Final pay** run opens **Timesheets** on the new run straight away, ready for Step 2. The run starts as a **Draft**. You can recalculate or discard a draft as often as you need; nothing outside the run changes.

**The list of people on a run is fixed when the run is created.** You cannot add names later. If you left someone out:

- **Before posting:** discard the draft and create it again with everyone ticked. Or create a second **Regular** run for the same period with only the missing people ticked. Nobody can be on two regular runs for the same period.
- **After posting:** the period is closed. Go to **Payroll Setup → Pay calendar**, click **Reopen** on the period, then create a regular run for the missing people only.

> **One run per client, or one run for everybody?** Either works. Several regular runs can share a pay period, as long as nobody is on two of them. **But posting a regular run closes the period.** If you post client runs one at a time, create all of them before you post the first.

### Step 2 — Key the hours

Detachment staff and head-office staff are entered in different places.

#### 2a. Detachment staff: Timesheets

The client sends a printed cut-off sheet with period **totals** per person, not daily punches. Key those totals exactly as written.

1. Creating the run already opened its timesheet. To come back to it later, select the draft run on **Payroll Runs** and click **Key timesheets**. You can also open **Timesheets** from the sidebar and choose the run under **PERIOD COVERED**. Only **draft regular and final-pay runs** are listed. 13th-month and adjustment runs pay no hours, so they have no timesheet.
2. The people **on this run** are banded by detachment code. If a guard is missing, they were not ticked when the run was created, so the run will not pay them. Click a person to open their card and enter:

| Column | Enter | Paid as |
|---|---|---|
| **# of Days** | Days worked | days × daily rate |
| **Regular OT** | Hours | Full OT multiplier (1.25×) |
| **Special hol. OT** | Hours | The **+0.30** increment only, because the day is already in # of Days |
| **Legal hol. OT** | Hours | The **+1.00** increment only, for the same reason |
| **Night shift** | Hours | Night differential (0.10×) |
| **Late** | Peso amount | Taken off gross |
| **Company loan** | Peso amount | Deduction. **Replaces** that period's loan amortisation. |
| **Note** | Optional, e.g. *UNIFORM*, *NO ATM* | — |

3. The card shows a running **Gross income** and **Less company loan**. This is not take-home pay yet: SSS, PhilHealth, Pag-IBIG and tax come off when the run is calculated.
4. Click **Save & calculate**. It saves the sheet and recalculates the run on the spot, and the status line shows the run's gross and net and anything flagged. You do not need to go back to Payroll Runs to press Calculate. **Discard changes** throws away unsaved edits, and **Clear** empties one person's figures.
5. When the whole sheet is right, click **Submit for approval** on the same screen (Step 5). It saves anything unsaved first.

If you switch to another run or another screen with unsaved figures, the system asks whether to **Save them**, **Discard them** or **Stay here**. If a figure is wrong and cannot be saved, you stay on the sheet with your figures intact.

A timesheet **replaces** attendance for that employee in that run. It belongs to the run, so a discarded run's figures never carry over into a new one.

> **Worked example, from the legacy screen.** Asadon, Mary Grace, detachment CS75, ₱600/day, 16–31 Aug: 13 days = 7,800.00; special holiday OT 16 h = 360.00; legal holiday OT 8 h = 600.00; night 1 h = 7.50; 5Days Inc. (computed) = 106.85; late = 27.50. Gross comes to **8,846.85**, matching the legacy system exactly.
>
> The legacy screen's deductions were fixed amounts: SSS 300, PhilHealth 96, Pag-IBIG 200, plus a company loan of 550. With those entered as **fixed contribution amounts** (Part 3, Step 8), net pay is **7,700.85**, again matching exactly. With the agency tables instead, SSS (775.00) and PhilHealth (391.25) are higher on a ₱600 daily rate, so net pay is lower.

#### 2b. Head-office staff: Time & Attendance

**Time & Attendance → Daily board.** Move between days with ◀ / ▶ / **Today**. For each person, enter the **time in and out** (and the break, if it was punched), or tick **Did not report**. The system works out hours, lateness, undertime, night differential and overtime from their work schedule.

- **Fill in the day** / **Fill in the cut-off** create the *missing* days only. Rest days and holidays are classified from the schedule and calendar, but **every other generated day is recorded as an absence until you enter punches on it**. It does not pre-fill time in and out. Use it so that nobody's days are forgotten, then enter the punches. A monthly-paid employee left with blank generated days has absences deducted, and can end up with a negative net pay.
- **Timesheet** tab: review one employee's cut-off. Overtime has to be **approved** here (*Save approval*) before it is paid.
- Only days that have already happened can be recorded.
- A day inside the cut-off of a **locked** pay period cannot be changed, and the message names the period. **Fill in the cut-off** skips those days and reports how many it skipped. A day already paid by a **posted** run is locked permanently. To correct its pay, use an Adjustment run.
- A correction needs a reason. It is stamped on the entry and written to the audit log.
- Change the **Rest day** switch when someone worked on a day other than their usual rest day.

### Step 3 — Leave, loans and standing deductions

**Leave → Requests**

- **+ File leave** records a request (dates, half day, reason). Filing does not use up any credits yet.
- **Decide** opens the request. **Approve** uses up the credits and marks the days as leave in attendance, so payroll pays them. **Reject** needs a remark. **Grant it as unpaid leave** is the only way to approve more days than the employee has credits for.
- Nobody may approve their own leave.
- **Leave → Balances → Adjust** adds or removes days, for example leave carried over from last year. Carry-over is always a manual adjustment with a reason.

**Payroll Runs → Loans & advances.** Record an SSS, Pag-IBIG or company loan: the amount borrowed, the amount taken each period and the first date it is taken. The instalment repeats until the balance reaches zero, and the last one takes whatever is left. **Balances only go down when a run is posted**, never on recalculation.

**Payroll Runs → Standing deductions.** Use this for flat amounts that end on a date rather than when a balance runs out: insurance premium, performance bond, processing fee. The full amount is taken **every** period. It is never split across the month's runs.

### Step 3a — Lock the pay period (Accounting, optional)

The pay calendar is in Payroll Setup, which the Payroll Officer cannot open, so Accounting or the Administrator locks and reopens periods.

**Payroll Setup → Pay calendar →** **Lock** on the period.

Lock the period once every day of the cut-off has been entered and checked. After that, nobody can change the attendance the run is computed from. This matters most for head-office staff paid from Time & Attendance. Timesheets belong to the run, so locking does not affect them. To correct a day after locking: click **Reopen**, make the correction, lock the period again and recalculate.

### Step 4 — Calculate and review (Accounting or Payroll Officer)

**Save & calculate** on Timesheets already did this. For head-office staff, or to recalculate after changing leave, loans or attendance: **Payroll Runs** → select the run → **Calculate**.

The run lists every employee with gross, deductions and net pay. Click **Payslip** on a row to see the itemised lines. If anything cannot be priced, such as a missing detachment rate or a missing tax table, the run lists it as a **blocker** naming the fix.

If you find a mistake, correct it at the source (timesheet, attendance, leave, loan or employee record) and click **Calculate** again.

**Calculate** is for checking figures as you go. You do not need to press it before submitting, because **Submit** always recalculates first.

A payslip can also be **flagged for review**, for example when net pay is negative, or when an employee's own pay frequency differs from the run's and Company & rules is set to flag it. A flagged payslip stops the run from being submitted until it is dealt with.

### Step 5 — Adjustments, then Submit (Accounting or Payroll Officer)

- **Adjustment** adds a one-off earning or deduction to one employee, such as a retroactive increase or a refund. The amount is always positive; the **kind** decides whether it adds to or comes off the pay. A **remark is required** and is written to the audit trail.
- **Manual tax override (E-Withtax):** an adjustment coded `WTAX` replaces the computed withholding tax for that employee.
- Adjustments to other system-computed lines are refused, because they would be paid twice.
- When the run is right, click **Submit** on Payroll Runs, or **Submit for approval** on Timesheets. The run is **recalculated first**, so the approver sees figures that match every timesheet, adjustment, leave decision and loan as they stand at that moment, even if something changed after your last Calculate. If any payslip is flagged, the run stays a draft and the flags are listed. Otherwise it moves to **For approval**, and the confirmation shows the final gross and net. **Discard** cancels a draft; its reference number is never reused.

### Step 6 — Approve & post (Administrator)

**Approvals** lists every run waiting for approval.

1. Open the run and check totals and individual payslips (**Payslip** on a row).
2. Choose one:
   - **Approve & post** approves the run and posts it, after one confirmation.
   - **Return to draft** sends it back to the preparer, with a reason that goes to the audit trail.

The person who submitted a run cannot approve it.

Posting:

- locks the attendance for the period and **closes** the pay period;
- decrements loan balances;
- makes the payslips the permanent record and publishes them to **Payslips** and **Reports**;
- saves one PDF of the whole run's payslips and opens it for printing (if **Open files after export** is on in Settings).

> **Posting cannot be undone.** Check the totals and payslips before you click **Approve & post**.

If posting fails after the approval (the message says why), the run stays **Approved** and a separate **Post** button finishes it once the problem is fixed.

After posting, Approvals shows the next steps in one row:
- **Open payslips (PDF) again** reopens the run's payslip PDF.
- **Back up now** goes to Backup & Archive.
- **Reports** goes to the register, remittances and summary.

### Step 7 — Payslips (anyone)

**Payslips** → choose the **year** → pick a pay period and an employee.

- Each payslip shows every line, with **year-to-date** totals.
- **Export PDF** saves one payslip, and **Export whole run** saves one PDF for the whole run. **Open** shows the file.
- Only **posted** runs appear here.
- PDFs print amounts without the ₱ sign, because the built-in PDF fonts do not have it. The header states "All amounts in Philippine pesos (PHP)" instead.

### Step 8 — Reports (anyone)

**Reports** → choose a report and its run or date range → **Export CSV** or **Export PDF** → **Open**.

| Report | Use |
|---|---|
| **Payroll register** | Every employee and every pay line for a run. It **checks its own totals** against the run and says "do not file or pay from this report" if anything disagrees. |
| **SSS contribution report (R-3 / R-5)** | Monthly SSS remittance. |
| **PhilHealth remittance report (RF-1)** | Monthly PhilHealth remittance. |
| **Pag-IBIG remittance report (MCRF)** | Monthly Pag-IBIG remittance. |
| **Withholding tax (BIR 1601-C)** | Monthly tax remittance. |
| **Bank disbursement file** | A generic layout (five fields) that you copy into your bank's upload template. |
| **Payroll summary by detachment** | The client's layout: one line per employee, subtotals per detachment, and the detachment code and name as the last two columns. |
| **Attendance and absences** | Attendance summary for a period. |
| **Annual alphalist** | Year-end BIR alphalist. |

Things to know when reading reports:

- A **remittance month is the pay period's month**, not the pay date's. A cut-off ending 30 September and paid on 5 October counts as September.
- The **payroll summary takes whole cut-offs only**. A run that your date range only partly covers is left out and named in a warning; it is never counted whole or prorated.
- On the payroll summary, **Late sits in the earnings block and comes off gross**, the way the client's sheet does it. So its Gross and Total Deductions differ from the payslip's by exactly the late amount, while Net is the same.
- CSV files open directly in Excel, accented names included.

### Step 9 — Back up (Administrator)

**Backup & Archive → Back up now** after every posted run, even if automatic backups are on.

---

## 5. Special runs: 13th month and final pay

Create these the same way as a regular run. Pick the kind under **KIND OF RUN** in the **+ New run** window.

| Kind | What it does |
|---|---|
| **13th month** | Pays the PD 851 entitlement (basic salary ÷ 12). Up to ₱90,000 is tax-exempt and the excess is taxed. **No** contributions or loan instalments are taken. |
| **Final pay** | For a separated employee. Adds unused convertible leave paid out as cash and a prorated 13th month, and settles the year's tax. |
| **Adjustment** | Corrects a cut-off that has already been paid and posted. It pays **only the one-off adjustments entered on it**. See 5.1. |

**All three kinds can be created on a closed pay period.** Only a second *regular* run is refused. So, for example, you can run the 13th month on December's second cut-off after that cut-off's regular payroll has been posted.

The approve → post sequence is the same as for a regular run.

### 5.1 Correcting a posted payroll with an Adjustment run

Use this when a posted payslip was wrong: an underpaid day, a missed allowance or a retroactive increase.

1. **Payroll Runs → + New run.** Choose **Adjustment** under **KIND OF RUN**. The period list now includes closed periods, marked *· closed*. Pick the period being corrected and tick **only the people being corrected**.
2. Select the run. For each person, click **Adjustment** and enter the kind (earning or deduction), the amount, the **Taxable** switch and a remark saying what is being corrected.
3. Click **Calculate**. Each payslip holds the adjustments and nothing else. There is no basic pay, 5Days Inc., SSS, PhilHealth, Pag-IBIG, loan instalment or standing deduction, because the regular run already paid or took all of those. Taking them again would pay or deduct them twice.
4. Submit, approve and post as usual.

Things to know:

- **Tax.** Withholding comes from the period table applied to the adjustment amount alone, which for a small amount is usually zero. The year's correct tax is settled on the last regular run of the year, which includes this payslip. To withhold a specific amount now, add a `WTAX` deduction adjustment.
- **Everyone on the run needs an adjustment.** Anyone without one is flagged, and the run cannot be submitted. Enter their adjustment, or discard the run and create it again without them.
- **Each person can be on only one adjustment run per period.** To correct the same person twice, put both adjustments on that one run.
- **To recover an overpayment**, put a *deduction* adjustment on the person's **next regular run**. On an adjustment run, a deduction by itself gives a negative net pay, which is flagged and stops the run from being submitted.

---

## 6. Year-end and archiving

1. **Year-end tax.** With *Settle the year's tax on the final run* switched on, the last regular run of the year trues up each employee's withholding against the annual table.
2. **Annual alphalist.** Produce it from **Reports**.
3. **Next year's calendar.** **Payroll Setup → Pay calendar → Generate year** for the new year, then add the new year's movable holidays.
4. **Leave carry-over.** Enter any carried-over leave through **Leave → Balances → Adjust**.
5. **Archive a closed year** (Administrator). In **Backup & Archive → Payroll years**, **Archive** saves a closed year to the Archive folder. **Remove** takes it off the live database, and is only offered once the year has no open runs and is past the retention period set under *Keep years online*.

---

## 7. Administration

### 7.1 User accounts

In **User Accounts**:

- **+ New account** creates an Administrator, Accounting or Payroll Officer account (2.4).
- **Edit** changes a user's name, e-mail or role, or switches off **Account is active**. Deactivating blocks sign-in but keeps the account's history.
- **Reset** issues a **temporary password**. It is shown **once only** (only its hash is stored), so hand it over straight away. The holder can replace it from **Settings → My account** once signed in.
- **Unlock** clears a lockout before the 15 minutes are up.

### 7.2 Audit log

**Audit Log** records every sign-in, failed attempt, lockout, account change, correction, adjustment, approval, posting and refused action. You can search it by action, actor or detail.

### 7.3 Backup and restore

In **Backup & Archive**:

| Control | Meaning |
|---|---|
| **Back up automatically when due**, **Every (days)**, **Keep** | Automatic backup schedule and how many copies to keep. Manual backups are never removed by the keep count. |
| **Back up now** | Immediate backup. |
| **Restore** | Replaces the **entire** database with the chosen backup. Everyone is signed out and must sign in again against the restored data. |
| **Delete** | Removes a backup file. |

Backups are saved in your **Documents** folder (`Documents\Payroll MS\Backups`), not next to the live database, so uninstalling the app does not remove them. **Copy them off the machine regularly.**

**Each backup has a SQL copy.** Beside every `.db3` backup there is a `.sql` file with the same data as plain text. If a backup file itself is ever damaged, **Restore** rebuilds the database from its SQL copy instead. Keep the two files together when you copy them elsewhere.

**Restoring when nobody can sign in.** If the payroll data on this PC is damaged or unreadable, the sign-in screen shows **The database can't be opened** instead of the sign-in form:

1. Under **BACKUPS, NEWEST FIRST**, click **Restore** beside the newest backup that can be opened. Work saved after that backup has to be entered again.
2. To use a backup from a USB drive or another PC, click **Choose a backup file…**.
3. **Try again** checks the database again, and opens the sign-in form if it can now be read.

The damaged file is never deleted. It is moved to `Documents\Payroll MS\Damaged`, so the developer can still look at it. Restoring here does not need a password, because the accounts are inside the damaged database; it is recorded in the audit log of the restored database.

### 7.4 Settings (everyone)

**Settings** is the last item in the sidebar. Everything except the paper takes effect as soon as you choose it.

| Card | What it does |
|---|---|
| **Appearance** | **Theme**: **Light**, **Dark** or **Match Windows**. **Text size**: **Normal**, **Large (115%)** or **Larger (130%)**; close and reopen the app to see it. **Compact sidebar** shows icons only; point at an icon to see its name. All remembered on this PC. |
| **Start-up and behaviour** | The screen that opens after you sign in, such as **Timesheets** (only screens your role can open are offered). **Confirm before signing out** (on by default). **Remember my last report**: **Reports** opens on the report and department you used last (on by default). Kept for your account on this PC. |
| **My account** | Your name, username, e-mail, role, when you signed in and when your password last changed. **Change password** is here (2.3). Name, e-mail and role are changed by the Administrator in **User Accounts**. |
| **Printing and exports** | **Paper for printed reports**: A4, dot matrix 11×14, or Epson legal. The dot matrix sizes print condensed, landscape only. This applies to everyone, so only an account that can change the payroll setup can change it; click **Save paper**. **Open files after export** opens a saved payslip or report straight away, ready to print (on by default). **Open folder** shows where exports, imports and backups are saved. |

### 7.5 Updates (Administrator installs)

New versions arrive by themselves; nothing has to be downloaded or sent by hand.

1. While the PC is online, the app looks for a new version every half hour, and again soon after the internet comes back.
2. When one is found, it **downloads in the background** while you work. A red dot appears on the **ⓘ** button in the top bar, and a thin line along the bottom of the top bar shows the download's progress. If the internet drops, the download carries on by itself once it is back.
3. Click **ⓘ** to see the status. **Check now** looks for a new version immediately; **Cancel download** stops one in progress (choose **Download** later to fetch it again).
4. When it says *Version x.y is downloaded and ready to install*, **an administrator clicks Install** at a quiet moment, not between calculating and posting a run. Installing **backs up the database first**, then the app closes, updates and reopens by itself on the same data.

Other accounts see *An administrator can sign in and install it.* **Help & Updates** shows the same controls, plus **What's new**: the release notes for the version, in plain words.

### 7.6 Reporting a problem or requesting a change (anyone)

**Help & Updates → Report a problem or request a change.** The app does **not** send anything over the internet. It packs everything the developer needs into one zip file, which you send by Messenger, e-mail or Google Drive.

1. Choose **What kind** (a problem, a change or something new, or a question), **How urgent** and **Which screen**.
2. Give a short **Title** and describe what happened, or what you need, in **Details**. Say what you clicked, what you expected and what you saw instead.
3. **Add files** attaches screenshots or documents. Press **Windows + Shift + S** to take a screenshot, save it, then add it.
4. **Include a copy of the database:** only when the developer asks for it, and only an administrator can tick it. It contains every employee's pay and personal data, so send that file privately.
5. Click **Save request file**. The request gets a reference such as `REQ-261215-0930` and is saved as `REQ-261215-0930.zip` in `Documents\Payroll MS\Requests`. Click **Show file** (or **Open requests folder**) to open the folder with the file selected, ready to drag into Messenger or an e-mail. If the file is over 25 MB, which usually means the database is inside, upload it to Google Drive instead.

The zip holds your description (with the app version, the screen, the Windows version and your role), your attachments, this PC's **error log** (the details behind any *Something went wrong* message) and, if ticked, the database copy. **Requests written on this PC** lists every reference; quote it when you talk to the developer. The release notes of the version that answers a request name its reference.

---

## 8. Rules worth knowing

- **Nothing that has been used is ever edited or deleted. It is replaced from a later date instead.** Statutory tables, premium rates and detachment rates all work this way, so any old payslip can still be explained.
- **The pay date decides the rates.** Tax tables, contribution schedules, premium rates and detachment rates are all read as of the run's pay date.
- **Salary coverage.** A premium pays only the part the salary does not already cover. A monthly-paid employee (factor 313) working a regular holiday gets the extra 1.00×, not 2.00×. A daily-paid employee gets the full multiplier. Overtime is never covered.
- **Lateness and absence deductions apply to monthly-paid staff only.** A daily-paid employee's short hours are already reflected in what they are paid.
- **Minimum wage earners** are tax-exempt on basic, holiday, overtime and night differential pay.
- **Contributions come from the agency tables** unless an employee has a fixed amount switched on (Part 3, Step 8). Either way, a month's contribution is spread over the month's runs as set in Company & rules, and adds up to exactly one month.
- **A run pays at the pay calendar's frequency.** An employee whose own pay frequency differs is paid, flagged or held according to Company & rules.
- **Policy choices start on the old behaviour.** Every choice added in later versions (pay-frequency mismatch, who accrues 5Days Inc., leave proration, fixed contributions) defaults to what the system did before it existed, so nothing changes until someone picks differently.
- **Rounding:** half away from zero, to 2 decimal places on each payslip line.
- **The BIR has no bi-weekly withholding table**, so bi-weekly pay frequency shows no tax table. Use weekly, semi-monthly or monthly.
- **Payslips are snapshots.** Renaming a detachment or changing an employee record later does not change a payslip or report already produced.

---

## 9. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| "Account locked" at sign-in | Five failed attempts. Wait 15 minutes, or an Administrator uses **User Accounts → Unlock**. |
| "The database can't be opened" at sign-in | The payroll data on this PC is damaged. Restore the newest backup that opens (7.3). The damaged file is kept in `Documents\Payroll MS\Damaged`. |
| "Something went wrong" message | The app stayed open and the details were saved on this PC. Try again; if it keeps happening, send a request from **Help & Updates** (7.6), which includes those details. |
| A sidebar section is missing | Your role does not include it (see 1.2). |
| Timesheets says "No draft payroll run is open" | Create a run on **Payroll Runs** first. |
| "No daily rate is posted for this detachment" | **Detachments → + Post rate** with an effective date on or before the run's pay date, or switch on the employee's own rate. |
| A run shows a blocker for a missing tax table | No withholding table is in force for the period's frequency and pay date. Check **Statutory tables**, and note that bi-weekly has none. |
| An employee is missing from a run | They are inactive, archived, separated before the period, or were not ticked when the run was created. |
| Net pay flagged negative | Deductions exceed earnings. Check loans, standing deductions and adjustments, then recalculate. |
| Cannot approve a run | You submitted it, or you are signed in as Accounting or Payroll Officer. The Administrator must approve it. |
| A payslip is flagged because the employee "is set up as paid …, but this run pays …" | The employee's own pay frequency differs from the calendar's. Correct it on **Employees**, or take them off the run. Company & rules decides whether this only flags the payslip or stops the payment (Part 3, Step 1). |
| Saving an employee is refused over a fixed contribution | The agency is also marked exempt, an amount is negative, or both amounts are zero. Choose exempt **or** fixed, and enter the monthly amounts. |
| SSS, PhilHealth or Pag-IBIG differs from the table | The employee has a fixed amount switched on. The payslip line says so. |
| The **ⓘ** button has a red dot | A new version is downloading or ready. An Administrator installs it (7.5). |
| Cannot edit an approved or posted run | That is by design. A run waiting for approval can be returned to draft. Correct a posted payroll with an **Adjustment** run (5.1), or with an adjustment on the next regular run. |
| "…is closed — its regular payroll has been posted" | A second regular run is refused on a closed period. To correct someone already paid, choose **Adjustment** as the kind of run. To pay someone the posted run left out, **Reopen** the period first (Part 4, Step 1). |
| "…is locked, which freezes the attendance inside its cut-off" | The pay period is locked. Go to **Payroll Setup → Pay calendar → Reopen**, correct the day, lock the period again and recalculate. |
| "That day has been locked by a posted payroll run" | A posted run has paid that day, so it cannot change. Correct the pay with an Adjustment run. |
| Timesheets does not list a 13th-month or adjustment run | That is by design. Those runs pay no hours, so a timesheet keyed against them would never be paid. |
| Payroll summary shows fewer runs than expected | Your date range only partly covers some cut-offs. They are named in the report's warning. Widen the range. |
| Payroll summary puts old overtime under OT Regular | Payslips computed before overtime was split into Regular/Sunday/Holiday have one OT line. The report names them. |

---

## 10. Quick reference

**Default sign-ins on a new database:** `admin` / `Admin@123` and `payroll.officer` / `Officer@123`. Replace them from **Settings → My account → Change password**.

**Every cut-off, in one line:**

> Accounting or Payroll Officer: **New run → (timesheet opens) key the sheet → Save & calculate → Leave & loans → Lock period (optional, Accounting) → Adjust → Submit for approval** (Submit recalculates)  
> Administrator: **Approvals → Approve & post** (the payslip PDF opens) **→ Back up now**  
> Anyone: **Reports → Register, remittances, summary**

**Run states:** Draft → For approval → Posted (Approve & post). A run is left Approved only if posting failed. A draft can be discarded (Cancelled), and a run waiting for approval can be returned to draft.

**Pay period states:** Open → Locked (manual; freezes attendance) → Closed (automatic when a regular run is posted; blocks another regular run). **Reopen** returns a period to Open.

**Correcting a posted payroll:** create an Adjustment run for the same period. It pays only the adjustments you enter on it.
