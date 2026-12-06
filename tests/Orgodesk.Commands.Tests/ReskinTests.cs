using System.Drawing;
using Crc.AppShell.Ui;
using Crc.AppShell.WinForms;
using Orgodesk.App.UI;
using static Orgodesk.Commands.Tests.Windows;

namespace Orgodesk.Commands.Tests;

/// <summary>
/// Wave 1: Orgodesk's windows take the kit's look (Arcade, Clean, Brutalist; light and dark), and the Orgos keep their own:
/// the theme never changes an Orgo colour, never shows one as the theme's button colour, and the desktop's drawing code
/// does not read the kit's theme at all.
/// </summary>
[Collection("OrgoSkin.Source")]   // they set the kit's one static theme source: never two at once
public sealed class ReskinTests
{
    public static TheoryData<string, bool> Looks()
    {
        var data = new TheoryData<string, bool>();
        foreach (var t in Themes.BuiltIn) { data.Add(t.Id, false); data.Add(t.Id, true); }
        return data;
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void The_settings_window_takes_the_theme_and_the_Orgo_colours_stay_their_own(string themeId, bool dark)
    {
        var theme = OrgoTheme.From(Themes.BuiltIn.Single(t => t.Id == themeId), dark);
        using var d = new Desk(l => l.ActivePage.Fences[0].Color = "#C0123456");   // "Projects" has a colour of its own
        d.Store.SaveSettings(new Orgodesk.Core.Persistence.AppSettings { FenceColor = "#80AA5500", TitleBarColor = "#C0225588", LabelColor = "#FFEEDD11" });
        var settingsBefore = File.ReadAllText(d.Store.SettingsPath);
        OnSta(() =>
        {
            OrgoSkin.Source = () => (new UiPreferences(), theme);
            try
            {
                using var f = Settings(d);
                Assert.Equal(theme.Window, f.BackColor);                                          // the kit painted the window
                Assert.Single(All(f).OfType<OrgoFrame>(), x => x.AccessibleName == "Bit");
                Assert.Single(All(f).OfType<OrgoFrame>(), x => x.AccessibleName == "Settings");
                Assert.True(f.AppearanceButton.Visible);
                var pickers = All(f).OfType<ColorPicker>().ToList();
                var defaults = d.Store.LoadSettings();
                Assert.Equal(Rgb(defaults.FenceColor), pickers[0].Shown);                          // Orgo colour: the person's, not the theme's
                Assert.Equal(Rgb(defaults.TitleBarColor), pickers[1].Shown);
                Assert.Equal(Rgb(defaults.LabelColor), pickers[2].Shown);
                Assert.Equal(Rgb(defaults.SelectionColor), pickers[3].Shown);
                var combo = All(f).OfType<ComboBox>().First();                                    // "Colors apply to"
                combo.SelectedIndex = combo.Items.Cast<object>().ToList().FindIndex(o => o.ToString() == "Projects");
                Assert.Equal(Color.FromArgb(0x12, 0x34, 0x56), pickers[0].Shown);
                OrgoSkin.Refresh(f);                                                              // a theme change while open
                Assert.Equal(Color.FromArgb(0x12, 0x34, 0x56), pickers[0].Shown);
                // The tab pages take the frame's panel colour, so the theme's text is readable on them (in dark themes the
                // pages stayed WinForms' light grey under light text: seen in the Wave 1 VM screenshots).
                foreach (TabPage page in f.Tabs.TabPages) Assert.Equal(theme.Panel, page.BackColor);
                // Every swatch shows its whole value in the kit's (larger) font.
                foreach (var p in pickers)
                    Assert.True(TextRenderer.MeasureText(p.SwatchControl.Text, p.SwatchControl.Font).Width + 8 <= p.SwatchControl.Width,
                        $"'{p.SwatchControl.Text}' is cut in a {p.SwatchControl.Width} px swatch");
            }
            finally { OrgoSkin.Source = () => (new UiPreferences(), OrgoTheme.Light); }          // as SkinSource leaves it for other tests
        });
        Assert.Equal(settingsBefore, File.ReadAllText(d.Store.SettingsPath));                     // opening and painting saved nothing
        Assert.Equal("#C0123456", d.Layout.ActivePage.Fences[0].Color);
    }

    [Fact]
    public void The_desktop_drawing_code_never_reads_the_kits_theme()
    {
        string ui = Path.GetFullPath(Path.Combine(Here(), "..", "..", "src", "Orgodesk.App", "UI"));
        foreach (var file in new[] { "SurfaceRenderer.cs", "DesktopSurface.cs", "DesktopModel.cs" })
        {
            var code = File.ReadAllText(Path.Combine(ui, file));
            Assert.DoesNotContain("OrgoTheme", code);
            Assert.DoesNotContain("OrgoSkin", code);
            Assert.DoesNotContain("UiPreferences", code);
        }
    }

    private static Color Rgb(string hex) { var c = ColorUtil.Parse(hex, Color.Empty); return Color.FromArgb(c.R, c.G, c.B); }

    private static string Here([System.Runtime.CompilerServices.CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;
}
