using Microsoft.Extensions.DependencyInjection;
using PAYROLLSystemApp.Services;
using PAYROLLSystemApp.ViewModels;
using PAYROLLSystemApp.Views.Sections;

namespace PAYROLLSystemApp.Views;

/// <summary>A section that wants to load or refresh when it becomes visible.</summary>
public interface ISectionView
{
    Task OnShownAsync();
}

/// <summary>
/// A section holding work that would be lost if another section replaced it.
/// Asked before the swap; false keeps it on screen.
/// </summary>
public interface ILeaveGuard
{
    Task<bool> CanLeaveAsync();
}

/// <summary>
/// A section whose dialogs must float above the whole window rather than only
/// the content region.
/// </summary>
public interface IModalOwner
{
    View DetachModalLayer();
}

/// <summary>
/// The application chrome. Sections are swapped into the content region rather
/// than pushed as pages, which keeps the sidebar, top bar and footer fixed.
/// </summary>
public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    private readonly IServiceProvider _services;
    private readonly IAppNavigator _navigator;
    private readonly ISessionService _session;
    private View? _modalLayer;
    private AppSection? _shown;
    private bool _returning;

    public MainPage(
        MainViewModel viewModel,
        IServiceProvider services,
        IAppNavigator navigator,
        ISessionService session)
    {
        InitializeComponent();

        BindingContext = _viewModel = viewModel;
        _services = services;
        _navigator = navigator;
        _session = session;

        _navigator.Navigated += OnNavigated;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.Start();
        ShowSection(_navigator.Current);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _navigator.Navigated -= OnNavigated;
        _viewModel.Dispose();
    }

    private async void OnNavigated(object? sender, AppSection section) =>
        await ShowSectionSafelyAsync(section);

    private async void ShowSection(AppSection section) => await ShowSectionSafelyAsync(section);

    /// <summary>
    /// These run as event handlers, where an error would close the app: a
    /// section that fails to build or load is reported, and the rest of the
    /// app stays usable.
    /// </summary>
    private async Task ShowSectionSafelyAsync(AppSection section)
    {
        try
        {
            await ShowSectionAsync(section);
        }
        catch (Exception ex)
        {
            CrashGuard.Handle(ex, $"Opening {AppSections.Get(section).Title}");
        }
    }

    private async Task ShowSectionAsync(AppSection section)
    {
        // Putting the sidebar back after a refused leave re-raises Navigated
        // for the section still on screen; there is nothing to swap.
        if (_returning)
            return;

        if (SectionHost.Content is ILeaveGuard guard && _shown is { } shown && shown != section &&
            !await guard.CanLeaveAsync())
        {
            _returning = true;
            _navigator.NavigateTo(shown);
            _returning = false;
            return;
        }

        _shown = section;

        var view = Resolve(section);

        // Dialogs are hoisted out of the section and added directly to the page
        // root, so the scrim dims the sidebar and top bar too.
        //
        // The layer is added and removed rather than left in place and hidden:
        // a permanent full-window element swallows every click, and marking it
        // InputTransparent is not a way out, because on Windows that cascades
        // to its children and kills the dialog's own buttons.
        if (_modalLayer is not null)
        {
            RootLayer.Children.Remove(_modalLayer);
            _modalLayer = null;
        }

        if (view is IModalOwner owner)
        {
            _modalLayer = owner.DetachModalLayer();
            RootLayer.Children.Add(_modalLayer);
        }

        SectionHost.Content = view;

        if (view is ISectionView loadable)
            await loadable.OnShownAsync();
    }

    private View Resolve(AppSection section) => section switch
    {
        AppSection.Dashboard => _services.GetRequiredService<DashboardView>(),
        AppSection.Employees => _services.GetRequiredService<EmployeesView>(),
        AppSection.Organization => _services.GetRequiredService<OrganizationView>(),
        AppSection.Detachments => _services.GetRequiredService<DetachmentsView>(),
        AppSection.Attendance => _services.GetRequiredService<AttendanceView>(),
        AppSection.Timesheets => _services.GetRequiredService<TimesheetsView>(),
        AppSection.Leave => _services.GetRequiredService<LeaveView>(),
        AppSection.PayrollSetup => _services.GetRequiredService<PayrollSetupView>(),
        AppSection.PayrollRuns => _services.GetRequiredService<PayrollRunsView>(),
        AppSection.Approvals => _services.GetRequiredService<ApprovalsView>(),
        AppSection.Payslips => _services.GetRequiredService<PayslipsView>(),
        AppSection.Reports => _services.GetRequiredService<ReportsView>(),
        AppSection.Users => _services.GetRequiredService<UserManagementView>(),
        AppSection.AuditLog => _services.GetRequiredService<AuditLogView>(),
        AppSection.DataManagement => _services.GetRequiredService<DataManagementView>(),
        AppSection.Settings => _services.GetRequiredService<SettingsView>(),
        AppSection.Help => _services.GetRequiredService<HelpView>(),
        _ => new PlaceholderView(AppSections.Get(section))
    };
}
