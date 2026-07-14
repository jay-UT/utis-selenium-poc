using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using MWO.Tests.Core;

namespace MWO.Tests.Screens
{
    public abstract class BaseScreen
    {
        protected Window Window => AppSession.MainWindow;

        /// <summary>
        /// Safe visibility check — some MWO elements don't support the
        /// IsOffscreen/BoundingRectangle properties and throw when asked.
        /// Any property error is treated as 'not visible' (can't click it anyway).
        /// </summary>
        public static bool IsElementVisible(AutomationElement e)
        {
            try
            {
                var rect = e.BoundingRectangle;
                if (rect.Width <= 0 || rect.Height <= 0) return false;

                try
                {
                    if (e.IsOffscreen) return false;   // trust it only if it answers
                }
                catch
                {
                    // IsOffscreen unsupported — a real rectangle is good enough
                }

                return true;
            }
            catch
            {
                return false;   // no rectangle at all → not clickable
            }
        }

        /// <summary>Find a single element by Name with retry (UIA trees populate lazily).</summary>
        protected AutomationElement FindByName(string name, int timeoutSeconds = 15)
        {
            var result = Retry.WhileNull(
                () => Window.FindAllDescendants(cf => cf.ByName(name))
                            .FirstOrDefault(IsElementVisible),
                timeout: TimeSpan.FromSeconds(timeoutSeconds),
                interval: TimeSpan.FromMilliseconds(500));

            if (!result.Success || result.Result == null)
                throw new InvalidOperationException($"Element '{name}' not found within {timeoutSeconds}s.");

            return result.Result;
        }

        /// <summary>True if a genuinely on-screen element with this Name appears within the timeout.</summary>
        protected bool IsVisibleByName(string name, int timeoutSeconds = 10)
        {
            var result = Retry.WhileNull(
                () => Window.FindAllDescendants(cf => cf.ByName(name))
                            .FirstOrDefault(IsElementVisible),
                timeout: TimeSpan.FromSeconds(timeoutSeconds),
                interval: TimeSpan.FromMilliseconds(500));

            return result.Success && result.Result != null;
        }

        /// <summary>Click the visible element with this Name (centre-click fallback if UIA refuses).</summary>
        protected void ClickByName(string name)
        {
            var element = FindByName(name);

            try
            {
                element.Click();
            }
            catch (FlaUI.Core.Exceptions.NoClickablePointException)
            {
                // fallback: click the centre of its bounding rectangle
                var rect = element.BoundingRectangle;
                var center = new System.Drawing.Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
                FlaUI.Core.Input.Mouse.Click(center);
            }
        }
    }
}