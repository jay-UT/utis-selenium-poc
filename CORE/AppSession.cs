using System.Diagnostics;
using FlaUI.Core;
using FlaUI.UIA3;
using FlaUI.Core.AutomationElements;
using Application = FlaUI.Core.Application;
using System.Runtime.InteropServices;

namespace MWO.Tests.Core
{
    /// <summary>
    /// Attaches to MWO if already running; otherwise launches it.
    /// Full MFA is only needed once per device — subsequent launches
    /// show the PIN screen, which LoginScreen handles.
    /// </summary>
    public static class AppSession
    {
        private const string AppId = "IFS.IFSMWOService_4zvhwksmf3w4m!App";

        public static Application App { get; private set; } = null!;
        public static UIA3Automation Automation { get; private set; } = null!;
        public static Window MainWindow { get; private set; } = null!;

        [DllImport("user32.dll")]
        private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpiContext);

        private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        /// <summary>Per-THREAD DPI awareness — process-level is locked by testhost.exe's manifest.</summary>
        public static void MakeThreadDpiAware()
            => SetThreadDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

        public static void AttachOrLaunch()
        {
            // DPI awareness first — otherwise mouse clicks land off-target on scaled displays
             MakeThreadDpiAware();

            Automation = new UIA3Automation();

            // Find the MWO window anywhere on the desktop (UWP windows are hosted
            // by ApplicationFrameHost, so per-process MainWindowTitle is unreliable)
            var mwoWindow = FindMwoWindow();

            if (mwoWindow == null)
            {
                // Launch the Store app via the shell (most reliable for UWP)
                Process.Start(new ProcessStartInfo
                {
                    FileName = $"shell:AppsFolder\\{AppId}",
                    UseShellExecute = true
                });

                mwoWindow = FlaUI.Core.Tools.Retry.WhileNull(
                        FindMwoWindow,
                        timeout: TimeSpan.FromSeconds(45),
                        interval: TimeSpan.FromSeconds(1)).Result
                    ?? throw new InvalidOperationException("MWO window did not appear after launch.");
            }

            MainWindow = mwoWindow;
            App = Application.Attach(mwoWindow.Properties.ProcessId.Value);

            MainWindow.Focus();

            // Restore if minimized — a minimized window has no on-screen geometry
            if (MainWindow.Patterns.Window.IsSupported)
            {
                var wp = MainWindow.Patterns.Window.Pattern;
                if (wp.WindowVisualState.Value == FlaUI.Core.Definitions.WindowVisualState.Minimized)
                {
                    wp.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Normal);
                    Thread.Sleep(500);
                }
            }

            // Wake the (possibly suspended) UWP tree before queries
            MainWindow.SetForeground();
            FlaUI.Core.Input.Wait.UntilInputIsProcessed();
            Thread.Sleep(1000);
        }

        /// <summary>Find the MWO top-level window by title, wherever it's hosted.</summary>
        private static Window? FindMwoWindow()
        {
            try
            {
                var desktop = Automation.GetDesktop();
                var window = desktop.FindFirstChild(cf =>
                    cf.ByControlType(FlaUI.Core.Definitions.ControlType.Window)
                      .And(cf.ByName("IFS MWO Service Classic")));
                return window?.AsWindow();
            }
            catch
            {
                return null;
            }
        }

        private static Process? FindMwoProcess()
            => Process.GetProcesses()
                .FirstOrDefault(p => p.MainWindowTitle.Contains("MWO", StringComparison.OrdinalIgnoreCase));

        public static void Detach()
        {
            Automation?.Dispose();
            // No App.Close() — keep MWO running and logged in.
        }
    }
}