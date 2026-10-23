using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TextOverlay;
public partial class MainWindow
{
    private bool settingsBuilt;
    private void ShowSettings()
    {
        if (documentMenuOpen) { CloseSettings(); RestoreAppearanceMenu(); }
        if (SettingsPanel.Visibility == Visibility.Visible)
        {
            CloseSettings(); return;
        }
        if (!settingsBuilt)
        {
            AddColor("文字色", preferences.Color, v => { preferences.Color = v; ApplyAppearance(); });
            AddFontChoices();
            AddColor("背景色", preferences.BackgroundColor, v => { preferences.BackgroundColor = v; ApplyAppearance(); });
            AddOpacityChoices();
            AddFontFamilyChoice();
            SizeChanged += (_, _) => SettingsPanel.MaxHeight = Math.Max(70, ActualHeight - 80);
            settingsBuilt = true;
        }
        SettingsPanel.MaxHeight = Math.Max(70, ActualHeight - 80);
        SettingsPanel.Visibility = Visibility.Visible;
        StartOutsideClickWatch();
    }
    private StackPanel Group(string label, double width)
    {
        var group = new StackPanel { Width = width, Margin = new Thickness(0, 3, 14, 8) };
        group.Children.Add(new TextBlock { Text = label, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 10) });
        AppearanceControls.Children.Add(group); return group;
    }
    private void AddFontChoices()
    {
        var group = Group("文字のサイズ", 190);
        var presets = new StackPanel { Orientation = Orientation.Horizontal };
        var choices = new List<(double Value, System.Windows.Controls.Primitives.ToggleButton Button)>();
        void Refresh()
        {
            var pt = preferences.FontSize * 0.75;
            foreach (var choice in choices) choice.Button.IsChecked = Math.Abs(choice.Value - pt) < 0.001;
        }
        void Select(double pt)
        {
            preferences.FontSize = Math.Clamp(pt, 6, 52.5) / 0.75;
            ApplyAppearance(); Refresh();
        }
        foreach (var value in new double[] { 12, 18, 24, 36, 48 })
        {
            var button = PresetButton($"{value:0}", $"{value:0} pt");
            button.Click += (_, _) => Select(value);
            choices.Add((value, button)); presets.Children.Add(button);
        }
        group.Children.Add(presets); Refresh();
    }
    private void AddOpacityChoices()
    {
        var group = Group("背景不透明度", 190);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var choices = new List<(double Value, System.Windows.Controls.Primitives.ToggleButton Button)>();
        void Refresh()
        {
            foreach (var choice in choices) choice.Button.IsChecked = Math.Abs(choice.Value - preferences.Opacity) < 0.001;
        }
        foreach (var value in new double[] { .2, .4, .6, .8, 1 })
        {
            var button = PresetButton($"{value * 100:0}", $"不透明度 {value * 100:0}%");
            button.Click += (_, _) => { preferences.Opacity = value; ApplyAppearance(); Refresh(); };
            choices.Add((value, button)); row.Children.Add(button);
        }
        group.Children.Add(row); Refresh();
    }
    private System.Windows.Controls.Primitives.ToggleButton PresetButton(string label, string tooltip)
    {
        return new System.Windows.Controls.Primitives.ToggleButton
        {
            Content = label, ToolTip = tooltip, Width = 35, Height = 28,
            Margin = new Thickness(0, 0, 3, 0), Style = (Style)FindResource("PresetChoice")
        };
    }
    private void AddColor(string label, string value, Action<string> changed)
    {
        var group = Group(label, 80);
        var swatch = new Button { Height = 25, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value)), BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(2), ToolTip = "クリックして色を選択" };
        var menu = new ContextMenu { Background = new SolidColorBrush(Color.FromRgb(32, 32, 32)), Foreground = Brushes.White };
        colorMenus.Add(menu);
        var palette = new WrapPanel { Width = 192, Margin = new Thickness(8) };
        foreach (var hex in new[] { "#FFFFFF", "#EEEEEE", "#DDDDDD", "#CCCCCC", "#BBBBBB", "#AAAAAA", "#999999", "#888888", "#666666", "#444444", "#222222", "#000000" })
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var choice = new Button
            {
                Width = 28, Height = 28, Margin = new Thickness(2),
                Background = new SolidColorBrush(color), ToolTip = hex,
                BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1)
            };
            choice.Click += (_, _) =>
            {
                swatch.Background = new SolidColorBrush(color);
                changed(color.ToString());
                menu.IsOpen = false;
            };
            palette.Children.Add(choice);
        }
        menu.Items.Add(palette);
        swatch.Click += (_, _) => { menu.PlacementTarget = swatch; menu.IsOpen = true; };
        group.Children.Add(swatch);
    }
}









