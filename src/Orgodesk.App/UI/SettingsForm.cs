using System.Drawing;
using System.Drawing.Text;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using Crc.AppShell.Ui;
using Crc.AppShell.WinForms;
using Orgo.Commands;
using Orgodesk.Core.Fences;
using Orgodesk.Core.Persistence;
using Orgodesk.Core.Rules;
using Orgodesk.Windows.Desktop;

namespace Orgodesk.App.UI;

/// <summary>The Orgos' own look, behavior and auto-sort rules, with Bit beside them. Non-modal; Apply pushes changes live.
/// The window takes the kit's theme (Wave 1); the Orgos on the desktop keep their own colours.</summary>
public sealed class SettingsForm : Form
{
    private readonly DesktopModel _model;
    private readonly LayoutStore _store;
    private readonly DesktopSurface _surface;

    // Appearance
    private const string AllOrgos = "All Orgos (default colors)";
    private readonly ComboBox _colorTarget = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly Button _resetColors = new() { Text = "Back to default colors", AutoSize = true, Visible = false };
    private readonly ColorPicker _fenceColor = new();
    private readonly ColorPicker _titleColor = new();
    private readonly ColorPicker _labelColor = new();
    private readonly ColorPicker _selectionColor = new();
    private readonly ComboBox _font = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly NumericUpDown _labelSize = new() { Minimum = 6, Maximum = 24, DecimalPlaces = 1, Increment = 0.5m, Width = 70 };
    private readonly NumericUpDown _titleSize = new() { Minimum = 6, Maximum = 28, DecimalPlaces = 1, Increment = 0.5m, Width = 70 };
    private readonly NumericUpDown _radius = new() { Minimum = 0, Maximum = 30, Width = 70 };
    private readonly ComboBox _iconSize = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 80 };
    private readonly NumericUpDown _cellW = new() { Minimum = 48, Maximum = 300, Width = 70 };
    private readonly NumericUpDown _cellH = new() { Minimum = 48, Maximum = 300, Width = 70 };
    private readonly NumericUpDown _titleH = new() { Minimum = 16, Maximum = 60, Width = 70 };
    private readonly CheckBox _shadow = new() { Text = "Label shadow", AutoSize = true };

    // Behavior
    private readonly CheckBox _quickHide = new() { Text = "Double-click empty desktop to hide / show icons", AutoSize = true };
    private readonly CheckBox _rightToggle = new() { Text = "Double right-click the desktop to switch the clone off and on (normal desktop while off)", AutoSize = true };
    private readonly CheckBox _snap = new() { Text = "Snap free icons to the grid", AutoSize = true };
    private readonly CheckBox _snapFences = new() { Text = "Snap Orgos to each other and to the screen edges", AutoSize = true };
    private readonly CheckBox _pages = new() { Text = "Enable desktop pages as well as presets (middle-drag or edge-drag to swipe, Ctrl+Left/Right)", AutoSize = true };
    private readonly NumericUpDown _swipe = new() { Minimum = 40, Maximum = 600, Width = 70 };
    private readonly CheckBox _dots = new() { Text = "Show page indicator dots", AutoSize = true };
    private readonly CheckBox _autostart = new() { Text = "Start with Windows", AutoSize = true };
    private readonly CheckBox _updates = new() { Text = "Tell me when a new version is out (checks once a day; nothing is installed for you)", AutoSize = true };

    // Rules
    private readonly ListView _rules = new() { View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false, Dock = DockStyle.Fill, CheckBoxes = true };
    private List<Rule> _ruleList = new();

    /// <summary>Bit (crc-appshell CompanionPanel): questions go to OrgoAI; a change it proposes opens Orgodesk's own Preview.</summary>
    internal readonly CompanionPanel Bit;
    internal readonly Button AppearanceButton = new AccessibleButton { Text = "Appearance...", AutoSize = true };
    internal readonly Label Status = new() { AutoSize = true, Text = "" };
    internal readonly TabControl Tabs = new() { Dock = DockStyle.Fill, AccessibleName = "Settings" };
    /// <summary>Shows the sentences of a change Bit proposed; true for the yes. Replaced by tests.</summary>
    internal Func<string, IReadOnlyList<string>, bool> ShowPreview;
    /// <summary>Shows layout.json as a command left it (the surface reads the desktop through the shell). Replaced by tests.</summary>
    internal Action Reload;
    // Orgodesk's own command host (no licence gate: this is the window), on the store OrgoAI's previews were saved in.
    private readonly CommandHost? _commands;

    /// <param name="agent">OrgoAI's companion agent, or null when OrgoAI is not installed (Bit then says the kit's sentence).</param>
    /// <param name="commands">Orgodesk's command host on this data folder, whose store holds the changes Bit proposes; null:
    /// they cannot be opened here.</param>
    public SettingsForm(DesktopModel model, LayoutStore store, DesktopSurface surface, ICompanionAgent? agent = null, CommandHost? commands = null)
    {
        _model = model;
        _store = store;
        _surface = surface;
        _commands = commands;

        Text = "Orgodesk settings";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(980, 600);
        MinimumSize = new Size(820, 520);
        ShowInTaskbar = true;
        UiScale.Apply(this);   // scale the 96-dpi layout at 125-200% (FC-35)

        Reload = surface.ReloadFromCommands;
        ShowPreview = (heading, sentences) =>
        {
            using var w = PreviewWindow.ForSentences("Orgodesk", heading, sentences);
            return w.ShowDialog(this) == DialogResult.OK;
        };
        // The context is the open tab and a count only: no Orgo names, paths or file names leave the window (OrgoAI D-5).
        Bit = new CompanionPanel(Program.CommandsName, agent, context: () => new Dictionary<string, string>
        {
            ["window"] = "settings",
            ["tab"] = Tabs.SelectedTab?.Text ?? "",
            ["orgos"] = _model.Layout.AllFences.Count().ToString(System.Globalization.CultureInfo.InvariantCulture),
        });
        // After the click returns, so the panel's button is not held while the Preview window is open (Orgodupe OD-16).
        Bit.PreviewRequested += p => BeginInvoke(() => _ = OpenBitChangeAsync(p));

        // "Orgo look" holds the Orgos' own look (colours, font, sizes). The kit's Appearance window changes this window's
        // theme; it never repaints the Orgos on the desktop, which keep their own colours (Wave 1).
        Tabs.TabPages.Add(BuildAppearanceTab());
        Tabs.TabPages.Add(BuildBehaviorTab());
        Tabs.TabPages.Add(BuildRulesTab());
        // The kit does not paint tab pages: without this they keep WinForms' light grey under the theme's light text in dark themes.
        foreach (TabPage page in Tabs.TabPages) page.UseVisualStyleBackColor = false;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
        var cancel = new AccessibleButton { Text = "&Close", AutoSize = true };
        var apply = new AccessibleButton { Text = "A&pply", AutoSize = true };
        var ok = new AccessibleButton { Text = "OK", AutoSize = true };
        cancel.Click += (_, _) => Close();
        apply.Click += (_, _) => Apply();
        ok.Click += (_, _) => { Apply(); Close(); };
        // The kit's suite-wide Appearance window (crc-appshell CA-16); its changes show in the windows opened next.
        AppearanceButton.Click += (_, _) => { using var a = new AppearanceWindow(); a.ShowDialog(this); };
        buttons.Controls.AddRange(new Control[] { cancel, apply, ok, AppearanceButton });
        AcceptButton = ok;
        CancelButton = cancel;
        AppearanceButton.TabIndex = 0; ok.TabIndex = 1; apply.TabIndex = 2; cancel.TabIndex = 3;   // tab in the order they appear (the panel lays out right to left)
        var statusRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(12, 0, 12, 0) };
        statusRow.Controls.Add(Status);

        var heading = new Label { Text = "Orgodesk settings", AutoSize = true };
        var promise = new Label { AutoSize = true, Text = "Your Orgos keep their own colours. Changes show on the desktop when you press Apply or OK." };
        var header = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(8, 8, 8, 0) };
        header.Controls.AddRange(new Control[] { heading, promise });
        OrgoSkin.MarkHeading(heading);
        OrgoSkin.MarkMuted(promise);
        OrgoSkin.MarkStatus(Status);

        var tabsFrame = Framed(Tabs, "Settings", DockStyle.Fill);
        var frame = Tabs.Parent!;   // the OrgoFrame: the skin paints it, and the pages follow it (a theme change too)
        frame.BackColorChanged += (_, _) => { foreach (TabPage page in Tabs.TabPages) page.BackColor = frame.BackColor; };
        var bitFrame = Framed(Bit, "Bit", DockStyle.Right, width: 320);
        Controls.Add(tabsFrame);
        Controls.Add(bitFrame);
        Controls.Add(header);
        Controls.Add(statusRow);
        Controls.Add(buttons);
        header.TabIndex = 0; tabsFrame.TabIndex = 1; statusRow.TabIndex = 2; buttons.TabIndex = 3; bitFrame.TabIndex = 4;   // reading order; the Add order above is for docking
        Load += (_, _) => LoadValues();
        OrgoSkin.Use(this);   // the kit look from the person's UI preferences, read when the window opens
    }

    /// <summary>
    /// <paramref name="inner"/> inside an <see cref="OrgoFrame"/> named <paramref name="name"/>, in a plain panel that gives the
    /// frame room round it so Arcade's stepped corners show (as Orgodupe's MainForm).
    /// </summary>
    private static Panel Framed(Control inner, string name, DockStyle dock, int width = 0)
    {
        var frame = new OrgoFrame { Dock = DockStyle.Fill, AccessibleName = name };
        inner.Dock = DockStyle.Fill;
        frame.Controls.Add(inner);
        var outer = new Panel { Dock = dock, Padding = new Padding(8, 4, 8, 4) };
        if (width > 0) outer.Width = width;
        outer.Controls.Add(frame);
        return outer;
    }

    /// <summary>
    /// A change Bit proposed (OrgoAI D-12): loaded from Orgodesk's own preview store, never from what the model said, shown
    /// as Orgodesk's own sentences in the kit's Preview window, and made through Orgodesk's command host (which keeps the
    /// layout as a snapshot first and takes the shared lock) only after the person's yes. Every refusal or failure is a
    /// sentence in the status line and Bit's speech.
    /// </summary>
    internal async Task OpenBitChangeAsync(CompanionPreview p)
    {
        void Say(string text) { Status.Text = text; Bit.Say(text); }
        if (_commands is null) { Say("This window cannot open changes Bit suggests."); return; }
        if (!string.Equals(p.Tool, Program.CommandsName, StringComparison.Ordinal)) { Say($"That change is for {p.Tool}, not Orgodesk. Open it there."); return; }
        StoredPreview stored;
        try
        {
            stored = _commands.Previews.Load(p.PreviewId, Program.CommandsName);
            _commands.Previews.CheckUsable(stored);
            if (stored.Kind != "other" || stored.Changes.Count == 0) throw new CommandException(Codes.BadArgs, "Bit can only suggest changes to your Orgos and desktop layout here.");
        }
        catch (CommandException e) { Say(e.Message); return; }

        if (!ShowPreview("Bit suggests this change to your desktop", stored.Changes)) { Say("Nothing was changed."); return; }
        // A change of the person's own still waiting to be saved goes to layout.json first, so the apply sees the desktop as
        // it is now (and refuses, changing nothing, if that is no longer the change shown).
        if (_surface.Shared.Holding) _surface.SaveNow();
        var request = new JsonObject
        {
            ["protocol"] = CommandHost.Protocol, ["verb"] = "apply", ["previewId"] = stored.Id, ["client"] = "orgodesk window",
        }.ToJsonString();
        UseWaitCursor = true;
        try
        {
            // An STA thread of its own: the tool may read the desktop through the shell (COM), as command mode does on its main thread.
            var answer = await OnSta(() => JsonNode.Parse(_commands.Handle(request))!.AsObject());
            if (answer["ok"]?.GetValue<bool>() != true) { Say("Nothing was changed: " + answer["error"]?["message"]); return; }
            Reload();   // the app's own signal says so too; this shows it now
            var undo = answer["result"]?["tool"]?["undo"]?.GetValue<string>();
            var before = undo is null ? null : System.Text.RegularExpressions.Regex.Match(undo, "snapshot_restore, name=\"([^\"]+)\"") is { Success: true } m ? m.Groups[1].Value : null;
            Say("Done: the change is on your desktop."
                + (before is null ? "" : $" To undo it, restore \"{before}\" in Layout snapshots."));
            Log.Info($"Bit's change {stored.Action} made (preview {stored.Id})");
            // The change may have added a rule: take the rules as they are now, or Apply would write the old list over it.
            _ruleList = _model.Layout.Rules.Select(r => r.Clone()).ToList();
            RefreshFenceList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or System.Text.Json.JsonException)
        {
            Log.Error("Bit's change failed", e);
            Say("Nothing was changed: " + e.Message);
        }
        finally { UseWaitCursor = false; }
    }

    private static Task<T> OnSta<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var t = new Thread(() => { try { done.SetResult(work()); } catch (Exception e) { done.SetException(e); } }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        return done.Task;
    }

    private static TableLayoutPanel Grid()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(10) };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return t;
    }

    private static void Row(TableLayoutPanel t, string label, Control c)
    {
        int r = t.RowCount++;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 5, 0, 0) }, 0, r);
        c.Anchor = AnchorStyles.Left;
        c.Margin = new Padding(3, 4, 3, 4);
        t.Controls.Add(c, 1, r);
    }

    private TabPage BuildAppearanceTab()
    {
        var page = new TabPage("Orgo look") { AutoScroll = true };   // the Orgos' own look; the window's theme is the kit's Appearance...
        var t = Grid();
        var targetRow = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0) };
        targetRow.Controls.AddRange(new Control[] { _colorTarget, _resetColors });
        // No margin above or below inside the row: the box grows when the skin sets its larger font, after the row was measured,
        // and its edge was cut by its own 3 px margin (the row's margin spaces it from the rows around).
        _colorTarget.Margin = _resetColors.Margin = new Padding(0, 0, 6, 0);
        Row(t, "Colors apply to", targetRow);
        _colorTarget.SelectedIndexChanged += (_, _) => LoadColorsForTarget();
        _resetColors.Click += (_, _) => ResetTargetColors();
        Row(t, "Orgo color", _fenceColor);
        Row(t, "Title bar color", _titleColor);
        Row(t, "Label color", _labelColor);
        Row(t, "Selection color", _selectionColor);
        using (var fonts = new InstalledFontCollection())
            foreach (var f in fonts.Families) _font.Items.Add(f.Name);
        Row(t, "Font", _font);
        Row(t, "Label size (pt)", _labelSize);
        Row(t, "Title size (pt)", _titleSize);
        foreach (var s in new[] { 32, 48, 64, 96, 128 }) _iconSize.Items.Add(s);
        Row(t, "Icon size (px at 100%)", _iconSize);
        Row(t, "Grid cell width", _cellW);
        Row(t, "Grid cell height", _cellH);
        Row(t, "Title bar height", _titleH);
        Row(t, "Corner radius", _radius);
        Row(t, "", _shadow);
        page.Controls.Add(t);
        return page;
    }

    private TabPage BuildBehaviorTab()
    {
        var page = new TabPage("Behavior") { AutoScroll = true };
        var t = Grid();
        Row(t, "", _quickHide);
        Row(t, "", _rightToggle);
        Row(t, "", _snap);
        Row(t, "", _snapFences);
        Row(t, "", _pages);
        Row(t, "Swipe distance (px)", _swipe);
        Row(t, "", _dots);
        Row(t, "", _autostart);
        if (Sales.UpdateUrl.Length > 0) Row(t, "", _updates);
        var help = new Label
        {
            AutoSize = true, MaximumSize = new Size(560, 0), Padding = new Padding(10),
            Text = "Tips: right-drag on empty desktop to draw a new Orgo. Double-click an Orgo title to roll it up. " +
                   "Drag icons between Orgos and the desktop. F2 renames, Delete recycles, Alt+Enter shows properties. " +
                   "Mouse wheel scrolls a full Orgo. Exit from the tray icon to bring the normal desktop icons back.",
        };
        page.Controls.Add(help);
        page.Controls.Add(t);
        return page;
    }

    private TabPage BuildRulesTab()
    {
        var page = new TabPage("Auto-sort rules");
        _rules.Columns.Add("On", 36);
        _rules.Columns.Add("Name", 130);
        _rules.Columns.Add("Kind", 90);
        _rules.Columns.Add("Pattern", 150);
        _rules.Columns.Add("Type", 70);
        _rules.Columns.Add("Target Orgo", 140);
        _rules.ItemChecked += (_, e) =>
        {
            if (e.Item.Tag is Rule r) r.Enabled = e.Item.Checked;
        };
        _rules.DoubleClick += (_, _) => EditRule();

        // Sized to their text: "Apply rules now" did not fit 100 px in the kit's 10.5 pt font (Wave 1).
        var side = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.TopDown, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, MinimumSize = new Size(120, 0), Padding = new Padding(6) };
        Button B(string text, EventHandler h) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(100, 0) }; b.Click += h; return b; }
        side.Controls.Add(B("&Add...", (_, _) => AddRule()));
        side.Controls.Add(B("&Edit...", (_, _) => EditRule()));
        side.Controls.Add(B("&Remove", (_, _) => RemoveRule()));
        side.Controls.Add(B("Move &up", (_, _) => MoveRule(-1)));
        side.Controls.Add(B("Move &down", (_, _) => MoveRule(1)));
        side.Controls.Add(new Label { Height = 12 });
        side.Controls.Add(B("Apply rules &now", (_, _) => { SaveRules(); _surface.ApplyRulesNow(); }));
        var hint = new Label
        {
            Dock = DockStyle.Bottom, AutoSize = false, Height = 52, Padding = new Padding(6),   // two lines of 9 pt plus padding (FC-53)
            Text = "Rules run top to bottom; the first match wins. New desktop items are sorted when they appear. \"Apply rules now\" sorts everything.",
        };
        page.Controls.Add(_rules);
        page.Controls.Add(side);
        page.Controls.Add(hint);
        return page;
    }

    private void LoadValues()
    {
        var s = _model.Settings;
        FillColorTargets();
        LoadColorsForTarget();
        _labelColor.Value = s.LabelColor;
        _selectionColor.Value = s.SelectionColor;
        _font.SelectedItem = _font.Items.Contains(s.LabelFont) ? s.LabelFont : "Segoe UI";
        _labelSize.Value = (decimal)Math.Clamp(s.LabelFontSize, 6, 24);
        _titleSize.Value = (decimal)Math.Clamp(s.TitleFontSize, 6, 28);
        _radius.Value = Math.Clamp(s.CornerRadius, 0, 30);
        _iconSize.SelectedItem = _iconSize.Items.Contains(s.IconSize) ? s.IconSize : 48;
        _cellW.Value = Math.Clamp(s.CellWidth, 48, 300);
        _cellH.Value = Math.Clamp(s.CellHeight, 48, 300);
        _titleH.Value = Math.Clamp(s.TitleBarHeight, 16, 60);
        _shadow.Checked = s.LabelShadow;
        _quickHide.Checked = s.QuickHideOnDoubleClick;
        _rightToggle.Checked = s.ToggleOnDoubleRightClick;
        _snap.Checked = s.SnapFreeIconsToGrid;
        _snapFences.Checked = s.SnapFences;
        _pages.Checked = s.EnablePages;
        _swipe.Value = Math.Clamp(s.PageSwipeThreshold, 40, 600);
        _dots.Checked = s.ShowPageIndicator;
        _autostart.Checked = s.StartWithWindows;
        _updates.Checked = s.CheckForUpdates;
        _ruleList = _model.Layout.Rules.Select(r => r.Clone()).ToList();
        RefreshFenceList();
    }

    private sealed record FenceEntry(string Id, string Title) { public override string ToString() => Title; }

    /// <summary>The fence the color pickers edit, or null for the global defaults.</summary>
    private Fence? TargetFence => _colorTarget.SelectedItem is FenceEntry e ? _model.Layout.FindFence(e.Id) : null;

    private void FillColorTargets()
    {
        var keep = (_colorTarget.SelectedItem as FenceEntry)?.Id;
        _colorTarget.BeginUpdate();
        _colorTarget.Items.Clear();
        _colorTarget.Items.Add(AllOrgos);
        foreach (var f in _model.Layout.AllFences.OrderBy(f => f.Title, StringComparer.CurrentCultureIgnoreCase))
            _colorTarget.Items.Add(new FenceEntry(f.Id, f.Title));
        _colorTarget.SelectedIndex = 0;
        if (keep != null)
            for (int i = 1; i < _colorTarget.Items.Count; i++)
                if (_colorTarget.Items[i] is FenceEntry e && e.Id == keep) { _colorTarget.SelectedIndex = i; break; }
        _colorTarget.EndUpdate();
    }

    private void LoadColorsForTarget()
    {
        var s = _model.Settings;
        var f = TargetFence;
        _fenceColor.Value = f?.Color ?? s.FenceColor;
        _titleColor.Value = f?.TitleColor ?? s.TitleBarColor;
        _resetColors.Visible = f != null;
        _resetColors.Enabled = f != null && (f.Color != null || f.TitleColor != null);
    }

    private void ResetTargetColors()
    {
        var f = TargetFence;
        if (f == null) return;
        f.Color = null;
        f.TitleColor = null;
        LoadColorsForTarget();
        _surface.SaveSoon();
        _surface.RequestRender();
    }

    /// <summary>Redraws the rules list and the color target list (fence titles may have changed).</summary>
    public void RefreshFenceList()
    {
        if (IsDisposed) return;
        FillColorTargets();
        _rules.BeginUpdate();
        _rules.Items.Clear();
        foreach (var r in _ruleList)
        {
            var fence = _model.Layout.FindFence(r.TargetFenceId);
            var li = new ListViewItem("") { Checked = r.Enabled, Tag = r };
            li.SubItems.Add(r.Name);
            li.SubItems.Add(r.Kind.ToString());
            li.SubItems.Add(r.Kind == RuleKind.ItemType ? "" : r.Pattern);
            li.SubItems.Add(r.ItemType.ToString());
            li.SubItems.Add(fence?.Title ?? "(missing Orgo)");
            _rules.Items.Add(li);
        }
        _rules.EndUpdate();
    }

    private void AddRule()
    {
        using var dlg = new RuleEditForm(new Rule(), _model.Layout);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _ruleList.Add(dlg.Result);
        RefreshFenceList();
    }

    private void EditRule()
    {
        if (_rules.SelectedItems.Count == 0 || _rules.SelectedItems[0].Tag is not Rule r) return;
        using var dlg = new RuleEditForm(r, _model.Layout);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        int idx = _ruleList.IndexOf(r);
        _ruleList[idx] = dlg.Result;
        RefreshFenceList();
        _rules.Items[idx].Selected = true;
    }

    private void RemoveRule()
    {
        if (_rules.SelectedItems.Count == 0 || _rules.SelectedItems[0].Tag is not Rule r) return;
        _ruleList.Remove(r);
        RefreshFenceList();
    }

    private void MoveRule(int delta)
    {
        if (_rules.SelectedItems.Count == 0 || _rules.SelectedItems[0].Tag is not Rule r) return;
        int idx = _ruleList.IndexOf(r), to = idx + delta;
        if (to < 0 || to >= _ruleList.Count) return;
        _ruleList.RemoveAt(idx);
        _ruleList.Insert(to, r);
        RefreshFenceList();
        _rules.Items[to].Selected = true;
    }

    private void SaveRules()
    {
        _model.Layout.Rules = _ruleList.Select(r => r.Clone()).ToList();
        _surface.SaveSoon();
    }

    private void Apply()
    {
        var s = _model.Settings;
        var target = TargetFence;
        if (target != null)
        {
            // Only the chosen Orgo changes; the defaults stay as they are.
            target.Color = _fenceColor.Value;
            target.TitleColor = _titleColor.Value;
            _resetColors.Enabled = true;
        }
        else
        {
            s.FenceColor = _fenceColor.Value;
            s.TitleBarColor = _titleColor.Value;
        }
        s.LabelColor = _labelColor.Value;
        s.SelectionColor = _selectionColor.Value;
        s.LabelFont = _font.SelectedItem as string ?? "Segoe UI";
        s.LabelFontSize = (float)_labelSize.Value;
        s.TitleFontSize = (float)_titleSize.Value;
        s.CornerRadius = (int)_radius.Value;
        s.IconSize = _iconSize.SelectedItem is int i ? i : 48;
        s.CellWidth = (int)_cellW.Value;
        s.CellHeight = (int)_cellH.Value;
        s.TitleBarHeight = (int)_titleH.Value;
        s.LabelShadow = _shadow.Checked;
        s.QuickHideOnDoubleClick = _quickHide.Checked;
        s.ToggleOnDoubleRightClick = _rightToggle.Checked;
        s.SnapFreeIconsToGrid = _snap.Checked;
        s.SnapFences = _snapFences.Checked;
        s.EnablePages = _pages.Checked;
        s.PageSwipeThreshold = (int)_swipe.Value;
        s.ShowPageIndicator = _dots.Checked;
        s.StartWithWindows = _autostart.Checked;
        s.CheckForUpdates = _updates.Checked;
        try { _store.SaveSettings(s); } catch (Exception ex) { Log.Error("Save settings failed", ex); }
        try { AutoStart.SetEnabled(s.StartWithWindows, Application.ExecutablePath); } catch (Exception ex) { Log.Error("Autostart failed", ex); }
        SaveRules();
        _surface.ApplySettings();
    }
}
