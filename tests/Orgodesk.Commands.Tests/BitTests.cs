using System.Text.Json.Nodes;
using Crc.AppShell.Ui;
using Crc.AppShell.WinForms;
using static Orgodesk.Commands.Tests.Windows;

namespace Orgodesk.Commands.Tests;

/// <summary>
/// Wave 1 (copied from Orgodupe's BitTests): Bit in Orgodesk's settings window. With no agent Bit says the kit's sentence and
/// the window works as before. A change an agent proposes is read from Orgodesk's own preview store (as OrgoAI's host leaves
/// it after <c>--orgo-command</c>), shown as Orgodesk's own sentences in the kit's Preview, and made only after the yes,
/// under the shared lock, with the layout kept as a snapshot first.
/// </summary>
public sealed class BitTests
{
    /// <summary>What command mode (OrgoAI's host running Orgodesk.exe --orgo-command) leaves: a preview id in the store.</summary>
    private static string CommandPreview(Desk d, string action = "new_group", JsonObject? args = null)
    {
        var p = d.Ask("preview", action, args ?? new JsonObject { ["name"] = "Games" });
        Assert.True(p["ok"]!.GetValue<bool>(), p.ToJsonString());
        return Desk.Id(p);
    }

    private sealed class Agent(CompanionReply reply) : ICompanionAgent
    {
        public CompanionQuestion? Asked;
        public Task<CompanionReply> AskAsync(CompanionQuestion q, CancellationToken ct) { Asked = q; return Task.FromResult(reply); }
    }

    private static bool HasGroup(Desk d, string title) => d.Layout.AllFences.Any(f => f.Title == title);

    [Fact]
    public void With_no_agent_Bit_says_the_kits_sentence_and_the_window_works_as_before()
    {
        using var d = new Desk();
        OnSta(() =>
        {
            using var f = Settings(d, agent: null);
            Assert.True(f.Bit.Visible);
            f.Bit.Question.Text = "How do I make a new Orgo?";
            f.Bit.AskButton.PerformClick();
            Assert.Equal(CompanionPanel.NoAgentSentence, f.Bit.Speech.Text);
            Assert.False(f.Bit.ShowChange.Visible);
            Assert.Equal(["Orgo look", "Behavior", "Auto-sort rules"], f.Tabs.TabPages.Cast<TabPage>().Select(t => t.Text));
        });
        Assert.Equal(2, d.Layout.AllFences.Count());
    }

    [Fact]
    public void A_change_Bit_proposes_opens_Orgodesks_Preview_and_is_made_only_after_the_yes()
    {
        using var d = new Desk();
        string id = CommandPreview(d);
        var agent = new Agent(new CompanionReply("A Games Orgo would help. See the change.", new CompanionPreview(DeskTool.ToolName, id)));
        OnSta(() =>
        {
            using var f = Settings(d, agent);
            string? heading = null;
            IReadOnlyList<string>? said = null;
            f.ShowPreview = (h, s) => { heading = h; said = s; Assert.False(HasGroup(d, "Games")); return true; };   // nothing made before the yes
            f.Bit.Question.Text = "Make me an Orgo for games";
            f.Bit.AskButton.PerformClick();
            Until(() => f.Bit.ShowChange.Visible, "the See the change button");
            f.Bit.ShowChange.PerformClick();
            Until(() => f.Status.Text.StartsWith("Done", StringComparison.Ordinal), "the result");
            Assert.Matches("^Done: the change is on your desktop\\. To undo it, restore \"Before AI change [^\"]+\" in Layout snapshots\\.$", f.Status.Text);
            Assert.Equal(f.Status.Text, f.Bit.Speech.Text);
            Assert.Equal("Bit suggests this change to your desktop", heading);
            Assert.Contains(said!, s => s.Contains("Games", StringComparison.Ordinal));
        });
        Assert.True(HasGroup(d, "Games"));
        Assert.Contains(d.Store.ListSnapshots(), s => s.Name.StartsWith(DeskTool.BeforePrefix, StringComparison.Ordinal));   // the undo
        // Only the window, the tab and a count go to the agent: no Orgo names or paths (OrgoAI D-5).
        Assert.Equal(new Dictionary<string, string> { ["window"] = "settings", ["tab"] = "Orgo look", ["orgos"] = "2" }, agent.Asked!.Context);
    }

