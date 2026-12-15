using Microsoft.Extensions.DependencyInjection;
using PAYROLLSystemApp.Services;
using PAYROLLSystemApp.Views;

namespace PAYROLLSystemApp
{
    /// <summary>
    /// Owns the two root states of the application — sign-in and the main
    /// layout — and swaps between them as the session starts and ends. Section
    /// navigation inside the main layout is handled by <see cref="IAppNavigator"/>.
    /// </summary>
    public partial class App : Application
    {
        private readonly IServiceProvider _services;
        private readonly ISessionService _session;

        private Window? _window;

        public App(IServiceProvider services, ISessionService session, IUserPreferences preferences)
        {
            InitializeComponent();

            // Before the first window, so it never flashes in the other theme.
            preferences.ApplyTheme(this);

            _services = services;
            _session = session;

            _session.SessionStarted += OnSessionStarted;
            _session.SessionEnded += OnSessionEnded;
            _session.PasswordChangeRequested += OnPasswordChangeRequested;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            _window = new Window(_services.GetRequiredService<LoginPage>())
            {
                Title = Services.AppPaths.IsTestData
                    ? $"Payroll Management System — TEST DATA ({Services.AppPaths.DataDirectory})"
                    : "Payroll Management System",
                Width = 1280,
                Height = 800,
                MinimumWidth = 900,
                MinimumHeight = 620,

                // No title text drawn above the app: the sidebar already names
                // it. The window keeps its Title, so the taskbar and Alt+Tab
                // still say "Payroll Management System", and the minimise,
                // maximise and close buttons stay. Test data keeps its warning
                // line, so a test copy is never mistaken for the real payroll.
                TitleBar = new TitleBar
                {
                    Title = Services.AppPaths.IsTestData
                        ? $"TEST DATA ({Services.AppPaths.DataDirectory})"
                        : string.Empty
                }
            };

            // The native window only exists once the handler is attached; the
            // theme applied in the constructor could not reach it yet.
            var window = _window;
            window.HandlerChanged += (_, _) => Handlers.NativeTheme.Apply(window, UserAppTheme);

            return _window;
        }

        /// <summary>Sign-in always opens the main layout.</summary>
        private void OnSessionStarted(object? sender, EventArgs e) =>
            MainThread.BeginInvokeOnMainThread(() =>
                SetRoot(_services.GetRequiredService<MainPage>()));

        private void OnPasswordChangeRequested(object? sender, EventArgs e) =>
            MainThread.BeginInvokeOnMainThread(() =>
                SetRoot(_services.GetRequiredService<ChangePasswordPage>()));

        /// <summary>Sign-out always returns to the sign-in screen.</summary>
        private void OnSessionEnded(object? sender, SessionEndedEventArgs e) =>
            MainThread.BeginInvokeOnMainThread(() =>
                SetRoot(_services.GetRequiredService<LoginPage>()));

        private void SetRoot(Page page)
        {
            if (_window is not null)
                _window.Page = page;
        }
    }
}
