using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>C6 — Müşteri Profil.</summary>
public class MusteriProfilForm : XtraForm
{
    private readonly IMusteriService _musteriService;
    private readonly IRezervasyonService _rezervasyonService;

    private readonly TextEdit _txtAd = new();
    private readonly TextEdit _txtTelefon = new();
    private readonly TextEdit _txtTakim = new();
    private readonly TextEdit _txtEmail = new();
    private readonly CheckEdit _chkSms = new();
    private readonly CheckEdit _chkBos = new();
    private readonly Label _lblMac = new();
    private readonly Label _lblFavori = new();
    private readonly SimpleButton _btnKaydet = new();

    public MusteriProfilForm(IMusteriService musteriService, IRezervasyonService rezervasyonService)
    {
        _musteriService = musteriService;
        _rezervasyonService = rezervasyonService;
        Text = "Profilim";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);
        BuildUi();
        Load += async (_, _) => await YukleAsync();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(24),
            BackColor = NightPitchTheme.Surface
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));

        var identity = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(24)
        };
        var m = Oturum.AktifMusteri;
        var initials = Initials(m?.AdSoyad);
        var avatar = new Label
        {
            Text = initials,
            Font = NightPitchTheme.FontDisplay(22f),
            ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
            BackColor = NightPitchTheme.PrimaryContainer,
            Size = new Size(80, 80),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(110, 24)
        };
        identity.Controls.Add(avatar);
        identity.Controls.Add(new Label
        {
            Text = m?.AdSoyad ?? "",
            Font = NightPitchTheme.FontHeadline(18f),
            ForeColor = NightPitchTheme.OnCard,
            AutoSize = true,
            Location = new Point(70, 120)
        });
        identity.Controls.Add(new Label
        {
            Text = $"{m?.TakimAdi ?? "Takım"} • Üye",
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = Color.FromArgb(0x00, 0x39, 0x14),
            BackColor = NightPitchTheme.SuccessContainer,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Location = new Point(70, 156)
        });

        var stats = new TableLayoutPanel
        {
            Location = new Point(24, 210),
            Size = new Size(280, 80),
            ColumnCount = 2,
            RowCount = 1
        };
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        stats.Controls.Add(MakeStat(_lblMac, "Tamamlanan Maç"), 0, 0);
        stats.Controls.Add(MakeStat(_lblFavori, "Favori Saha"), 1, 0);
        identity.Controls.Add(stats);
        identity.Controls.Add(new Label
        {
            Text = $"Üyelik Başlangıcı: {(m?.OlusturmaTarihi ?? DateTime.Today):dd MMMM yyyy}",
            Font = NightPitchTheme.FontLabel(8.5f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(60, 310)
        });

        var form = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(24),
            Margin = new Padding(16, 0, 0, 0)
        };
        form.Controls.Add(new Label
        {
            Text = "Hesap & Takım Bilgileri",
            Font = NightPitchTheme.FontHeadline(14f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 40
        });

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 180,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(0, 8, 0, 8)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.Controls.Add(MakeField("Ad Soyad", _txtAd), 0, 0);
        grid.Controls.Add(MakeField("Cep Telefonu", _txtTelefon), 1, 0);
        grid.Controls.Add(MakeField("Takım Adı", _txtTakim), 0, 1);
        grid.Controls.Add(MakeField("E-posta Adresi", _txtEmail), 1, 1);

        _chkSms.Text = "Maçtan 2 saat önce SMS hatırlatması gönder";
        _chkSms.Dock = DockStyle.Top;
        _chkSms.Height = 40;
        _chkSms.Properties.Caption = _chkSms.Text;
        _chkSms.Properties.Appearance.ForeColor = NightPitchTheme.OnCard;

        _chkBos.Text = "Akşam seanslarında boş saha açıldığında bildir";
        _chkBos.Dock = DockStyle.Top;
        _chkBos.Height = 40;
        _chkBos.Properties.Caption = _chkBos.Text;
        _chkBos.Properties.Appearance.ForeColor = NightPitchTheme.OnCard;

        _btnKaydet.Text = "Bilgileri Güncelle";
        _btnKaydet.Size = new Size(200, 48);
        _btnKaydet.Dock = DockStyle.Bottom;
        NightPitchTheme.StyleAccentButton(_btnKaydet);
        _btnKaydet.Click += async (_, _) => await KaydetAsync();

        form.Controls.Add(_btnKaydet);
        form.Controls.Add(_chkBos);
        form.Controls.Add(_chkSms);
        form.Controls.Add(new Label
        {
            Text = "Bildirim Tercihleri",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 32
        });
        form.Controls.Add(grid);

        root.Controls.Add(identity, 0, 0);
        root.Controls.Add(form, 1, 0);
        Controls.Add(root);
    }

    private static Panel MakeStat(Label value, string caption)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.SurfaceCardSubtle, Margin = new Padding(4), Padding = new Padding(8) };
        value.Font = NightPitchTheme.FontHeadline(14f);
        value.ForeColor = NightPitchTheme.OnCard;
        value.Dock = DockStyle.Top;
        value.Height = 28;
        value.TextAlign = ContentAlignment.MiddleCenter;
        var c = new Label
        {
            Text = caption,
            Font = NightPitchTheme.FontLabel(8f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopCenter
        };
        p.Controls.Add(c);
        p.Controls.Add(value);
        return p;
    }

    private static Panel MakeField(string label, TextEdit edit)
    {
        var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4), Padding = new Padding(4) };
        edit.Dock = DockStyle.Top;
        edit.Height = 40;
        edit.Properties.Appearance.Font = NightPitchTheme.FontBody(11f);
        p.Controls.Add(edit);
        p.Controls.Add(new Label
        {
            Text = label,
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 22
        });
        return p;
    }

    private async Task YukleAsync()
    {
        var m = await _musteriService.GetirAsync(Oturum.AktifMusteri!.Id);
        if (m is null) return;

        Oturum.BaslatMusteri(m);
        _txtAd.Text = m.AdSoyad;
        _txtTelefon.Text = m.Telefon;
        _txtTakim.Text = m.TakimAdi ?? "";
        _txtEmail.Text = m.Email ?? "";
        _chkSms.Checked = m.SmsHatirlatma;
        _chkBos.Checked = m.BosSahaBildirim;

        var rez = await _rezervasyonService.MusteriyeGoreListeleAsync(m.Id);
        var tamamlanan = rez.Count(x => x.Durum == RezervasyonDurumu.Tamamlandi
                                        || x.BitisDateTime < DateTime.Now && x.Durum != RezervasyonDurumu.Iptal);
        _lblMac.Text = tamamlanan.ToString();
        var favori = rez
            .Where(x => x.Durum != RezervasyonDurumu.Iptal)
            .GroupBy(x => x.Saha?.Ad ?? "?")
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault() ?? "—";
        _lblFavori.Text = favori;
    }

    private async Task KaydetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var m = await _musteriService.GetirAsync(Oturum.AktifMusteri!.Id)
                    ?? throw new InvalidOperationException("Müşteri bulunamadı.");
            m.AdSoyad = _txtAd.Text.Trim();
            m.Telefon = _txtTelefon.Text.Trim();
            m.TakimAdi = string.IsNullOrWhiteSpace(_txtTakim.Text) ? null : _txtTakim.Text.Trim();
            m.Email = string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim();
            m.SmsHatirlatma = _chkSms.Checked;
            m.BosSahaBildirim = _chkBos.Checked;
            await _musteriService.GuncelleAsync(m);
            Oturum.BaslatMusteri(m);
            XtraMessageBox.Show("Bilgileriniz güncellendi.", "Profil");
        }, _btnKaydet);
    }

    private static string Initials(string? ad)
    {
        if (string.IsNullOrWhiteSpace(ad)) return "?";
        var parts = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant()
            : $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
    }
}