    [Fact]
    public void Cancel_in_the_Preview_changes_nothing_and_the_preview_can_still_be_applied()
    {
        using var d = new Desk();
        string id = CommandPreview(d);
        OnSta(() =>
        {
            using var f = Settings(d);
            f.ShowPreview = (_, _) => false;
            Wait(f.OpenBitChangeAsync(new CompanionPreview(DeskTool.ToolName, id)));
            Assert.Equal("Nothing was changed.", f.Status.Text);
        });
        Assert.False(HasGroup(d, "Games"));
        Assert.True(d.Ask("apply", previewId: id)["ok"]!.GetValue<bool>());          // not used up
    }

    [Fact]
    public void A_rule_Bit_adds_is_kept_when_the_person_then_presses_Apply()
    {
        using var d = new Desk();
        string id = CommandPreview(d, "add_rule", new JsonObject
        {
            ["group"] = "Work", ["match"] = new JsonObject { ["ext"] = new JsonArray("pdf") },
        });
        OnSta(() =>
        {
            using var f = Settings(d);
            f.ShowPreview = (_, _) => true;
            Wait(f.OpenBitChangeAsync(new CompanionPreview(DeskTool.ToolName, id)));
            Assert.StartsWith("Done: the change is on your desktop.", f.Status.Text);
            var apply = All(f).OfType<Button>().Single(b => b.Text == "A&pply");
            apply.PerformClick();                                                   // the window's own rule list must not write over it
            f.Close();
        });
        Assert.Contains(d.Layout.Rules, r => r.TargetFenceId == "work");
    }

    [Fact]
    public void A_change_for_another_tool_a_bad_id_or_an_applied_preview_is_refused_in_words()
    {
        using var d = new Desk();
        string id = CommandPreview(d);
        Assert.True(d.Ask("apply", previewId: id)["ok"]!.GetValue<bool>());
        OnSta(() =>
        {
            using var f = Settings(d);
            f.ShowPreview = (_, _) => throw new InvalidOperationException("the Preview opened");
            Wait(f.OpenBitChangeAsync(new CompanionPreview("orgofolder", id)));
            Assert.Equal("That change is for orgofolder, not Orgodesk. Open it there.", f.Status.Text);
            Wait(f.OpenBitChangeAsync(new CompanionPreview(DeskTool.ToolName, "../../evil")));
            Assert.StartsWith("A preview id is 32 letters", f.Status.Text);
            Wait(f.OpenBitChangeAsync(new CompanionPreview(DeskTool.ToolName, id)));
            Assert.Contains("was applied already", f.Status.Text);
        });
        OnSta(() =>
        {
            using var f = Settings(d, commands: false);
            Wait(f.OpenBitChangeAsync(new CompanionPreview(DeskTool.ToolName, id)));
            Assert.Equal("This window cannot open changes Bit suggests.", f.Status.Text);
        });
    }

    [Fact]
    public void While_a_command_holds_the_lock_the_yes_says_busy_and_uses_nothing_up()
    {
        using var d = new Desk();
        string id = CommandPreview(d);
        using (new LockHolder(d.Lock))
        {
            OnSta(() =>
            {
                using var f = Settings(d);
                f.ShowPreview = (_, _) => true;
                Wait(f.OpenBitChangeAsync(new CompanionPreview(DeskTool.ToolName, id)));
                Assert.StartsWith("Nothing was changed: ", f.Status.Text);
                Assert.False(f.UseWaitCursor);                                      // not left busy
            });
        }
        Assert.False(HasGroup(d, "Games"));
        Assert.True(d.Ask("apply", previewId: id)["ok"]!.GetValue<bool>());
    }
}
