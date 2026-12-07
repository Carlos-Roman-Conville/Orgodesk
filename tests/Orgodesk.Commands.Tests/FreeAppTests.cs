using System.ComponentModel;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Orgodesk.App.UI;
using static Orgodesk.Commands.Tests.Windows;

namespace Orgodesk.Commands.Tests;

/// <summary>
/// Orgodesk is free from 1.2.0 (Rex, 2026-12-07, suite ROLLOUT-PLAN.md decision 4): no trial, no licence window, no key
/// checks. What older paid versions left behind (license.json, HKCU\Software\Orgodesk TrialStart and Activated) stays
/// where it is, unread and untouched. Only the AI connection is sold (CommandGateTests).
/// </summary>
public sealed class FreeAppTests
{
    private static string Src([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src"));
    private static readonly string SrcDir = Src();

    [Fact]
    public void An_expired_and_refunded_licence_from_an_old_version_changes_nothing_and_the_tray_sells_nothing()
    {
        using var d = new Desk();
        var licence = Path.Combine(d.Data, "license.json");
        const string old = """{"FirstRunUtc":"2026-01-01T00:00:00Z","LastSeenUtc":"2026-02-01T00:00:00Z","Key":"REFUNDED-KEY","LastVerifiedUtc":"2026-01-02T00:00:00Z","Revoked":true}""";
        File.WriteAllText(licence, old);
        var items = new List<string>();
        OnSta(() =>
        {
            using var tray = new TrayContext(d.Store, d.Lock);
            var icon = (NotifyIcon)typeof(TrayContext).GetField("_tray", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(tray)!;
            var menu = icon.ContextMenuStrip!;
            typeof(ToolStripDropDown).GetMethod("OnOpening", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(menu, new object[] { new CancelEventArgs() });
            items.AddRange(menu.Items.Cast<ToolStripItem>().Select(i => i.Text ?? ""));
        });
        Assert.Contains("AI connection...", items);                                   // the one thing sold stays
        Assert.DoesNotContain(items, t => Regex.IsMatch(t, @"licen|trial|buy|\bpro\b|key", RegexOptions.IgnoreCase));
        Assert.Equal(old, File.ReadAllText(licence));                                 // never rewritten, never deleted
    }

    [Fact]
    public void No_code_reads_or_deletes_the_old_licence_file_or_the_old_registry_values()
    {
        Assert.True(Directory.Exists(SrcDir), SrcDir);
        var found = Directory.EnumerateFiles(SrcDir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .SelectMany(f => File.ReadAllLines(f).Select((line, i) => (f, i, line)))
            .Where(x => !x.line.TrimStart().StartsWith("//") && !x.line.TrimStart().StartsWith("///"))
            .Where(x => Regex.IsMatch(x.line, @"""license\.json""|""TrialStart""|""Activated""|@""Software\\Orgodesk""|LicenseStore|GumroadVerifier"))
            .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}: {x.line.Trim()}")
            .ToList();
        Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void Sales_keeps_only_the_AI_connection()
    {
        var names = typeof(Orgodesk.App.Sales).GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Select(m => m.Name).ToList();
        Assert.Contains("Commands", names);
        foreach (var gone in new[] { "ProductId", "Config", "Premium", "ProFreeForNow", "ProProductId", "BuyUrl" })
            Assert.DoesNotContain(gone, names);
    }
}
