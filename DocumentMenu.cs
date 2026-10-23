using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TextOverlay;
public partial class MainWindow
{
    private bool documentMenuOpen;
    private UIElement? appearanceMenuContent;
    private StackPanel? documentRows;
    private TextBlock? documentError;

    private void RememberDocument(string path)
    {
        if (!preferences.Files.Contains(path, StringComparer.OrdinalIgnoreCase)) preferences.Files.Add(path);
    }
    private void RestoreAppearanceMenu()
    {
        if (appearanceMenuContent != null) SettingsPanel.Child = appearanceMenuContent;
        documentMenuOpen = false;
    }
    private void ShowDocuments()
    {
        if (documentMenuOpen && SettingsPanel.Visibility == Visibility.Visible) { CloseSettings(); return; }
        if (SettingsPanel.Visibility == Visibility.Visible) CloseSettings();
        appearanceMenuContent ??= SettingsPanel.Child;
        documentMenuOpen = true;
        var content = new StackPanel { MaxWidth = 460 };
        content.Children.Add(new TextBlock { Text = "ファイル一覧", Foreground = Brushes.White, FontSize = 16, Margin = new Thickness(0, 0, 0, 10) });
        documentRows = new StackPanel();
        content.Children.Add(documentRows);
        documentError = new TextBlock { Foreground = Brushes.LightSalmon, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
        content.Children.Add(documentError);
        var add = new Button { Content = "＋ ファイルを追加…", Padding = new Thickness(10, 6, 10, 6), HorizontalAlignment = HorizontalAlignment.Left };
        add.Click += (_, _) => AddDocumentFiles();
        content.Children.Add(add);
        var autoReload = new CheckBox
        {
            Content = "自動再読み込み", IsChecked = preferences.AutoReload,
            Foreground = Brushes.White, Margin = new Thickness(0, 12, 0, 0),
            ToolTip = "ファイルの変更を1秒ごとに確認して表示を更新します"
        };
        autoReload.Checked += (_, _) => { preferences.AutoReload = true; SavePreferences(); };
        autoReload.Unchecked += (_, _) => { preferences.AutoReload = false; SavePreferences(); };
        content.Children.Add(autoReload);
        SettingsPanel.Child = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        RefreshDocumentRows();
        SettingsPanel.MaxHeight = Math.Max(70, ActualHeight - SettingsPanel.Margin.Top - 16);
        SettingsPanel.Visibility = Visibility.Visible;
        StartOutsideClickWatch();
    }
    private void RefreshDocumentRows()
    {
        if (documentRows == null) return;
        documentRows.Children.Clear();
        if (preferences.Files.Count == 0)
            documentRows.Children.Add(new TextBlock { Text = "「ファイルを追加」で登録してください。", Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        foreach (var path in preferences.Files)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var remove = new Button { Content = "×", Width = 28, Margin = new Thickness(6, 0, 0, 0), ToolTip = "一覧から削除（ファイル自体は削除しません）" };
            remove.Click += (_, _) => { preferences.Files.Remove(path); SavePreferences(); RefreshDocumentRows(); };
            DockPanel.SetDock(remove, Dock.Right); row.Children.Add(remove);
            var selected = string.Equals(path, preferences.File, StringComparison.OrdinalIgnoreCase);
            var text = new TextBlock { Text = (selected ? "✓ " : "") + Path.GetFileName(path), TextTrimming = TextTrimming.CharacterEllipsis };
            var choose = new Button { Content = text, ToolTip = path, Padding = new Thickness(8, 6, 8, 6), HorizontalContentAlignment = HorizontalAlignment.Left, FontWeight = selected ? FontWeights.Bold : FontWeights.Normal };
            choose.Click += (_, _) => SelectDocument(path);
            row.Children.Add(choose); documentRows.Children.Add(row);
        }
    }
    private void SelectDocument(string path)
    {
        try
        {
            LoadFile(path); RememberDocument(path); CloseSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            if (documentError != null) documentError.Text = "ファイルを読み込めません。移動・削除されていないか確認してください。";
        }
    }
    private void AddDocumentFiles()
    {
        // Suspend outside-click dismissal while the file dialog is open.
        StopOutsideClickWatch();
        var dialog = new OpenFileDialog { Title = "一覧に追加するファイルを選択", Filter = "テキスト (*.txt;*.md)|*.txt;*.md|すべて (*.*)|*.*", Multiselect = true };
        try
        {
            if (dialog.ShowDialog(controlsWindow ?? this) == true)
            {
                foreach (var path in dialog.FileNames) RememberDocument(path);
                SavePreferences();
                if (!documentMenuOpen || SettingsPanel.Visibility != Visibility.Visible) ShowDocuments();
                RefreshDocumentRows();
            }
        }
        finally { if (SettingsPanel.Visibility == Visibility.Visible) StartOutsideClickWatch(); }
    }
}

