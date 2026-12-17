using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>C1 — Müşteri Giriş / Kayıt.</summary>
public class MusteriLoginForm : XtraForm
{
    private readonly IMusteriService _musteriService;
    private readonly TextEdit _txtTelefon = new();
    private readonly TextEdit _txtSifre = new();
    private readonly TextEdit _txtAdSoyad = new();
    private readonly TextEdit _txtTakim = new();
    private readonly SimpleButton _btnGiris = new();
    private readonly SimpleButton _tabGiris = new();
    private readonly SimpleButton _tabKayit = new();
    private readonly Panel _kayitAlan = new();
    private bool _kayitModu;

    public MusteriLoginForm(IMusteriService musteriService)
    {
        _musteriService = musteriService;
        Text = "HaliSaha Rezervasyon — Müşteri Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        NightPitchTheme.ApplyDarkForm(this);
        BuildUi();
    }

    private void BuildUi()
    {
        var top = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = NightPitchTheme.SurfacePanel
        };
        top.Controls.Add(new Label
        {
            Text = "●  HaliSaha Oyuncu & Takım Portalı",
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 16)
        });
        var topRight = new Label
        {
            Text = "Merkez Tesis • " + DateTime.Now.ToString("dd MMM yyyy", new System.Globalization.CultureInfo("tr-TR")),
            Font = NightPitchTheme.FontBody(9f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        top.Controls.Add(topRight);
        top.Resize += (_, _) => topRight.Location = new Point(top.Width - topRight.Width - 24, 16);

        var bottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            BackColor = NightPitchTheme.SurfacePanel
        };
        bottom.Controls.Add(new Label
        {
            Text = "HaliSaha Otomasyon • Merkez Tesis — İstanbul",
            Font = NightPitchTheme.FontBody(8.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 12)
        });
        var online = new Label
        {
            Text = "7/24 Online Rezervasyon",
            Font = NightPitchTheme.FontBody(8.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        bottom.Controls.Add(online);
        bottom.Resize += (_, _) => online.Location = new Point(bottom.Width - online.Width - 24, 12);

        var card = new Panel
        {
            Size = new Size(460, 560),
            BackColor = NightPitchTheme.SurfacePanel
        };

        var brand = new Panel
        {
            Dock = DockStyle.Top,
            Height = 210,
            BackColor = NightPitchTheme.SurfacePanel,
            Padding = new Padding(24)
        };
        var logo = new Panel
        {
            Size = new Size(48, 48),
            BackColor = NightPitchTheme.Primary,
            Location = new Point(206, 20)
        };
        brand.Controls.Add(logo);
        brand.Controls.Add(new Label
        {
            Text = "HaliSaha Rezervasyon",
            Font = NightPitchTheme.FontDisplay(20f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(90, 80)
        });
        brand.Controls.Add(new Label
        {
            Text = "Sahanı saniyeler içinde seç, maç öncesi ekipmanını hazırla",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Size = new Size(400, 36),
            TextAlign = ContentAlignment.TopCenter,
            Location = new Point(30, 118)
        });

        _tabGiris.Text = "Giriş Yap";
        _tabGiris.Size = new Size(190, 44);
        _tabGiris.Location = new Point(28, 158);
        NightPitchTheme.StylePrimaryButton(_tabGiris);
        _tabGiris.Click += (_, _) => SetMod(false);

        _tabKayit.Text = "Kayıt Ol";
        _tabKayit.Size = new Size(190, 44);
        _tabKayit.Location = new Point(230, 158);
        NightPitchTheme.StyleGhostButton(_tabKayit);
        _tabKayit.Click += (_, _) => SetMod(true);

        brand.Controls.Add(_tabGiris);
        brand.Controls.Add(_tabKayit);

        var formPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(28)
        };

        _kayitAlan.Location = new Point(28, 16);
        _kayitAlan.Size = new Size(384, 110);
        _kayitAlan.Visible = false;
        _kayitAlan.Controls.Add(new Label
        {
            Text = "Ad Soyad",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            AutoSize = true,
            Location = new Point(0, 0)
        });
        _txtAdSoyad.Location = new Point(0, 22);
        _txtAdSoyad.Size = new Size(384, 36);
        _txtAdSoyad.Properties.NullValuePrompt = "Adınız Soyadınız";
        _kayitAlan.Controls.Add(_txtAdSoyad);
        _kayitAlan.Controls.Add(new Label
        {
            Text = "Takım Adı (opsiyonel)",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            AutoSize = true,
            Location = new Point(0, 64)
        });
        _txtTakim.Location = new Point(0, 86);
        _txtTakim.Size = new Size(384, 36);
        _txtTakim.Properties.NullValuePrompt = "Örn. Yıldızlar FC";
        _kayitAlan.Controls.Add(_txtTakim);

        var lblTel = new Label
        {
            Text = "Telefon Numarası",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            AutoSize = true,
            Location = new Point(28, 16)
        };
        _txtTelefon.Location = new Point(28, 42);
        _txtTelefon.Size = new Size(384, 40);
        _txtTelefon.Properties.NullValuePrompt = "05XX XXX XX XX";
        _txtTelefon.Text = "0532 418 92 10";
        _txtTelefon.Properties.Appearance.Font = NightPitchTheme.FontBody(11f);

        var lblPass = new Label
        {
            Text = "Şifre",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            AutoSize = true,
            Location = new Point(28, 100)
        };
        _txtSifre.Location = new Point(28, 126);
        _txtSifre.Size = new Size(384, 40);
        _txtSifre.Properties.UseSystemPasswordChar = true;
        _txtSifre.Text = "123456";
        _txtSifre.Properties.Appearance.Font = NightPitchTheme.FontBody(11f);

        _btnGiris.Text = "Müşteri Girişi Yap  →";
        _btnGiris.Location = new Point(28, 190);
        _btnGiris.Size = new Size(384, 52);
        NightPitchTheme.StyleAccentButton(_btnGiris);
        _btnGiris.Click += async (_, _) => await KaydetAsync();

        var note = new Label
        {
            Text = "Üye değil misiniz? Yukarıdan “Kayıt Ol” sekmesine geçerek hemen hesap oluşturabilirsiniz.\nDemo şifre: 123456",
            Font = NightPitchTheme.FontBody(8.5f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Location = new Point(28, 260),
            Size = new Size(384, 50),
            TextAlign = ContentAlignment.TopCenter
        };

        formPanel.Controls.AddRange([_kayitAlan, lblTel, _txtTelefon, lblPass, _txtSifre, _btnGiris, note]);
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
        SetMod(false);
    }

    private void SetMod(bool kayit)
    {
        _kayitModu = kayit;
        _kayitAlan.Visible = kayit;
        _btnGiris.Text = kayit ? "Hesap Oluştur  →" : "Müşteri Girişi Yap  →";

        if (kayit)
        {
            NightPitchTheme.StyleGhostButton(_tabGiris);
            NightPitchTheme.StylePrimaryButton(_tabKayit);
            _txtTelefon.Top = 140;
            _txtSifre.Top = 224;
            foreach (Control c in _txtTelefon.Parent!.Controls)
            {
                if (c is Label lbl && lbl.Text == "Telefon Numarası") lbl.Top = 114;
                if (c is Label lbl2 && lbl2.Text == "Şifre") lbl2.Top = 198;
            }
            _btnGiris.Top = 288;
        }
        else
        {
            NightPitchTheme.StylePrimaryButton(_tabGiris);
            NightPitchTheme.StyleGhostButton(_tabKayit);
            _txtTelefon.Top = 42;
            _txtSifre.Top = 126;
            foreach (Control c in _txtTelefon.Parent!.Controls)
            {
                if (c is Label lbl && lbl.Text == "Telefon Numarası") lbl.Top = 16;
                if (c is Label lbl2 && lbl2.Text == "Şifre") lbl2.Top = 100;
            }
            _btnGiris.Top = 190;
        }
    }

    private async Task KaydetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_kayitModu)
            {
                var m = await _musteriService.KayitOlAsync(
                    _txtAdSoyad.Text.Trim(),
                    _txtTelefon.Text.Trim(),
                    _txtSifre.Text,
                    _txtTakim.Text.Trim());
                Oturum.BaslatMusteri(m);
            }
            else
            {
                var m = await _musteriService.GirisYapAsync(_txtTelefon.Text.Trim(), _txtSifre.Text);
                if (m is null)
                {
                    XtraMessageBox.Show("Telefon veya şifre hatalı.", "Giriş");
                    return;
                }
                Oturum.BaslatMusteri(m);
            }

            DialogResult = DialogResult.OK;
            Close();
        }, _btnGiris);
    }
}
