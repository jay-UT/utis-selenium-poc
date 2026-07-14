using System.Text.Json;
using MWO.Tests.Core;
using MWO.Tests.Screens;

namespace MWO.Tests.Tests
{
    [TestFixture]
    public class SmokeTest
    {
        /// <summary>
        /// Runs once before all tests in this fixture.
        /// Attaches to MWO if it is already running, otherwise launches it.
        /// If the PIN login screen appears (app was closed / session expired),
        /// reads the PIN from appsettings.json and logs in automatically.
        /// Full MFA (Authenticator) is only ever needed once per device — done manually.
        /// </summary>
        [OneTimeSetUp]
        public void Setup()
        {
            AppSession.AttachOrLaunch();

            var login = new LoginScreen();
            var home = new HomeScreen();

            // Wait for the app to reveal WHICH state it's in — poll both markers.
            // A freshly-attached/suspended UWP tree can take seconds to hydrate.
            var deadline = DateTime.Now.AddSeconds(30);
            bool onLogin = false, onApp = false;
            while (DateTime.Now < deadline)
            {
                if (login.IsLoginScreenVisible(timeoutSeconds: 2)) { onLogin = true; break; }
                if (home.IsAppVisible(timeoutSeconds: 2)) { onApp = true; break; }
            }

            if (onLogin)
            {
                // PIN is stored in appsettings.json (gitignored — never committed)
                var pin = JsonDocument.Parse(File.ReadAllText("appsettings.json"))
                    .RootElement.GetProperty("MwoPin").GetString()!;

                login.LoginWithPin(pin);

                // Post-login, MWO syncs/loads before the dashboard renders
                if (!home.WaitForDashboard(timeoutSeconds: 90))
                    throw new InvalidOperationException("Dashboard did not appear after PIN login.");
            }
            else if (!onApp)
            {
                throw new InvalidOperationException(
                    "MWO did not reach a recognizable state (neither login nor app) within 30s.");
            }
            // onApp: already logged in — EnsureOnDashboard in the test handles the rest
        }

        /// <summary>
        /// Runs once after all tests. Releases the UI Automation connection
        /// but deliberately leaves MWO running to preserve the logged-in session.
        /// </summary>
        [OneTimeTearDown]
        public void Teardown() => AppSession.Detach();

        [Test]
        public void MWO_Dashboard_MyWork_Tile_Opens()
        {
            var home = new HomeScreen();

            // Self-heal starting state: attach mode inherits whatever screen
            // the previous run left behind — navigate back to the dashboard first
            home.EnsureOnDashboard();

            // Dashboard confirmed via the 'Measurements' tile
            // (unique marker — exists only on the dashboard, never in the drawer)
            Assert.That(home.IsDashboardVisible(), Is.True, "Dashboard tiles not visible");

            home.OpenMyWork();

            // After clicking the My Work tile, the My Work screen should appear
            // (verified via 'Show Breaks' button, which exists only on that screen)
            Assert.That(home.IsMyWorkScreenVisible(), Is.True, "My Work screen did not open");
        }
    }

    /// <summary>
    /// Diagnostic helper fixture — independent of SmokeTest's login setup.
    /// Prints every visible element's ControlType, Name, AutomationId and
    /// Enabled state for the CURRENT screen of MWO (FlaUI's view-source).
    /// [Explicit] = runs only when targeted with --filter, never in normal runs.
    /// </summary>
    [TestFixture]
    public class Diagnostics
    {
        [Test]
        [Explicit]
        public void Dump_Visible_Elements()
        {
            AppSession.AttachOrLaunch();

            var elements = AppSession.MainWindow.FindAllDescendants();
            TestContext.Out.WriteLine($"--- {elements.Length} elements; visible ones: ---");
            foreach (var e in elements)
            {
                try
                {
                    if (!Screens.BaseScreen.IsElementVisible(e)) continue;
                    TestContext.Out.WriteLine(
                        $"Type={e.ControlType,-12} Name='{e.Name}' AutomationId='{e.AutomationId}' Enabled={e.IsEnabled} Rect={e.BoundingRectangle}");
                }
                catch { }
            }

            AppSession.Detach();
        }
    }
}