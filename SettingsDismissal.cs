using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace TextOverlay;
public partial class MainWindow
{
    private readonly List<ContextMenu> colorMenus = new();
    private nint outsideClickHook;
    private MouseHookCallback? outsideClickCallback;
    private int settingsGeneration;
    private delegate nint MouseHookCallback(int code, nint message, nint data);

    private void CloseSettings()
    {
        StopOutsideClickWatch();
        if (fontFamilyChoice != null) fontFamilyChoice.IsDropDownOpen = false;
        foreach (var menu in colorMenus) menu.IsOpen = false;
        SettingsPanel.Visibility = Visibility.Collapsed;
        SavePreferences();
    }
    private void StartOutsideClickWatch()
    {
        if (outsideClickHook != 0) return;
        settingsGeneration++;
        outsideClickCallback ??= ObserveMouseClick;
        outsideClickHook = SetWindowsHookEx(14, outsideClickCallback, GetModuleHandle(null), 0);
        if (outsideClickHook == 0)
            StatusText.Text = "メニュー外クリックの検出に失敗しました。歯車で閉じてください。";
    }
    private void StopOutsideClickWatch()
    {
        settingsGeneration++;
        if (outsideClickHook != 0) { UnhookWindowsHookEx(outsideClickHook); outsideClickHook = 0; }
    }
    private bool IsSettingsClick(Point screenPoint)
    {
        // The gear retains its own toggle behavior. Color palettes are separate popup HWNDs.
        return IsFontPopupClick(screenPoint)
            || ContainsScreenPoint(SettingsPanel, screenPoint)
            || ContainsScreenPoint(SettingsButton, screenPoint)
            || ContainsScreenPoint(DocumentsButton, screenPoint)
            || colorMenus.Any(menu => menu.IsOpen && ContainsScreenPoint(menu, screenPoint));
    }
    private static bool ContainsScreenPoint(FrameworkElement element, Point screenPoint)
    {
        if (!element.IsVisible || PresentationSource.FromVisual(element) == null) return false;
        var local = element.PointFromScreen(screenPoint);
        return new Rect(new Size(element.ActualWidth, element.ActualHeight)).Contains(local);
    }
    private nint ObserveMouseClick(int code, nint message, nint data)
    {
        // Observe button-down only, never consume or delay the target application's click.
        if (code >= 0 && ((int)message is 0x201 or 0x204 or 0x207 or 0x20B))
        {
            try
            {
                var point = Marshal.PtrToStructure<MouseScreenPoint>(data);
                if (SettingsPanel.IsVisible && !IsSettingsClick(new Point(point.X, point.Y)))
                {
                    var generation = settingsGeneration;
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                    {
                        if (generation == settingsGeneration && SettingsPanel.IsVisible) CloseSettings();
                    }));
                }
            }
            catch (InvalidOperationException) { /* The visual may be detaching during shutdown. */ }
        }
        return CallNextHookEx(outsideClickHook, code, message, data);
    }
    [StructLayout(LayoutKind.Sequential)] private struct MouseScreenPoint { public int X, Y; }
    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int id, MouseHookCallback callback, nint module, uint thread);
    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? name);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
}



