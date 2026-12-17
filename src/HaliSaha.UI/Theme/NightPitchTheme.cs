using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace HaliSaha.UI.Theme;

/// <summary>
/// Stitch "Night Pitch" tasarım sistemi — WinForms/DevExpress uyarlaması.
/// </summary>
public static class NightPitchTheme
{
    public static readonly Color Surface = Color.FromArgb(0x0F, 0x14, 0x12);
    public static readonly Color SurfacePanel = Color.FromArgb(0x1A, 0x22, 0x1F);
    public static readonly Color SurfacePanelElevated = Color.FromArgb(0x24, 0x2E, 0x2A);
    public static readonly Color SurfaceCard = Color.FromArgb(0xF4, 0xF7, 0xF5);
    public static readonly Color SurfaceCardSubtle = Color.FromArgb(0xE8, 0xF4, 0xE6);
    public static readonly Color OnSurface = Color.FromArgb(0xF4, 0xF7, 0xF5);
    public static readonly Color OnSurfaceMuted = Color.FromArgb(0xA7, 0xAC, 0xA9);
    public static readonly Color OnCard = Color.FromArgb(0x18, 0x1D, 0x1B);
    public static readonly Color OnCardMuted = Color.FromArgb(0x43, 0x48, 0x45);
    public static readonly Color Primary = Color.FromArgb(0x1F, 0x8A, 0x4C);
    public static readonly Color Accent = Color.FromArgb(0xC8, 0xF5, 0x31);
    public static readonly Color AccentHover = Color.FromArgb(0xDB, 0xFF, 0x6D);
    public static readonly Color OnAccent = Color.FromArgb(0x16, 0x1E, 0x00);
    public static readonly Color Danger = Color.FromArgb(0xE1, 0x1D, 0x48);
    public static readonly Color Warning = Color.FromArgb(0xF5, 0x9E, 0x0B);
    public static readonly Color Success = Color.FromArgb(0x16, 0xA3, 0x4A);
    public static readonly Color OutlineDark = Color.FromArgb(0x2C, 0x32, 0x2F);
    public static readonly Color OutlineLight = Color.FromArgb(0xC3, 0xC8, 0xC4);
    public static readonly Color PrimaryContainer = Color.FromArgb(0xC3, 0xFF, 0xCE);
    public static readonly Color WarningContainer = Color.FromArgb(0xFF, 0xEE, 0xDE);
    public static readonly Color DangerContainer = Color.FromArgb(0xFF, 0xED, 0xEC);
    public static readonly Color SuccessContainer = Color.FromArgb(0xC5, 0xFF, 0xC8);

    public static Font FontDisplay(float size = 22f) => new("Segoe UI Semibold", size, FontStyle.Bold);
    public static Font FontHeadline(float size = 14f) => new("Segoe UI Semibold", size, FontStyle.Bold);
    public static Font FontBody(float size = 10f) => new("Segoe UI", size, FontStyle.Regular);
    public static Font FontLabel(float size = 9.5f) => new("Segoe UI Semibold", size, FontStyle.Regular);

    public static void ApplyDarkForm(XtraForm form)
    {
        form.LookAndFeel.UseDefaultLookAndFeel = false;
        form.LookAndFeel.Style = LookAndFeelStyle.Flat;
        form.Appearance.BackColor = Surface;
        form.Appearance.Options.UseBackColor = true;
        form.BackColor = Surface;
        form.ForeColor = OnSurface;
    }

    public static void StyleAccentButton(SimpleButton btn)
    {
        btn.Appearance.BackColor = Accent;
        btn.Appearance.ForeColor = OnAccent;
        btn.Appearance.Font = FontLabel(10f);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.AppearanceHovered.BackColor = AccentHover;
        btn.AppearanceHovered.Options.UseBackColor = true;
        btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        btn.MinimumSize = new Size(120, 48);
    }

    public static void StylePrimaryButton(SimpleButton btn)
    {
        btn.Appearance.BackColor = Primary;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = FontLabel(10f);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        btn.MinimumSize = new Size(100, 44);
    }

    public static void StyleGhostButton(SimpleButton btn)
    {
        btn.Appearance.BackColor = SurfacePanel;
        btn.Appearance.ForeColor = OnSurface;
        btn.Appearance.BorderColor = OutlineDark;
        btn.Appearance.Font = FontLabel(10f);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseBorderColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        btn.MinimumSize = new Size(100, 48);
    }

    public static void StyleDangerButton(SimpleButton btn)
    {
        btn.Appearance.BackColor = Danger;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        btn.MinimumSize = new Size(100, 44);
    }

    public static void StyleCardGrid(GridControl grid, GridView view)
    {
        grid.LookAndFeel.UseDefaultLookAndFeel = false;
        grid.LookAndFeel.Style = LookAndFeelStyle.Flat;
        view.Appearance.Empty.BackColor = SurfaceCard;
        view.Appearance.Row.BackColor = SurfaceCard;
        view.Appearance.Row.ForeColor = OnCard;
        view.Appearance.OddRow.BackColor = SurfaceCardSubtle;
        view.Appearance.HeaderPanel.BackColor = SurfaceCardSubtle;
        view.Appearance.HeaderPanel.ForeColor = OnCardMuted;
        view.Appearance.HeaderPanel.Font = FontLabel(8.5f);
        view.Appearance.FocusedRow.BackColor = PrimaryContainer;
        view.Appearance.FocusedRow.ForeColor = OnCard;
        view.OptionsView.EnableAppearanceOddRow = true;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsBehavior.Editable = false;
        view.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
    }

    public static PanelControl CreateCardPanel()
    {
        var p = new PanelControl
        {
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
            Appearance = { BackColor = SurfaceCard, BorderColor = OutlineLight }
        };
        p.Appearance.Options.UseBackColor = true;
        p.Appearance.Options.UseBorderColor = true;
        p.LookAndFeel.UseDefaultLookAndFeel = false;
        p.LookAndFeel.Style = LookAndFeelStyle.Flat;
        return p;
    }

    public static LabelControl CreateMutedLabel(string text)
    {
        var lbl = new LabelControl { Text = text, AutoSizeMode = LabelAutoSizeMode.Horizontal };
        lbl.Appearance.ForeColor = OnSurfaceMuted;
        lbl.Appearance.Font = FontBody(9.5f);
        lbl.Appearance.Options.UseForeColor = true;
        lbl.Appearance.Options.UseFont = true;
        return lbl;
    }
}
