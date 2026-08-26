using System.IO;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CheatMenu.BuildTest
{
    public static class ModConfig
    {
        public const string ThemeKey = "dark_blue_flat";

        public enum MouseKey { Left, Right, Middle, Forward, Back }

        public static Key ToggleMenuKey = Key.Backquote;
        public static Key SavePositionKey = Key.F6;
        public static Key QuickDepositKey = Key.X;
        public static Key InspectItemKey = Key.C;
        public static MouseKey DisableFlyButton = MouseKey.Right;
        public static bool EnableLogging = false;

        private static string _configPath;
        private static bool _enableLoggingFound;

        public static void Init(string configPath)
        {
            _configPath = configPath;
            if (!File.Exists(_configPath))
                WriteDefaults();
            ReadValues();
            if (!_enableLoggingFound)
                File.AppendAllText(_configPath, "\n[Logging]\n\n## Enable or disable mod logging to BepInEx console/log\n# Default value: False\nEnableLogging = False\n");
        }

        private static void WriteDefaults()
        {
            var dir = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_configPath,
                "[KeyBindings]\n\n" +
                "## Key to open/close the cheat menu\n" +
                "# Default value: Backquote\n" +
                "ToggleMenu = Backquote\n\n" +
                "## Key to open the save position window\n" +
                "# Default value: F6\n" +
                "SavePosition = F6\n\n" +
                "## Key to deposit items into marked containers\n" +
                "# Default value: X\n" +
                "QuickDeposit = X\n\n" +
                "## Key to inspect the item you're looking at\n" +
                "# Default value: C\n" +
                "InspectItem = C\n\n" +
                "## Mouse button to disable fly mode (Left/Right/Middle/Forward/Back)\n" +
                "# Default value: Right\n" +
                "DisableFlyMode = Right\n\n" +
                "[Logging]\n\n" +
                "## Enable or disable mod logging to BepInEx console/log\n" +
                "# Default value: True\n" +
                "EnableLogging = True\n");
        }

        private static void ReadValues()
        {
            if (!File.Exists(_configPath)) return;
            var lines = File.ReadAllLines(_configPath);
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#") || trimmed.StartsWith("[")) continue;
                var eq = trimmed.IndexOf('=');
                if (eq < 0) continue;
                var key = trimmed.Substring(0, eq).Trim();
                var val = trimmed.Substring(eq + 1).Trim();

                switch (key)
                {
                    case "ToggleMenu":
                        if (System.Enum.TryParse<Key>(val, out var k1)) ToggleMenuKey = k1;
                        break;
                    case "SavePosition":
                        if (System.Enum.TryParse<Key>(val, out var k2)) SavePositionKey = k2;
                        break;
                    case "QuickDeposit":
                        if (System.Enum.TryParse<Key>(val, out var k3)) QuickDepositKey = k3;
                        break;
                    case "InspectItem":
                        if (System.Enum.TryParse<Key>(val, out var k4)) InspectItemKey = k4;
                        break;
                    case "DisableFlyMode":
                        if (System.Enum.TryParse<MouseKey>(val, out var mk)) DisableFlyButton = mk;
                        break;
                    case "EnableLogging":
                        if (bool.TryParse(val, out var el)) EnableLogging = el;
                        _enableLoggingFound = true;
                        break;
                }
            }
        }

        public static string GetKeyDisplayName(Key key)
        {
            switch (key)
            {
                case Key.Backquote: return "`";
                case Key.Enter: return "Enter";
                case Key.Space: return "Space";
                case Key.Tab: return "Tab";
                case Key.Escape: return "Esc";
                case Key.LeftShift: return "Left Shift";
                case Key.RightShift: return "Right Shift";
                case Key.LeftAlt: return "Left Alt";
                case Key.RightAlt: return "Right Alt";
                case Key.LeftCtrl: return "Left Ctrl";
                case Key.RightCtrl: return "Right Ctrl";
                case Key.LeftArrow: return "\u2190";
                case Key.RightArrow: return "\u2192";
                case Key.UpArrow: return "\u2191";
                case Key.DownArrow: return "\u2193";
                case Key.PageUp: return "Page Up";
                case Key.PageDown: return "Page Down";
                case Key.NumpadDivide: return "Num /";
                case Key.NumpadMultiply: return "Num *";
                case Key.NumpadMinus: return "Num -";
                case Key.NumpadPlus: return "Num +";
                case Key.NumpadPeriod: return "Num .";
                case Key.NumpadEnter: return "Num Enter";
                default:
                    if (key >= Key.Digit0 && key <= Key.Digit9)
                        return ((char)('0' + (key - Key.Digit0))).ToString();
                    if (key >= Key.Numpad0 && key <= Key.Numpad9)
                        return "Num " + (key - Key.Numpad0).ToString();
                    if (key >= Key.A && key <= Key.Z)
                        return key.ToString();
                    if (key >= Key.F1 && key <= Key.F12)
                        return key.ToString();
                    return key.ToString();
            }
        }

        public static ButtonControl GetMouseButtonControl(Mouse mouse, MouseKey btn)
        {
            switch (btn)
            {
                case MouseKey.Left: return mouse.leftButton;
                case MouseKey.Right: return mouse.rightButton;
                case MouseKey.Middle: return mouse.middleButton;
                case MouseKey.Forward: return mouse.forwardButton;
                case MouseKey.Back: return mouse.backButton;
                default: return null;
            }
        }
    }
}
