using DevExpress.XtraEditors;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI.Forms;

public class MainForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface };
    private readonly Panel _sideNav = new() { Dock = DockStyle.Left, Width = 240, BackColor = NightPitchTheme.SurfacePanel };
    private readonly Label _lblUser = new();
    private readonly Label _lblStatus = new();
    private readonly Label _lblSube = new();
    private SimpleButton? _aktifNav;
    private Panel? _vardiyaKutu;

    public MainForm(IServiceProvider services)
    {
        _services = services;
        Text = "HaliSaha Otomasyon Sistemi";
        WindowState = FormWindowState.Maximized;
        NightPitchTheme.ApplyDarkForm(this);

        Controls.Add(_content);
        Controls.Add(BuildSidebar());
        Controls.Add(BuildHeader());
        Controls.Add(BuildFooter());

        Shown += (_, _) => Navigate(Oturum.AdminMi ? "dashboard" : "personel");
    }

    public void Navigate(string key)
    {
        switch (key.ToLowerInvariant())
        {
            case "dashboard":
            case "gösterge":
                if (Oturum.AdminMi) Ac<DashboardForm>("Gösterge Paneli");
                else Ac<PersonelDashboardForm>("Ana Panel");
                break;
            case "personel":
            case "ana":
                Ac<PersonelDashboardForm>("Ana Panel");
                break;
            case "rezervasyon":
            case "rezervasyonlar":
                if (Oturum.AdminMi) Ac<RezervasyonForm>("Rezervasyonlar");
                else Ac<HizliRezervasyonForm>("Rezervasyon");
                break;
            case "hizli-rezervasyon":
                Ac<HizliRezervasyonForm>("Hızlı Rezervasyon");
                break;
            case "saha":
                Ac<SahaForm>("Saha Yönetimi");
                break;
            case "satis":
            case "satış":
                Ac<SatisForm>("Ürün Satışı");
                break;
            case "urun":
            case "stok":
                Ac<UrunForm>("Ürün & Stok");
                break;
            case "kasa":
                Ac<KasaForm>("Kasa / Ödemeler");
                break;
            case "musteri":
            case "müşteri":
                Ac<MusteriForm>(Oturum.AdminMi ? "Müşteriler" : "Müşteri Hızlı Kayıt");
                break;
            case "rapor":
                Ac<RaporForm>("Raporlar");
                break;
            case "ai":
                Ac<AnalizForm>("AI Analiz");
                break;
            case "ayarlar":
            case "sistem":
                Ac<AyarlarForm>("Sistem Ayarları");
                break;
        }
    }

    private Control BuildHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = NightPitchTheme.SurfacePanel
        };

        var logoBox = new Panel
        {
            Size = new Size(36, 36),
            BackColor = NightPitchTheme.Primary,
            Location = new Point(20, 14)
        };
        var brand = new Label
        {
            Text = "HaliSaha",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(66, 8)
        };
        var ayar = SistemAyarlariStore.Yukle();
        _lblSube.Text = $"{ayar.TesisAdi} • Aktif Sahalar";
        _lblSube.Font = NightPitchTheme.FontBody(9f);
        _lblSube.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblSube.AutoSize = true;
        _lblSube.Location = new Point(66, 34);

        var rol = Oturum.AdminMi ? "Süper Admin" : "Personel";
        _lblUser.Text = $"{Oturum.AktifKullanici?.AdSoyad}";
        _lblUser.Font = NightPitchTheme.FontLabel(10f);
        _lblUser.ForeColor = NightPitchTheme.OnSurface;
        _lblUser.AutoSize = true;
        _lblUser.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        var badge = new Label
        {
            Text = rol,
            BackColor = NightPitchTheme.PrimaryContainer,
            ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
            Font = NightPitchTheme.FontLabel(8.5f),
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        var btnCikis = new SimpleButton { Text = "Çıkış", Size = new Size(90, 40), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        NightPitchTheme.StyleGhostButton(btnCikis);
        btnCikis.Click += (_, _) =>
        {
            Oturum.Bitir();
            Close();
        };

        header.Controls.AddRange([logoBox, brand, _lblSube, _lblUser, badge, btnCikis]);
        header.Resize += (_, _) =>
        {
            btnCikis.Location = new Point(header.Width - 110, 12);
            badge.Location = new Point(btnCikis.Left - badge.Width - 12, 18);
            _lblUser.Location = new Point(badge.Left - _lblUser.Width - 10, 20);
        };

        return header;
    }

    private Control BuildFooter()
    {
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            BackColor = NightPitchTheme.SurfacePanel
        };
        _lblStatus.Text = $"Kullanıcı: {Oturum.AktifKullanici?.AdSoyad} ({(Oturum.AdminMi ? "Süper Admin" : "Personel")}) • Şube: Merkez Tesis — İstanbul";
        _lblStatus.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblStatus.Font = NightPitchTheme.FontBody(8.5f);
        _lblStatus.AutoSize = true;
        _lblStatus.Location = new Point(16, 10);

        var right = new Label
        {
            Text = $"{DateTime.Now:dd MMM yyyy • HH:mm} • Kasa: Açık",
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Font = NightPitchTheme.FontBody(8.5f),
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        footer.Controls.Add(_lblStatus);
        footer.Controls.Add(right);
        footer.Resize += (_, _) => right.Location = new Point(footer.Width - right.Width - 16, 10);
        return footer;
    }

    private Control BuildSidebar()
    {
        var nav = _sideNav;
        nav.Padding = new Padding(12);
        var y = 12;

        void AddNav(string text, Action action)
        {
            var btn = new SimpleButton
            {
                Text = "  " + text,
                Size = new Size(216, 44),
                Location = new Point(12, y),
                Appearance =
                {
                    BackColor = NightPitchTheme.SurfacePanel,
                    ForeColor = NightPitchTheme.OnSurface,
                    TextOptions = { HAlignment = DevExpress.Utils.HorzAlignment.Near }
                }
            };
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            btn.Click += (_, _) =>
            {
                SetActive(btn);
                action();
            };
            nav.Controls.Add(btn);
            y += 48;
        }

        if (Oturum.AdminMi)
        {
            AddNav("Gösterge Paneli", () => Navigate("dashboard"));
            AddNav("Rezervasyonlar", () => Navigate("rezervasyon"));
            AddNav("Saha Yönetimi", () => Navigate("saha"));
            AddNav("Ürün Satışı (POS)", () => Navigate("satis"));
            AddNav("Ürün & Stok", () => Navigate("urun"));
            AddNav("Kasa / Ödemeler", () => Navigate("kasa"));
            AddNav("Müşteriler", () => Navigate("musteri"));
            AddNav("Raporlar", () => Navigate("rapor"));
            AddNav("AI Analiz (Gemini)", () => Navigate("ai"));
            AddNav("Sistem Ayarları", () => Navigate("ayarlar"));
        }
        else
        {
            AddNav("Ana Panel", () => Navigate("personel"));
            AddNav("Rezervasyon", () => Navigate("rezervasyon"));
            AddNav("Ürün Satışı (POS)", () => Navigate("satis"));
            AddNav("Kasa", () => Navigate("kasa"));
            AddNav("Müşteri Hızlı Kayıt", () => Navigate("musteri"));

            _vardiyaKutu = new Panel
            {
                Size = new Size(216, 88),
                Location = new Point(12, nav.Height - 120),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                BackColor = NightPitchTheme.SurfacePanelElevated,
                Padding = new Padding(12)
            };
            _vardiyaKutu.Controls.Add(new Label
            {
                Text = "Aktif Vardiya",
                Font = NightPitchTheme.FontLabel(8f),
                ForeColor = NightPitchTheme.OnSurfaceMuted,
                Location = new Point(12, 10),
                AutoSize = true
            });
            _vardiyaKutu.Controls.Add(new Label
            {
                Text = "Akşam Tezgâhı",
                Font = NightPitchTheme.FontLabel(10f),
                ForeColor = NightPitchTheme.OnSurface,
                Location = new Point(12, 32),
                AutoSize = true
            });
            _vardiyaKutu.Controls.Add(new Label
            {
                Text = "16:00 – 01:00",
                Font = NightPitchTheme.FontBody(9f),
                ForeColor = NightPitchTheme.Accent,
                Location = new Point(12, 56),
                AutoSize = true
            });
            nav.Controls.Add(_vardiyaKutu);
            nav.Resize += (_, _) =>
            {
                if (_vardiyaKutu is not null)
                    _vardiyaKutu.Location = new Point(12, Math.Max(y + 20, nav.Height - 110));
            };
        }

        return nav;
    }

    private void SetActive(SimpleButton btn)
    {
        if (_aktifNav is not null)
        {
            _aktifNav.Appearance.BackColor = NightPitchTheme.SurfacePanel;
            _aktifNav.Appearance.ForeColor = NightPitchTheme.OnSurface;
        }

        _aktifNav = btn;
        btn.Appearance.BackColor = NightPitchTheme.Primary;
        btn.Appearance.ForeColor = Color.White;
    }

    private void Ac<TForm>(string title) where TForm : Form
    {
        Text = $"HaliSaha Otomasyon Sistemi — {title}";
        var form = _services.GetRequiredService<TForm>();
        form.BackColor = NightPitchTheme.Surface;
        FormHost.ShowIn(_content, form);
    }
}
