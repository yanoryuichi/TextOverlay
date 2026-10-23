using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

namespace TextOverlay;
public partial class MainWindow
{
    // Check actual glyph coverage, not fallback rendering or the font's name.
    private static bool SupportsJapanese(FontFamily family)
    {
        const string sample = "あいうえおアイウエオ日本語漢字、。ー";
        foreach (var typeface in family.GetTypefaces())
        {
            try
            {
                if (typeface.TryGetGlyphTypeface(out var glyphs)
                    && sample.All(c => glyphs.CharacterToGlyphMap.TryGetValue(c, out var glyph) && glyph != 0))
                    return true;
            }
            catch (Exception ex) when (ex is System.IO.IOException or ArgumentException or NotSupportedException) { }
        }
        return false;
    }
    private static readonly Lazy<List<FontFamily>> JapaneseFonts = new(() =>
        Fonts.SystemFontFamilies.Where(SupportsJapanese).ToList());
    private FontFamily? originalBodyFont;
    private ComboBox? fontFamilyChoice;
    private sealed record FontOption(string Name, string Source)
    {
        public override string ToString() => Name;
    }
    private void ApplyBodyFont()
    {
        originalBodyFont ??= OverlayText.FontFamily;
        if (string.IsNullOrWhiteSpace(preferences.FontFamily))
        {
            OverlayText.FontFamily = originalBodyFont;
            return;
        }
        var installed = JapaneseFonts.Value.FirstOrDefault(f => string.Equals(f.Source, preferences.FontFamily, StringComparison.OrdinalIgnoreCase));
        if (installed == null) preferences.FontFamily = "";
        OverlayText.FontFamily = installed ?? originalBodyFont;
    }
    private void AddFontFamilyChoice()
    {
        var group = Group("本文フォント", 240);
        var language = XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.Name);
        var options = JapaneseFonts.Value.Select(f => new FontOption(
            f.FamilyNames.TryGetValue(language, out var localized) ? localized : f.Source, f.Source))
            .OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        options.Insert(0, new FontOption("標準（変更前のフォント）", ""));
        fontFamilyChoice = new ComboBox
        {
            ItemsSource = options, MaxDropDownHeight = 280, MinHeight = 28,
            IsTextSearchEnabled = true, SelectedItem = options.FirstOrDefault(f => f.Source == preferences.FontFamily) ?? options[0],
            ToolTip = "日本語のかな・漢字を収録したフォントを本文だけに適用します"
        };
        fontFamilyChoice.SelectionChanged += (_, _) =>
        {
            if (fontFamilyChoice.SelectedItem is FontOption selected)
            {
                preferences.FontFamily = selected.Source; ApplyBodyFont(); SavePreferences();
            }
        };
        group.Children.Add(fontFamilyChoice);
    }
    private bool IsFontPopupClick(Point point)
    {
        if (fontFamilyChoice?.IsDropDownOpen != true) return false;
        var popup = fontFamilyChoice.Template.FindName("PART_Popup", fontFamilyChoice) as Popup;
        return popup?.Child is FrameworkElement child && ContainsScreenPoint(child, point);
    }
}

