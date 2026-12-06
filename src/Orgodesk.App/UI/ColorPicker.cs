using System.Drawing;
using System.Windows.Forms;

namespace Orgodesk.App.UI;

/// <summary>A color swatch button plus an alpha spinner, editing one "#AARRGGBB" value.</summary>
public sealed class ColorPicker : FlowLayoutPanel
{
    // Sized to its text: the kit's body font is larger than the old 9 pt, and "#3399FF" was cut at 100%.
    private readonly Swatch _swatch = new() { AutoSize = true, MinimumSize = new Size(84, 24), Text = "#000000", FlatStyle = FlatStyle.Flat };
    private readonly NumericUpDown _alpha = new() { Minimum = 0, Maximum = 255, Width = 56 };
    private Color _rgb = Color.Gray;

    public event EventHandler? ValueChanged;

    public ColorPicker()
    {
        AutoSize = true;
        FlowDirection = FlowDirection.LeftToRight;
        WrapContents = false;
        Margin = new Padding(0);
        _swatch.Click += (_, _) =>
        {
            using var dlg = new ColorDialog { Color = _rgb, FullOpen = true };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            _rgb = dlg.Color;
            Refresh();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        };
        _alpha.ValueChanged += (_, _) => { Refresh(); ValueChanged?.Invoke(this, EventArgs.Empty); };
        _swatch.AccessibleName = "Color (press Enter to change)";
        _alpha.AccessibleName = "Transparency, 0 to 255";
        Controls.Add(_swatch);
        Controls.Add(new Label { Text = "alpha", AutoSize = true, Padding = new Padding(6, 5, 2, 0) });
        Controls.Add(_alpha);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]   // runtime-only value (WFO1000, .NET 10)
    public string Value
    {
        get => ColorUtil.ToHex(Color.FromArgb((int)_alpha.Value, _rgb));
        set
        {
            var c = ColorUtil.Parse(value, Color.FromArgb(140, 30, 30, 30));
            _rgb = Color.FromArgb(c.R, c.G, c.B);
            _alpha.Value = c.A;
            Refresh();
        }
    }

    private static double Lum(Color c)
    {
        static double F(int v) { var s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * F(c.R) + 0.7152 * F(c.G) + 0.0722 * F(c.B);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Refresh();
    }

    public override void Refresh()
    {
        // Windows draws a disabled button's text in GrayText whatever ForeColor says; on a dark swatch that was
        // unreadable (FC-53), so a disabled swatch uses the dialog background instead (GrayText on it is 4.5:1).
        _swatch.Text = $"#{_rgb.R:X2}{_rgb.G:X2}{_rgb.B:X2}";   // the value in words, so the swatch is not colour alone
        _swatch.Show(Enabled ? _rgb : SystemColors.Control, Lum(_rgb) > 0.179 ? Color.Black : Color.White);   // 0.179 = where black and white give equal WCAG contrast
        base.Refresh();
    }

    /// <summary>The colour the swatch shows (tests).</summary>
    internal Color Shown => _swatch.BackColor;
    internal Button SwatchControl => _swatch;

    /// <summary>
    /// A button that shows the Orgo colour it edits. The kit's skin paints every button in the theme's colours (Wave 1);
    /// this one ignores that, so an Orgo colour is always shown as itself in every theme, light or dark.
    /// </summary>
    private sealed class Swatch : Button
    {
        public override Color BackColor { get => base.BackColor; set { } }
        public override Color ForeColor { get => base.ForeColor; set { } }

        public void Show(Color back, Color fore)
        {
            base.BackColor = back;
            base.ForeColor = fore;
            FlatAppearance.MouseOverBackColor = back;
            FlatAppearance.MouseDownBackColor = back;
        }
    }
}
