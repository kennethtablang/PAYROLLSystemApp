using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace PAYROLLSystemApp.WinUI
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : MauiWinUIApplication
    {
        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            // Before anything opens the database: a second copy hands over to
            // the first and leaves. See SingleInstance.
            if (!SingleInstance.Claim())
                Environment.Exit(0);

            this.InitializeComponent();

            // An error on the screen's thread that nothing else caught. Without
            // this the window simply vanishes; see CrashGuard.
            UnhandledException += (_, e) =>
            {
                var error = e.Exception ?? new Exception(e.Message);
                e.Handled = PAYROLLSystemApp.Services.CrashGuard.Handle(error, $"Screen error: {e.Message}");
            };
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }

}
