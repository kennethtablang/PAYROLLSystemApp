using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PAYROLLSystemApp.WinUI;

/// <summary>
/// One copy of the app per Windows user.
///
/// <para>Every copy opens the same payroll.db3. Two at once (a double-click on
/// the icon, or the installed app beside a Visual Studio run) write over each
/// other's connection and fail with "database is locked" in the middle of
/// work. Opening the app a second time therefore brings the first copy forward
/// instead.</para>
/// </summary>
internal static class SingleInstance
{
    private const string MutexName = @"Local\PayrollManagementSystem.SingleInstance";

    /// <summary>
    /// An update's relaunch, or someone reopening the app straight after
    /// closing it, can find the old copy still shutting down. It is waited for
    /// this long before being treated as running.
    /// </summary>
    private static readonly TimeSpan ClosingGrace = TimeSpan.FromSeconds(10);

    /// <summary>Held for the life of the process; Windows releases it when the process ends.</summary>
    private static Mutex? _mutex;

    /// <summary>True: this is the only copy, carry on. False: this copy should exit now.</summary>
    public static bool Claim()
    {
        _mutex = new Mutex(false, MutexName);

        if (TryTake(TimeSpan.Zero))
            return true;

        if (BringOtherToFront())
            return false;

        // The other copy has no window: it is starting up or closing down.
        if (TryTake(ClosingGrace))
            return true;

        if (!BringOtherToFront())
        {
            MessageBoxW(IntPtr.Zero,
                "Payroll Management System is already running but is not responding.\n\n" +
                "Close it from Task Manager (Ctrl + Shift + Esc), then open it again.",
                "Payroll Management System", 0x30 /* MB_ICONWARNING */);
        }

        return false;
    }

    private static bool TryTake(TimeSpan timeout)
    {
        try
        {
            return _mutex!.WaitOne(timeout);
        }
        catch (AbandonedMutexException)
        {
            // The previous copy ended without letting go (it crashed). Ours now.
            return true;
        }
    }

    private static bool BringOtherToFront()
    {
        using var current = Process.GetCurrentProcess();

        foreach (var other in Process.GetProcessesByName(current.ProcessName))
        {
            using (other)
            {
                if (other.Id == current.Id || other.MainWindowHandle == IntPtr.Zero)
                    continue;

                if (IsIconic(other.MainWindowHandle))
                    ShowWindow(other.MainWindowHandle, 9 /* SW_RESTORE */);

                SetForegroundWindow(other.MainWindowHandle);
                return true;
            }
        }

        return false;
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);
}
