using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.Core.Input;

namespace MWO.Tests.Screens
{
    public class LoginScreen : BaseScreen
    {
        // The PIN screen is identified by its 'Log in' button (AutomationId: ProceedButton)
        public bool IsLoginScreenVisible(int timeoutSeconds = 8) => IsVisibleByName("Log in", timeoutSeconds);

        public void LoginWithPin(string pin)
        {
            // The PIN box is NOT exposed in the UIA tree (no Edit control exists —
            // verified by diagnostic dump). So we compute its position from anchors
            // that ARE visible: the 2nd '*' (PIN Code label line), and the
            // Disconnect / Log in buttons (left and right edges of the card).
            var requiredMarks = Window.FindAllDescendants(cf => cf.ByAutomationId("TopLabelRequired"))
                                      .Where(IsElementVisible)
                                      .OrderBy(e => e.BoundingRectangle.Y)
                                      .ToArray();

            if (requiredMarks.Length < 2)
                throw new InvalidOperationException("Could not locate the PIN Code label anchor.");

            var labelRect = requiredMarks[1].BoundingRectangle;   // 2nd '*' = PIN Code line

            var loginBtn = Window.FindAllDescendants(cf => cf.ByAutomationId("ProceedButton"))
                                 .FirstOrDefault(IsElementVisible)
                ?? throw new InvalidOperationException("Log in button not found for anchoring.");

            var disconnectBtn = Window.FindAllDescendants(cf => cf.ByAutomationId("DisconnectButton"))
                                      .FirstOrDefault(IsElementVisible)
                ?? throw new InvalidOperationException("Disconnect button not found for anchoring.");

            var btnRect = loginBtn.BoundingRectangle;
            var dRect = disconnectBtn.BoundingRectangle;

            // PIN box: horizontally spans the card (Disconnect left edge → Log in right edge),
            // vertically sits just below the 'PIN Code*' label
            int centerX = (dRect.X + (btnRect.X + btnRect.Width)) / 2;
            int centerY = labelRect.Y + labelRect.Height + 20;

            var center = new System.Drawing.Point(centerX, centerY);

            Window.SetForeground();
            Wait.UntilInputIsProcessed();

            // ── Click the computed PIN box position, then press real virtual keys
            Mouse.Click(center);
            Wait.UntilInputIsProcessed();
            Thread.Sleep(500);

            foreach (var ch in pin)
            {
                var key = ch switch
                {
                    '0' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_0,
                    '1' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_1,
                    '2' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_2,
                    '3' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_3,
                    '4' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_4,
                    '5' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_5,
                    '6' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_6,
                    '7' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_7,
                    '8' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_8,
                    '9' => FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_9,
                    _   => throw new InvalidOperationException($"PIN must be digits only, got '{ch}'")
                };

                Keyboard.Press(key);
                Thread.Sleep(50);
                Keyboard.Release(key);
                Thread.Sleep(200);
            }
            Wait.UntilInputIsProcessed();
            Thread.Sleep(500);

            if (!LoginButtonEnabled())
            {
                // ── Fallback: clipboard paste (Ctrl+V)
                var staThread = new Thread(() => System.Windows.Forms.Clipboard.SetText(pin));
                staThread.SetApartmentState(ApartmentState.STA);
                staThread.Start();
                staThread.Join();
                Mouse.Click(center);
                Thread.Sleep(300);
                Keyboard.TypeSimultaneously(
                    FlaUI.Core.WindowsAPI.VirtualKeyShort.CONTROL,
                    FlaUI.Core.WindowsAPI.VirtualKeyShort.KEY_V);
                Wait.UntilInputIsProcessed();
                Thread.Sleep(500);
            }

            if (!LoginButtonEnabled())
                throw new InvalidOperationException(
                    "PIN entry failed — box position computed from anchors, but input was not accepted.");

            ClickByName("Log in");
        }
        /// <summary>
        /// The truth-teller: the 'Log in' button stays disabled until real digits
        /// are in the PIN box — so its enabled state verifies the PIN landed.
        /// (Value read-back lied: SetValue reported a value the real field never had.)
        /// </summary>
        private bool LoginButtonEnabled()
        {
            try
            {
                var btn = Window.FindAllDescendants(cf => cf.ByName("Log in"))
                                .FirstOrDefault(IsElementVisible);
                return btn != null && btn.IsEnabled;
            }
            catch { return false; }
        }
    }
}