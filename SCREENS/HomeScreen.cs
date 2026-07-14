namespace MWO.Tests.Screens
{
    public class HomeScreen : BaseScreen
    {
        public void OpenMyWork() => ClickByName("My Work");
        public void OpenPoolWork() => ClickByName("Pool Work");
        public void OpenNavigationMenu() => ClickByName("Navigation");

        // Unambiguous state markers:
        public bool IsDashboardVisible() => IsVisibleByName("Measurements");     // tile only on dashboard
        public bool IsMyWorkScreenVisible() => IsVisibleByName("Show Breaks");   // button only on My Work screen

        /// <summary>True if we're anywhere inside the logged-in app (hamburger exists on all screens).</summary>
        public bool IsAppVisible(int timeoutSeconds = 5) => IsVisibleByName("Navigation", timeoutSeconds);

        /// <summary>
        /// After PIN login, MWO syncs/loads before the dashboard renders.
        /// Wait generously for the dashboard's unique tile to appear.
        /// </summary>
        public bool WaitForDashboard(int timeoutSeconds = 90)
            => IsVisibleByName("Measurements", timeoutSeconds);

        /// <summary>
        /// Self-heal starting state: if not on the dashboard, navigate there via the drawer,
        /// and make sure the drawer ends up closed so later clicks hit tiles, not drawer items.
        /// </summary>
        public void EnsureOnDashboard()
        {
            if (IsDashboardVisible()) return;

            ClickByName("Navigation");   // open the drawer
            ClickByName("Dashboard");    // drawer entry

            if (!IsVisibleByName("Measurements", timeoutSeconds: 10))
                throw new InvalidOperationException("Failed to navigate to Dashboard via the drawer.");

            // Close the drawer if it's still open ('Logout' is visible only when open)
            if (IsVisibleByName("Logout", timeoutSeconds: 2))
            {
                ClickByName("Navigation");   // toggle it closed
            }
        }
    }
}