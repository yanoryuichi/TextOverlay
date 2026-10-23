using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TextOverlay;
public partial class MainWindow
{
    private Window? controlsWindow;
    private Grid? controlsRoot;
    private Border? floatingHeader;
    private Grid? settingsParent;
    private int settingsIndex;
    private bool restoringControls, syncingControls;

    private void HeaderSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Reserve the same space for the body when the header moves to another HWND.
        if (HeaderSlot.Child == null) HeaderSlot.Height = e.NewSize.Height;
        SettingsPanel.Margin = new Thickness(16, 20 + e.NewSize.Height, 16, 16);
    }

    // A nonzero-alpha header stays draggable; alpha-zero space below it passes clicks through.
    private void ShowInteractiveControls()
    {
        if (controlsWindow != null) return;
        settingsParent = (Grid)SettingsPanel.Parent;
        settingsIndex = settingsParent.Children.IndexOf(SettingsPanel);
        controlsRoot = new Grid { Background = Brushes.Transparent };
        floatingHeader = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12)
        };
        HeaderSlot.Height = HeaderRow.ActualHeight;
        HeaderSlot.Child = null;
        floatingHeader.Child = HeaderSurface;
        settingsParent.Children.Remove(SettingsPanel);
        controlsRoot.Children.Add(floatingHeader);
        controlsRoot.Children.Add(SettingsPanel);
        controlsWindow = new Window
        {
            Owner = this, Title = "TextOverlay 操作", WindowStyle = WindowStyle.None,
            AllowsTransparency = true, Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true,
            ShowActivated = false, Content = controlsRoot
        };
        controlsWindow.PreviewKeyDown += Window_PreviewKeyDown;
        controlsWindow.Closing += (_, e) =>
        {
            if (!restoringControls)
            {
                e.Cancel = true;
                Dispatcher.BeginInvoke(new Action(Close));
            }
        };
        LocationChanged += SyncControlsBounds;
        SizeChanged += SyncControlsBounds;
        SyncControlsBounds(this, EventArgs.Empty);
        controlsWindow.LocationChanged += ControlsLocationChanged;
        controlsWindow.Show();
    }
    private void ControlsLocationChanged(object? sender, EventArgs e)
    {
        if (syncingControls || controlsWindow == null) return;
        syncingControls = true;
        try { Left = controlsWindow.Left; Top = controlsWindow.Top; }
        finally { syncingControls = false; }
    }
    private void SyncControlsBounds(object? sender, EventArgs e)
    {
        if (controlsWindow == null || syncingControls) return;
        syncingControls = true;
        try
        {
            controlsWindow.Left = Left; controlsWindow.Top = Top;
            controlsWindow.Width = ActualWidth > 0 ? ActualWidth : Width;
            controlsWindow.Height = ActualHeight > 0 ? ActualHeight : Height;
        }
        finally { syncingControls = false; }
    }
    private void RestoreInteractiveControls()
    {
        if (controlsWindow == null) return;
        LocationChanged -= SyncControlsBounds;
        SizeChanged -= SyncControlsBounds;
        controlsWindow.LocationChanged -= ControlsLocationChanged;
        floatingHeader!.Child = null;
        HeaderSlot.Child = HeaderSurface;
        HeaderSlot.Height = double.NaN;
        controlsRoot!.Children.Remove(SettingsPanel);
        settingsParent!.Children.Insert(settingsIndex, SettingsPanel);
        restoringControls = true;
        controlsWindow.Close();
        restoringControls = false;
        controlsWindow = null; controlsRoot = null; floatingHeader = null;
    }
}


