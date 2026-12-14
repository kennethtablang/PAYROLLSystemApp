using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PAYROLLSystemApp.Data;
using PAYROLLSystemApp.Services;

namespace PAYROLLSystemApp.ViewModels;

/// <summary>FR-001, FR-003: the sign-in screen.</summary>
public sealed partial class LoginViewModel : BaseViewModel
{
    private readonly IAuthService _auth;
    private readonly IAppNavigator _navigator;
    private readonly IUserPreferences _preferences;
    private readonly IDataManagementService _data;
    private readonly IDialogService _dialogs;

    public LoginViewModel(
        IAuthService auth, IAppNavigator navigator, IUserPreferences preferences, ISessionService session,
        IDataManagementService data, IDialogService dialogs)
        : base(session)
    {
        _auth = auth;
        _navigator = navigator;
        _preferences = preferences;
        _data = data;
        _dialogs = dialogs;
        Title = "Sign in";

        Identifier = string.Empty;
        Password = string.Empty;
        WarningMessage = string.Empty;
        IsPasswordHidden = true;
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string Identifier { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string Password { get; set; }

    [ObservableProperty]
    public partial bool IsPasswordHidden { get; set; }

    /// <summary>Shown when the account is locked, so the reason is unmistakable (FR-003).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningMessage { get; set; }

    public bool HasWarning => !string.IsNullOrWhiteSpace(WarningMessage);

    public string PasswordToggleText => IsPasswordHidden ? "Show" : "Hide";

    partial void OnIsPasswordHiddenChanged(bool value) => OnPropertyChanged(nameof(PasswordToggleText));

    private bool CanSignIn() =>
        !string.IsNullOrWhiteSpace(Identifier) && !string.IsNullOrEmpty(Password);

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private Task SignInAsync() => RunAsync(async () =>
    {
        ClearMessages();
        WarningMessage = string.Empty;

        AuthResult result;

        try
        {
            result = await _auth.AuthenticateAsync(Identifier, Password);
        }
        catch (Exception)
        {
            // If the database could not be read, the account could not be
            // checked: the recovery panel replaces the form. Anything else is
            // an ordinary error for RunAsync to report.
            if (!await ShowRecoveryIfDamagedAsync())
                throw;

            Password = string.Empty;
            return;
        }

        if (!result.Succeeded)
        {
            if (result.Outcome == AuthOutcome.AccountLockedOut || result.Outcome == AuthOutcome.AccountDisabled)
                WarningMessage = result.Message;
            else
                ShowError(result.AttemptsRemaining is > 0 and <= 2
                    ? $"{result.Message} {result.AttemptsRemaining} attempt(s) remaining before the account is locked."
                    : result.Message);

            Password = string.Empty;
            return;
        }

        // Never leave credentials in memory on a page that stays alive.
        Password = string.Empty;
        Identifier = string.Empty;

        // Chosen under Settings → Start-up. Set before SignIn, because the main
        // layout opens on whatever section the navigator holds.
        _navigator.NavigateTo(_preferences.StartSectionFor(result.User!));

        // App listens for SessionStarted and shows the main layout.
        Session.SignIn(result.User!);
    });

    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordHidden = !IsPasswordHidden;
    }

    [RelayCommand]
    private void ForgotPassword()
    {
        // FR-005 is an administrator-issued reset; there is no self-service path.
        ShowStatus("Ask your system administrator to issue a temporary password for your account.");
    }

    /// <summary>
    /// First-run helper. Shown only while the seeded accounts are the only
    /// ones, so it disappears as soon as a real account exists.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowFirstRunHint { get; set; }

    public string FirstRunHint =>
        $"First run — sign in as '{PayrollDatabase.SeedAdminUsername}' (password " +
        $"'{PayrollDatabase.SeedAdminPassword}') or '{PayrollDatabase.SeedOfficerUsername}' (password " +
        $"'{PayrollDatabase.SeedOfficerPassword}'). Change both afterwards from Change password in the top bar.";

    public async Task LoadAsync()
    {
        ClearMessages();
        WarningMessage = string.Empty;
        Password = string.Empty;

        // Before anything else touches it: a database that cannot be read
        // would otherwise only show itself as "Something went wrong" on every
        // sign-in, with the restore that fixes it locked behind that sign-in.
        if (await ShowRecoveryIfDamagedAsync())
            return;

        IsRecovering = false;

        var users = await _auth.GetAllUsersAsync();
        ShowFirstRunHint = users.Count > 0 && users.All(u =>
            u.Username == PayrollDatabase.SeedAdminUsername ||
            u.Username == PayrollDatabase.SeedOfficerUsername);
    }

    // =================================================== damaged database

    /// <summary>The database cannot be read; the recovery panel replaces the form.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSignInVisible))]
    public partial bool IsRecovering { get; set; }

    public bool IsSignInVisible => !IsRecovering;

    /// <summary>What SQLite said, for whoever is asked to look at it.</summary>
    [ObservableProperty]
    public partial string RecoveryProblem { get; set; } = string.Empty;

    public ObservableCollection<BackupRow> RecoveryBackups { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoRecoveryBackups))]
    public partial bool HasRecoveryBackups { get; set; }

    public bool HasNoRecoveryBackups => !HasRecoveryBackups;

    public string BackupFolder => DataManagementService.BackupFolder();

    public string DamagedFolder => DataManagementService.DamagedFolder();

    public string ErrorLogPath => ErrorLog.FilePath;

    /// <summary>
    /// Checks the database and, if it cannot be read, switches to the recovery
    /// panel. True when it did. Never throws: it runs inside a catch block.
    /// </summary>
    private async Task<bool> ShowRecoveryIfDamagedAsync()
    {
        try
        {
            var health = await _data.CheckDatabaseAsync();

            if (health.IsHealthy)
                return false;

            RecoveryProblem = health.Problem;
            ShowFirstRunHint = false;
            IsRecovering = true;

            await LoadRecoveryBackupsAsync();
            return true;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Sign-in recovery", ex);
            return false;
        }
    }

    private async Task LoadRecoveryBackupsAsync()
    {
        IReadOnlyList<BackupInfo> backups;

        try
        {
            backups = await _data.GetBackupsAsync();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Sign-in recovery", ex);
            backups = [];
        }

        RecoveryBackups.Clear();

        // Ten is plenty to choose from; the newest sound one is nearly always it.
        foreach (var backup in backups.Take(10))
            RecoveryBackups.Add(new BackupRow(backup));

        HasRecoveryBackups = RecoveryBackups.Count > 0;
    }

    [RelayCommand]
    private Task RecoverAsync(BackupRow? row) => RunAsync(async () =>
    {
        if (row is null)
            return;

        ClearMessages();
        await RecoverFromAsync(row);
    });

    /// <summary>Shared by the list and the file picker; RunAsync's busy guard would skip a nested call.</summary>
    private async Task RecoverFromAsync(BackupRow row)
    {

        if (!row.IsRestorable)
        {
            ShowError($"{row.FileName} cannot be opened and has no SQL copy. Choose another backup.");
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            "Restore this backup?",
            $"The payroll database on this PC cannot be opened. It will be replaced by the backup taken " +
            $"{row.TakenDisplay} ({row.Info.Contents}).\n\n" +
            "Anything saved after that backup will have to be entered again. The damaged file is not " +
            $"deleted; it is moved to {DamagedFolder}.",
            "Restore", "Cancel");

        if (!confirmed)
            return;

        var result = await _data.RecoverAsync(row.Info.FilePath);

        if (!result.Succeeded)
        {
            ShowError(result.Message);
            await ShowRecoveryIfDamagedAsync();
            return;
        }

        IsRecovering = false;
        await LoadAsync();
        ShowStatus($"{result.Message} Sign in to continue.");
    }

    /// <summary>For a backup that is not in the backup folder: a USB drive, or a copy from another PC.</summary>
    [RelayCommand]
    private Task ChooseBackupFileAsync() => RunAsync(async () =>
    {
        ClearMessages();

        var picked = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Choose a payroll backup (.db3) or its SQL copy (.sql)"
        });

        if (picked?.FullPath is not { Length: > 0 } path)
            return;

        BackupInfo imported;

        try
        {
            imported = await _data.ImportBackupAsync(path);
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Sign-in recovery", ex);
            ShowError(ex is InvalidDataException ? ex.Message : "That file could not be copied into the backup folder.");
            return;
        }

        await LoadRecoveryBackupsAsync();

        if (!imported.IsRestorable)
        {
            ShowError($"{Path.GetFileName(path)} is not a backup this system can open ({imported.Contents}).");
            return;
        }

        await RecoverFromAsync(new BackupRow(imported));
    });

    /// <summary>For a problem that was passing: another program briefly holding the file.</summary>
    [RelayCommand]
    private Task TryAgainAsync() => RunAsync(async () =>
    {
        ClearMessages();

        if (await ShowRecoveryIfDamagedAsync())
        {
            ShowError("The database still cannot be opened.");
            return;
        }

        IsRecovering = false;
        await LoadAsync();
    });
}
