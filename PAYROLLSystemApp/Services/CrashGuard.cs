namespace PAYROLLSystemApp.Services;

/// <summary>
/// The last line of defence: an error that nothing else caught.
///
/// <para>Every screen action already runs inside <c>BaseViewModel.RunAsync</c>,
/// which turns a failure into a message on the page. This catches what slips
/// past that — a fault in a control, a binding, an event handler — which
/// would otherwise close the app with no message and no record.</para>
///
/// <para><b>On the screen's thread the app carries on.</b> The error is
/// written to <see cref="ErrorLog"/> and the user is told once. What reaches
/// here is screen code (controls, bindings, layout); saving and calculating
/// run inside <c>RunAsync</c>, which handles their failures before they get
/// this far. If errors keep coming (<see cref="BurstLimit"/> in
/// <see cref="BurstWindow"/>) something is stuck in a loop, and the app is
/// let go rather than flashing messages forever.</para>
///
/// <para>Faults on other threads cannot be survived in .NET; those are
/// recorded on the way down, so the next request zip says what happened.</para>
/// </summary>
public static class CrashGuard
{
    private const int BurstLimit = 5;
    private static readonly TimeSpan BurstWindow = TimeSpan.FromSeconds(10);

    private static readonly Queue<DateTime> Recent = new();
    private static readonly object Gate = new();
    private static int _alertShowing;

    /// <summary>Hooks the process-wide handlers. Call once, as early as possible.</summary>
    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            ErrorLog.Write(
                e.IsTerminating ? "Fatal error (the app closed)" : "Unhandled error",
                e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()));

        // A fire-and-forget task that failed. Never fatal in .NET, but worth knowing.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            ErrorLog.Write("Background task", e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>
    /// An error on the screen's thread. Returns true when the app should carry
    /// on, false when errors are repeating so fast that it should close.
    /// </summary>
    public static bool Handle(Exception exception, string source)
    {
        ErrorLog.Write(source, exception);

        lock (Gate)
        {
            var now = DateTime.UtcNow;
            Recent.Enqueue(now);

            while (Recent.Count > 0 && now - Recent.Peek() > BurstWindow)
                Recent.Dequeue();

            if (Recent.Count >= BurstLimit)
            {
                ErrorLog.Write(source, $"{BurstLimit} errors within {BurstWindow.TotalSeconds:0} seconds; letting the app close.");
                return false;
            }
        }

        Tell();
        return true;
    }

    /// <summary>One message at a time, however many errors arrive.</summary>
    private static void Tell()
    {
        if (Interlocked.Exchange(ref _alertShowing, 1) == 1)
            return;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if (Application.Current?.Windows.FirstOrDefault()?.Page is { } page)
                {
                    await page.DisplayAlertAsync(
                        "Something went wrong",
                        "The app ran into a problem and stopped what it was doing. Anything already saved is safe. " +
                        "If it happens again, send a request from Help & Updates: the details are recorded and go with it.",
                        "OK");
                }
            }
            catch (Exception alertError)
            {
                ErrorLog.Write("Error message", alertError);
            }
            finally
            {
                Interlocked.Exchange(ref _alertShowing, 0);
            }
        });
    }
}
