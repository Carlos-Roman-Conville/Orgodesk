using System.Drawing;
using Crc.AppShell.Ui;
using Crc.AppShell.WinForms;
using Orgodesk.App;
using Orgodesk.App.UI;
using Orgodesk.Core.Fences;
using Orgodesk.Core.Licensing;
using Orgodesk.Core.Persistence;
using Orgodesk.Core.Rules;
using static Orgodesk.Commands.Tests.Windows;

namespace Orgodesk.Commands.Tests;

/// <summary>
/// Wave 1: the kit's skin gives every button a 32 px minimum height and a 10.5 pt body font, larger than the 9 pt the
/// dialogs were laid out for. In every theme, every dialog shows its buttons and text whole: nothing outside its parent,
/// no button narrower than its text, no fixed-size label shorter than its wrapped text.
/// </summary>
[Collection("OrgoSkin.Source")]   // they set the kit's one static theme source: never two at once
public sealed class NothingCutOffTests
{
    public static TheoryData<string, string, bool> Cases()
    {
        var data = new TheoryData<string, string, bool>();
        foreach (var form in new[] { "settings", "properties", "rule", "snapshots", "licence" })
            foreach (var t in Themes.BuiltIn) { data.Add(form, t.Id, false); data.Add(form, t.Id, true); }
        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_dialog_shows_its_buttons_and_text_whole(string which, string themeId, bool dark)
    {
        var theme = OrgoTheme.From(Themes.BuiltIn.Single(t => t.Id == themeId), dark);
        using var d = new Desk();
        var problems = new List<string>();
        OnSta(() =>
        {
            OrgoSkin.Source = () => (new UiPreferences(), theme);
            try
            {
                if (which == "settings")
                {
                    using var f = Settings(d);
                    foreach (TabPage page in f.Tabs.TabPages) { f.Tabs.SelectedTab = page; Application.DoEvents(); problems.AddRange(Cut(f)); }
                    return;
                }
                var shared = new SharedLayout(d.Store, d.Lock);
                using var model = new DesktopModel(shared.Load(), new AppSettings());
                using var surface = new DesktopSurface(model, shared);
                using Form dialog = which switch
                {
                    "properties" => new FencePropertiesForm(model.Layout.ActivePage.Fences[0], model.Settings),
                    "rule" => new RuleEditForm(new Rule(), model.Layout),
                    "snapshots" => new SnapshotsForm(d.Store, model, surface),
                    _ => Licence(d),
                };
                dialog.StartPosition = FormStartPosition.Manual;
                dialog.Location = new Point(-20000, -20000);
                dialog.ShowInTaskbar = false;
                dialog.Show();
                Application.DoEvents();
                problems.AddRange(Cut(dialog));
                surface.Shutdown();
            }
            finally { OrgoSkin.Source = () => (new UiPreferences(), OrgoTheme.Light); }
        });
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static Orgodesk.App.UI.LicenseForm Licence(Desk d)
    {
        var store = new LicenseStore(Path.Combine(d.Root, "licence"));
        return new Orgodesk.App.UI.LicenseForm(store, store.LoadOrStart(DateTime.UtcNow), Sales.Config);   // a trial: the longest status sentence
    }

    /// <summary>Visible controls that are cut off, in words.</summary>
    private static IEnumerable<string> Cut(Form f)
    {
        foreach (var c in All(f).Where(c => c.Visible))
        {
            var p = c.Parent!;
            bool scrolls = p is ScrollableControl { AutoScroll: true };
            string name = $"{c.GetType().Name} '{c.Text}' in {p.GetType().Name}";
            if (!scrolls && c is not TabPage && !p.ClientRectangle.Contains(c.Bounds) && c.Width > 0 && c.Height > 0)
                yield return $"{name}: {c.Bounds} outside its parent's {p.ClientRectangle}";
            if (c is Button { Text.Length: > 0 } b)
            {
                var text = TextRenderer.MeasureText(b.Text.Replace("&", ""), b.Font);
                if (text.Width + 6 > b.Width) yield return $"{name}: text {text.Width} px in a {b.Width} px button";
            }
            if (c is Label { AutoSize: false, Text.Length: > 0 } l && l.Width > 0)
            {
                var room = l.ClientSize.Width - l.Padding.Horizontal;
                var text = TextRenderer.MeasureText(l.Text, l.Font, new Size(room, 0), TextFormatFlags.WordBreak);
                if (text.Height > l.ClientSize.Height - l.Padding.Vertical) yield return $"{name}: text {text.Height} px high in {l.ClientSize.Height - l.Padding.Vertical} px";
            }
        }
    }
}
