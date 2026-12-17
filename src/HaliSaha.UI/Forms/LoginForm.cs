using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI.Forms;

public class LoginForm : XtraForm
{
    private readonly IAuthService _auth;
    private readonly IServiceProvider _services;
    private readonly TextEdit _txtUser = new();
    private readonly TextEdit _txtPass = new();
    private readonly SimpleButton _btnGiris = new();
    private readonly SimpleButton _btnMusteri = new();

    public LoginForm(IAuthService auth, IServiceProvider services)
    {
        _auth = auth;
        _services = services;
        Text = "HaliSaha — Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        FormBorderStyle = FormBorderStyle.Sizable;
        NightPitchTheme.ApplyDarkForm(this);

        // Üst bar
        var top = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = NightPitchTheme.SurfacePanel
        };
        var topLeft = new Label
        {
            Text = "●  Merkez Tesis • Windows Masaüstü İstemcisi",
            ForeColor = NightPitchTheme.OnSurface,
            Font = NightPitchTheme.FontLabel(9f),
            AutoSize = true,
            Location = new Point(24, 16)
        };
        var topRight = new Label
        {
            Text = DateTime.Now.ToString("dd MMM yyyy • HH:mm"),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Font = NightPitchTheme.FontBody(9f),
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        top.Controls.Add(topLeft);
        top.Controls.Add(topRight);
        top.Resize += (_, _) => topRight.Location = new Point(top.Width - topRight.Width - 24, 16);

        // Alt bar
        var bottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            BackColor = NightPitchTheme.SurfacePanel
        };
        bottom.Controls.Add(new Label
        {
            Text = "HaliSaha Otomasyon • Yerel Sunucu Bağlantısı: Aktif",
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Font = NightPitchTheme.FontBody(8.5f),
            AutoSize = true,
            Location = new Point(24, 12)
        });
        var tema = new Label
        {
            Text = "Night Pitch Tema",
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Font = NightPitchTheme.FontBody(8.5f),
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        bottom.Controls.Add(tema);
        bottom.Resize += (_, _) => tema.Location = new Point(bottom.Width - tema.Width - 24, 12);

        // Kart
        var card = new Panel
        {
            Size = new Size(440, 520),
            BackColor = NightPitchTheme.SurfacePanel
        };

        var brand = new Panel
        {
            Dock = DockStyle.Top,
            Height = 150,
            BackColor = NightPitchTheme.SurfacePanel
        };
        var logo = new Panel
        {
            Size = new Size(56, 56),
            BackColor = NightPitchTheme.Primary,
            Location = new Point(192, 24)
        };
        var title = new Label
        {
            Text = "HaliSaha",
            Font = NightPitchTheme.FontDisplay(28f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(140, 90)
        };
        var sub = new Label
        {
            Text = "Halı Saha Otomasyon Sistemi",
            Font = NightPitchTheme.FontBody(10f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(120, 128)
        };
        brand.Controls.AddRange([logo, title, sub]);

        var formPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(28)
        };

        var lblUser = new Label
        {
            Text = "Kullanıcı Adı",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            Location = new Point(28, 24),
            AutoSize = true
        };
        _txtUser.Location = new Point(28, 50);
        _txtUser.Size = new Size(384, 40);
        _txtUser.Properties.NullValuePrompt = "Kullanıcı adınız";
        _txtUser.Text = "admin";
        _txtUser.Properties.Appearance.Font = NightPitchTheme.FontBody(11f);

        var lblPass = new Label
        {
            Text = "Şifre",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            Location = new Point(28, 110),
            AutoSize = true
        };
        _txtPass.Location = new Point(28, 136);
        _txtPass.Size = new Size(384, 40);
        _txtPass.Properties.UseSystemPasswordChar = true;
        _txtPass.Text = "admin123";
        _txtPass.Properties.Appearance.Font = NightPitchTheme.FontBody(11f);

        _btnGiris.Text = "Personel / Admin Girişi  →";
        _btnGiris.Location = new Point(28, 200);
        _btnGiris.Size = new Size(384, 52);
        NightPitchTheme.StyleAccentButton(_btnGiris);
        _btnGiris.Click += async (_, _) => await GirisAsync();

        _btnMusteri.Text = "Oyuncu & Takım Portalı";
        _btnMusteri.Location = new Point(28, 264);
        _btnMusteri.Size = new Size(384, 44);
        NightPitchTheme.StylePrimaryButton(_btnMusteri);
        _btnMusteri.Click += (_, _) =>
        {
            using var musteriLogin = _services.GetRequiredService<MusteriLoginForm>();
            if (musteriLogin.ShowDialog(this) == DialogResult.OK && Oturum.MusteriMi)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        };

        var note = new Label
        {
            Text = "Admin/personel yukarıdan; oyuncular portal butonu ile telefon+şifre (demo: 123456)",
            Font = NightPitchTheme.FontBody(8.5f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Location = new Point(28, 320),
            Size = new Size(384, 48),
            TextAlign = ContentAlignment.TopCenter
        };

        formPanel.Controls.AddRange([lblUser, _txtUser, lblPass, _txtPass, _btnGiris, _btnMusteri, note]);
        card.Controls.Add(formPanel);
        card.Controls.Add(brand);

        var center = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface };
        center.Controls.Add(card);
        center.Resize += (_, _) =>
        {
            card.Left = Math.Max(0, (center.Width - card.Width) / 2);
            card.Top = Math.Max(20, (center.Height - card.Height) / 2);
        };

        Controls.Add(center);
        Controls.Add(top);
        Controls.Add(bottom);
        AcceptButton = _btnGiris;
    }

    private async Task GirisAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var user = await _auth.GirisYapAsync(_txtUser.Text.Trim(), _txtPass.Text);
            if (user is null)
            {
                XtraMessageBox.Show("Kullanıcı adı veya şifre hatalı.", "Giriş");
                return;
            }

            Oturum.Baslat(user);
            DialogResult = DialogResult.OK;
            Close();
        }, _btnGiris);
    }
}
