using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace RoR2Companion
{
    public class MonitorDisplayInfo
    {
        public int Index { get; set; }
        public string DisplayName { get; set; }
        public bool IsPrimary { get; set; }
        public System.Drawing.Rectangle Bounds { get; set; }
        public System.Drawing.Rectangle WorkingArea { get; set; }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public static class Win32OverlayHelper
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;

        private const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int HOTKEY_TOGGLE_PANEL = 9001; // Alt + R
        public const int HOTKEY_CYCLE_MODE = 9002;   // Alt + M
        public const int HOTKEY_TOGGLE_LOCK = 9003;  // Alt + L
        public const int HOTKEY_SCAN_NOW = 9004;     // Alt + S

        public const uint VK_R = 0x52;
        public const uint VK_M = 0x4D;
        public const uint VK_L = 0x4C;
        public const uint VK_S = 0x53;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public static void SetOverlayStyles(Window window, bool clickThrough, bool toolWindow, bool noActivate)
        {
            if (window == null) return;
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if (clickThrough) exStyle |= WS_EX_TRANSPARENT;
            else exStyle &= ~WS_EX_TRANSPARENT;

            if (toolWindow) exStyle |= WS_EX_TOOLWINDOW;
            else exStyle &= ~WS_EX_TOOLWINDOW;

            if (noActivate) exStyle |= WS_EX_NOACTIVATE;
            else exStyle &= ~WS_EX_NOACTIVATE;

            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);
        }

        public static void ReinforceTopmost(Window window, bool topmost)
        {
            if (window == null || !window.IsVisible) return;
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            SetWindowPos(hwnd, topmost ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static HwndSource AttachHotkeys(
            Window window,
            Action onTogglePanel,
            Action onCycleMode,
            Action onToggleLock,
            Action onScanNow)
        {
            IntPtr hwnd = new WindowInteropHelper(window).EnsureHandle();
            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source != null)
            {
                source.AddHook(delegate(IntPtr h, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
                {
                    if (msg == WM_HOTKEY)
                    {
                        int id = wParam.ToInt32();
                        if (id == HOTKEY_TOGGLE_PANEL && onTogglePanel != null)
                        {
                            onTogglePanel();
                            handled = true;
                        }
                        else if (id == HOTKEY_CYCLE_MODE && onCycleMode != null)
                        {
                            onCycleMode();
                            handled = true;
                        }
                        else if (id == HOTKEY_TOGGLE_LOCK && onToggleLock != null)
                        {
                            onToggleLock();
                            handled = true;
                        }
                        else if (id == HOTKEY_SCAN_NOW && onScanNow != null)
                        {
                            onScanNow();
                            handled = true;
                        }
                    }
                    return IntPtr.Zero;
                });

                RegisterHotKey(hwnd, HOTKEY_TOGGLE_PANEL, MOD_ALT | MOD_NOREPEAT, VK_R);
                RegisterHotKey(hwnd, HOTKEY_CYCLE_MODE, MOD_ALT | MOD_NOREPEAT, VK_M);
                RegisterHotKey(hwnd, HOTKEY_TOGGLE_LOCK, MOD_ALT | MOD_NOREPEAT, VK_L);
                RegisterHotKey(hwnd, HOTKEY_SCAN_NOW, MOD_ALT | MOD_NOREPEAT, VK_S);
            }
            return source;
        }

        public static void DetachHotkeys(Window window)
        {
            if (window == null) return;
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            try
            {
                UnregisterHotKey(hwnd, HOTKEY_TOGGLE_PANEL);
                UnregisterHotKey(hwnd, HOTKEY_CYCLE_MODE);
                UnregisterHotKey(hwnd, HOTKEY_TOGGLE_LOCK);
                UnregisterHotKey(hwnd, HOTKEY_SCAN_NOW);
            }
            catch { }
        }

        public static List<MonitorDisplayInfo> GetMonitors()
        {
            List<MonitorDisplayInfo> list = new List<MonitorDisplayInfo>();
            System.Windows.Forms.Screen[] screens = System.Windows.Forms.Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                System.Windows.Forms.Screen s = screens[i];
                string tag = s.Primary ? " (Principal)" : "";
                list.Add(new MonitorDisplayInfo
                {
                    Index = i,
                    IsPrimary = s.Primary,
                    Bounds = s.Bounds,
                    WorkingArea = s.WorkingArea,
                    DisplayName = string.Format("Monitor {0}: {1}x{2}{3}", i + 1, s.Bounds.Width, s.Bounds.Height, tag)
                });
            }
            return list;
        }

        public static Rect GetMonitorRectInDips(Window referenceWindow, int monitorIndex, bool useWorkingArea)
        {
            List<MonitorDisplayInfo> monitors = GetMonitors();
            if (monitors.Count == 0)
                return new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);

            int idx = Math.Max(0, Math.Min(monitorIndex, monitors.Count - 1));
            System.Drawing.Rectangle r = useWorkingArea ? monitors[idx].WorkingArea : monitors[idx].Bounds;

            double scaleX = 1.0;
            double scaleY = 1.0;
            try
            {
                PresentationSource src = referenceWindow != null ? PresentationSource.FromVisual(referenceWindow) : null;
                if (src != null && src.CompositionTarget != null)
                {
                    Matrix m = src.CompositionTarget.TransformFromDevice;
                    scaleX = m.M11;
                    scaleY = m.M22;
                }
            }
            catch { }

            return new Rect(r.Left * scaleX, r.Top * scaleY, r.Width * scaleX, r.Height * scaleY);
        }
    }
}
