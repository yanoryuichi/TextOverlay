using Microsoft.Win32;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace TextOverlay;
public partial class MainWindow : Window
{
    public MainWindow() { InitializeComponent(); InitializeOverlay(); }
    private void MoveWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            e.Handled = true;
            (Window.GetWindow((DependencyObject)sender) ?? this).DragMove();
        }
    }
    private void ResizeEdge(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        ReleaseCapture();
        SendMessage(new WindowInteropHelper(this).Handle, 0x112,
            (nint)(0xF000 + int.Parse((string)((FrameworkElement)sender).Tag)), 0);
    }
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.O) { OpenTextFile(); e.Handled = true; }
    }
    private void OpenClick(object sender, RoutedEventArgs e) => ShowDocuments();
    private void SettingsClick(object sender, RoutedEventArgs e) => ShowSettings();
    private void ThroughClick(object sender, RoutedEventArgs e) => ToggleThrough();
    private void CloseClick(object sender, RoutedEventArgs e) => Close();
    private void OpenTextFile()
    {
        AddDocumentFiles();
    }
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern nint SendMessage(nint hwnd, uint msg, nint wParam, nint lParam);
}



