using DevExpress.XtraEditors;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI.Forms;

/// <summary>Müşteri portalı kabuğu — yatay navigasyon (C2–C6).</summary>
public class MusteriShellForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface };
    private readonly Label _lblUser = new();
    private readonly Label _lblFooterLeft = new();
    private readonly Label _lblFooterRight = new();
    private readonly Dictionary<string, SimpleButton> _nav = new();
    private SimpleButton? _aktifNav;

    public MusteriShellForm(IServiceProvider services)
    {
        _services = services;
        Text = "HaliSaha — Oyuncu Portalı";
        WindowState = FormWindowState.Maximized;
        NightPitchTheme.ApplyDarkForm(this);

        Controls.Add(_content);
        Controls.Add(BuildNav());
        Controls.Add(BuildHeader());
        Controls.Add(BuildFooter());

        Shown += (_, _) => Navigate("ana");
    }

    public void Navigate(string key)
    {
        switch (key.ToLowerInvariant())
        {
            case "ana":
                Ac<MusteriAnaSayfaForm>("Ana Sayfa");
                SetAktif("ana");
                break;
            case "rezerve":
                Ac<MusteriRezerveForm>("Saha Rezerve Et");
                SetAktif("rezerve");
                break;
            case "rezervasyonlarim":
                Ac<MusteriRezervasyonlarimForm>("Rezervasyonlarım");
                SetAktif("rezervasyonlarim");
                break;
            case "siparis":
                Ac<MusteriSiparisForm>("Ekstra Sipariş");
                SetAktif("siparis");
                break;
            case "profil":
                Ac<MusteriProfilForm>("Profilim");
                SetAktif("profil");
                break;
        }
    }

    private void Ac<T>(string baslik) where T : Form
    {
        Text = $"HaliSaha — {baslik}";
        var form = _services.GetRequiredService<T>();
        FormHost.ShowIn(_content, form);
        GuncelleFooter();
    }

    private void SetAktif(string key)
    {
        foreach (var (k, btn) in _nav)
        {
            if (k == key) NightPitchTheme.StylePrimaryButton(btn);
            else NightPitchTheme.StyleGhostButton(btn);
        }
        _aktifNav = _nav.GetValueOrDefault(key);
    }

    private Control BuildHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = NightPitchTheme.SurfacePanel
        };

        var logo = new Panel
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
        var sube = new Label
        {
            Text = $"{ayar.TesisAdi} • 3 Aktif Saha",
            Font = NightPitchTheme.FontBody(9f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(66, 34)
        };

        _lblUser.Text = Oturum.AktifMusteri?.AdSoyad ?? "Müşteri";
        _lblUser.Font = NightPitchTheme.FontLabel(10f);
        _lblUser.ForeColor = NightPitchTheme.OnSurface;
        _lblUser.AutoSize = true;

        var badge = new Label
        {
            Text = "Müşteri",
            Font = NightPitchTheme.FontLabel(8.5f),
            ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
            BackColor = NightPitchTheme.PrimaryContainer,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4)
        };

        var btnCikis = new SimpleButton { Text = "Çıkış", Size = new Size(90, 40) };
        NightPitchTheme.StyleGhostButton(btnCikis);
        btnCikis.Click += (_, _) =>
        {
            Oturum.Bitir();
            Close();
        };

        header.Controls.AddRange([logo, brand, sube, _lblUser, badge, btnCikis]);
        header.Resize += (_, _) =>
        {
            btnCikis.Location = new Point(header.Width - btnCikis.Width - 20, 12);
            badge.Location = new Point(btnCikis.Left - badge.Width - 12, 20);
            _lblUser.Location = new Point(badge.Left - _lblUser.Width - 10, 20);
        };

        return header;
    }

    private Control BuildNav()
    {
        var nav = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = NightPitchTheme.SurfacePanel,
            Padding = new Padding(16, 6, 16, 6)
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = NightPitchTheme.SurfacePanel
        };

        flow.Controls.Add(MakeNav("ana", "Ana Sayfa"));
        flow.Controls.Add(MakeNav("rezerve", "Saha Rezerve Et"));
        flow.Controls.Add(MakeNav("rezervasyonlarim", "Rezervasyonlarım"));
        flow.Controls.Add(MakeNav("siparis", "Ekstra Sipariş"));
        flow.Controls.Add(MakeNav("profil", "Profilim"));

        nav.Controls.Add(flow);
        return nav;
    }

    private SimpleButton MakeNav(string key, string text)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Size = new Size(Math.Max(130, text.Length * 9 + 40), 44),
            Margin = new Padding(4, 0, 4, 0)
        };
        NightPitchTheme.StyleGhostButton(btn);
        btn.Click += (_, _) => Navigate(key);
        _nav[key] = btn;
        return btn;
    }

    private Control BuildFooter()
    {
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            BackColor = NightPitchTheme.SurfacePanel
        };
        _lblFooterLeft.Font = NightPitchTheme.FontBody(8.5f);
        _lblFooterLeft.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblFooterLeft.AutoSize = true;
        _lblFooterLeft.Location = new Point(20, 12);

        _lblFooterRight.Font = NightPitchTheme.FontBody(8.5f);
        _lblFooterRight.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblFooterRight.AutoSize = true;
        _lblFooterRight.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        footer.Controls.Add(_lblFooterLeft);
        footer.Controls.Add(_lblFooterRight);
        footer.Resize += (_, _) =>
            _lblFooterRight.Location = new Point(footer.Width - _lblFooterRight.Width - 20, 12);

        GuncelleFooter();
        return footer;
    }

    private void GuncelleFooter()
    {
        var m = Oturum.AktifMusteri;
        var ayar = SistemAyarlariStore.Yukle();
        _lblFooterLeft.Text =
            $"Kullanıcı: {m?.AdSoyad} (Müşteri) • Takım: {m?.TakimAdi ?? "—"} • Şube: {ayar.TesisAdi} — İstanbul";
        _lblFooterRight.Text =
            $"{DateTime.Now:dd MMM yyyy • HH:mm} • Online Rezervasyon Aktif";
    }
}
