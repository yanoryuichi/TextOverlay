using System.IO;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace TextOverlay;
public partial class MainWindow
{
    private sealed class Preferences
    {
        public Preferences() { }
        public double Width { get; set; } = 700;
        public double Height { get; set; } = 400;
        public double Left { get; set; } = 100;
        public double Top { get; set; } = 100;
        public double Opacity { get; set; } = .5;
        public double FontSize { get; set; } = 28;
        public string FontFamily { get; set; } = "";
        public string Color { get; set; } = "#FFFFFFFF";
        public string BackgroundColor { get; set; } = "#FF000000";
        public string? File { get; set; }
        public List<string> Files { get; set; } = new();
        public bool AutoReload { get; set; } = true;
    }
    private Preferences preferences = new();
    private readonly string preferencesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TextOverlay", "settings.json");
    private readonly DispatcherTimer reloadTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private HwndSource? source;
    private bool hotkeyRegistered, through;
    private DateTime lastWrite;
    private long lastLength;

    private static double Clamp(double value, double min, double max, double fallback) => double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
    private void InitializeOverlay()
    {
        try
        {
            if (File.Exists(preferencesPath)) preferences = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(preferencesPath)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { StatusText.Text = "設定を読み込めなかったため初期設定で起動"; }
        preferences.Files = (preferences.Files ?? new()).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (!string.IsNullOrWhiteSpace(preferences.File)) RememberDocument(preferences.File);
        Width = Clamp(preferences.Width, 300, SystemParameters.VirtualScreenWidth, 700);
        Height = Clamp(preferences.Height, 180, SystemParameters.VirtualScreenHeight, 400);
        Left = Clamp(preferences.Left, SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - Width, 100);
        Top = Clamp(preferences.Top, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - Height, 100);
        preferences.Opacity = Clamp(preferences.Opacity, .02, 1, .5);
        preferences.FontSize = Clamp(preferences.FontSize, 8, 70, 28);
        ApplyAppearance();
        SourceInitialized += (_, _) =>
        {
            source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            source.AddHook(WindowHook);
            hotkeyRegistered = RegisterHotKey(source.Handle, 1, 0x4003, 0x54); // Ctrl+Alt+T, no repeat
            if (!hotkeyRegistered) StatusText.Text = "Ctrl+Alt+T が使用中です。透過解除は右上の透過ボタンから操作できます";
        };
        Loaded += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(preferences.File))
            {
                try { LoadFile(preferences.File); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { StatusText.Text = "前回のファイルを読めません。Ctrl+Oで選択してください"; }
            }
            reloadTimer.Start();
        };
        reloadTimer.Tick += (_, _) => ReloadIfChanged();
        Closing += (_, _) => { StopOutsideClickWatch(); RestoreInteractiveControls(); SavePreferences(); };
        Closed += (_, _) => { reloadTimer.Stop(); if (source != null) { if (hotkeyRegistered) UnregisterHotKey(source.Handle, 1); source.RemoveHook(WindowHook); } };
    }
    private void ApplyAppearance()
    {
        Color background;
        try { background = (Color)ColorConverter.ConvertFromString(preferences.BackgroundColor); }
        catch { background = Colors.Black; preferences.BackgroundColor = "#FF000000"; }
        background.A = (byte)(preferences.Opacity * 255);
        OverlayBackground.Background = new SolidColorBrush(background);
        // Header and body overlap, including when hosted in separate windows.
        // Compensate for compositing to get +20 percentage points, capped at 100%.
        var bodyAlpha = background.A / 255.0;
        var targetAlpha = Math.Min(1, bodyAlpha + 0.20);
        background.A = bodyAlpha < 1 ? (byte)Math.Round((targetAlpha - bodyAlpha) / (1 - bodyAlpha) * 255) : (byte)255;
        HeaderSurface.Background = new SolidColorBrush(background);
        ApplyBodyFont();
        OverlayText.FontSize = preferences.FontSize;
        StatusText.FontSize = preferences.FontSize * 0.8;
        try { OverlayText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(preferences.Color)); }
        catch { preferences.Color = "#FFFFFFFF"; OverlayText.Foreground = Brushes.White; }
        StatusText.Foreground = OverlayText.Foreground;
    }
    private void LoadFile(string path)
    {
        var info = new FileInfo(path);
        var stamp = info.LastWriteTimeUtc;
        var length = info.Length;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        var changedFile = preferences.File != path;
        OverlayText.Text = text;
        preferences.File = path;
        lastWrite = stamp; lastLength = length;
        if (changedFile) TextScroll.ScrollToTop();
        StatusText.Text = Path.GetFileName(path);
        StatusText.ToolTip = path;
    }
    private void ReloadIfChanged()
    {
        if (!preferences.AutoReload || string.IsNullOrWhiteSpace(preferences.File)) return;
        try
        {
            var info = new FileInfo(preferences.File);
            if (!info.Exists) { StatusText.Text = "ファイルが見つかりません（再試行中）"; return; }
            if (info.LastWriteTimeUtc != lastWrite || info.Length != lastLength) LoadFile(preferences.File);
            else if (!through) StatusText.Text = Path.GetFileName(preferences.File);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { StatusText.Text = "読込待ち（再試行中）"; }
    }
    private nint WindowHook(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == 0x312 && wParam == 1) { ToggleThrough(); handled = true; }
        return 0;
    }
    private void ToggleThrough()
    {


        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, -20);
        var next = !through;
        if (next) ShowInteractiveControls();
        Marshal.SetLastPInvokeError(0);
        var result = SetWindowLong(hwnd, -20, next ? style | 0x20 : style & ~0x20);
        if (result == 0 && Marshal.GetLastPInvokeError() != 0) { if (next) RestoreInteractiveControls(); ThroughButton.IsChecked = through; MessageBox.Show(this, "クリック透過の変更に失敗しました。"); return; }
        through = next;
        if (!through) RestoreInteractiveControls();
        ThroughButton.IsChecked = through;
        ThroughButton.ToolTip = through ? "クリック透過: 有効（クリックで解除 / Ctrl+Alt+T）" : "クリック透過: 無効（クリックで有効 / Ctrl+Alt+T）";
        StatusText.Text = through ? "クリック透過中 — 右上の透過ボタンで解除" : "TextOverlay";
        if (!through) Activate();
    }
    private void SavePreferences()
    {
        preferences.Width = Width; preferences.Height = Height; preferences.Left = Left; preferences.Top = Top;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(preferencesPath)!);
            var temporary = preferencesPath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(preferences, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, preferencesPath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { MessageBox.Show(this, "設定を保存できませんでした。\n" + ex.Message, "設定保存エラー"); }
    }
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)] private static extern int SetWindowLong(nint hwnd, int index, int value);
}













