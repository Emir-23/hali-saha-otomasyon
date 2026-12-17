using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>C5 — Müşteri Ekstra Sipariş.</summary>
public class MusteriSiparisForm : XtraForm
{
    private readonly IUrunService _urunService;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISatisService _satisService;

    private readonly FlowLayoutPanel _urunHost = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        WrapContents = true,
        BackColor = NightPitchTheme.Surface
    };
    private readonly ComboBoxEdit _cmbRez = new();
    private readonly ListBoxControl _sepet = new();
    private readonly Label _lblToplam = new();
    private readonly SimpleButton _btnHazirla = new();
    private readonly List<(Urun Urun, int Adet)> _sepetKalem = [];
    private List<Rezervasyon> _yaklasan = [];

    public MusteriSiparisForm(
        IUrunService urunService,
        IRezervasyonService rezervasyonService,
        ISatisService satisService)
    {
        _urunService = urunService;
        _rezervasyonService = rezervasyonService;
        _satisService = satisService;
        Text = "Ekstra Sipariş";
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
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        var left = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface };
        var head = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = NightPitchTheme.Surface };
        head.Controls.Add(new Label
        {
            Text = "Maç Öncesi Ekstra Sipariş",
            Font = NightPitchTheme.FontDisplay(18f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(0, 4)
        });
        head.Controls.Add(new Label
        {
            Text = "Seçili maçınız başlamadan soğuk içecek ve ekipmanlarınız saha kenarına hazırlanır",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(0, 40)
        });
        _cmbRez.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbRez.Size = new Size(260, 36);
        _cmbRez.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        head.Controls.Add(_cmbRez);
        head.Resize += (_, _) => _cmbRez.Location = new Point(head.Width - _cmbRez.Width, 20);

        left.Controls.Add(_urunHost);
        left.Controls.Add(head);

        var right = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(20),
            Margin = new Padding(16, 0, 0, 0)
        };
        right.Controls.Add(new Label
        {
            Text = "Sipariş Sepetim",
            Font = NightPitchTheme.FontHeadline(14f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        });
        _sepet.Dock = DockStyle.Fill;
        _sepet.Font = NightPitchTheme.FontBody(10f);

        _lblToplam.Text = "0 ₺";
        _lblToplam.Font = NightPitchTheme.FontDisplay(22f);
        _lblToplam.ForeColor = NightPitchTheme.OnCard;
        _lblToplam.Dock = DockStyle.Bottom;
        _lblToplam.Height = 48;
        _lblToplam.TextAlign = ContentAlignment.MiddleRight;

        _btnHazirla.Text = "Maç Öncesi Hazırla";
        _btnHazirla.Dock = DockStyle.Bottom;
        _btnHazirla.Height = 52;
        NightPitchTheme.StyleAccentButton(_btnHazirla);
        _btnHazirla.Click += async (_, _) => await HazirlaAsync();

        right.Controls.Add(_btnHazirla);
        right.Controls.Add(_lblToplam);
        right.Controls.Add(new Label
        {
            Text = "Ekstra Toplam",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Bottom,
            Height = 24
        });
        right.Controls.Add(_sepet);

        root.Controls.Add(left, 0, 0);
        root.Controls.Add(right, 1, 0);
        Controls.Add(root);
    }

    private async Task YukleAsync()
    {
        var tum = await _rezervasyonService.MusteriyeGoreListeleAsync(Oturum.AktifMusteri!.Id);
        _yaklasan = tum
            .Where(x => (x.Durum == RezervasyonDurumu.Onaylandi || x.Durum == RezervasyonDurumu.Beklemede)
                        && x.BitisDateTime >= DateTime.Now)
            .OrderBy(x => x.BaslangicDateTime)
            .ToList();

        _cmbRez.Properties.Items.Clear();
        foreach (var r in _yaklasan)
            _cmbRez.Properties.Items.Add($"{r.Saha?.Ad} • {r.Tarih:dd MMM} {r.BaslangicSaati:hh\\:mm}");
        if (_cmbRez.Properties.Items.Count > 0)
            _cmbRez.SelectedIndex = 0;

        var urunler = await _urunService.ListeleAsync();
        _urunHost.Controls.Clear();
        foreach (var u in urunler)
        {
            var card = new Panel
            {
                Size = new Size(220, 150),
                BackColor = NightPitchTheme.SurfaceCard,
                Margin = new Padding(0, 0, 12, 12),
                Padding = new Padding(14)
            };
            card.Controls.Add(new Label
            {
                Text = string.IsNullOrWhiteSpace(u.Kategori) ? "Ürün" : u.Kategori,
                Font = NightPitchTheme.FontLabel(8.5f),
                ForeColor = NightPitchTheme.OnCardMuted,
                AutoSize = true,
                Location = new Point(14, 10)
            });
            card.Controls.Add(new Label
            {
                Text = u.Ad,
                Font = NightPitchTheme.FontHeadline(11f),
                ForeColor = NightPitchTheme.OnCard,
                Size = new Size(190, 40),
                Location = new Point(14, 32)
            });
            card.Controls.Add(new Label
            {
                Text = $"{u.BirimFiyat:N0} ₺",
                Font = NightPitchTheme.FontHeadline(14f),
                ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
                AutoSize = true,
                Location = new Point(14, 76)
            });
            var btn = new SimpleButton
            {
                Text = "Sepete Ekle",
                Size = new Size(190, 36),
                Location = new Point(14, 104),
                Tag = u
            };
            NightPitchTheme.StylePrimaryButton(btn);
            btn.Click += (_, _) => SepeteEkle(u);
            card.Controls.Add(btn);
            _urunHost.Controls.Add(card);
        }
    }

    private void SepeteEkle(Urun u)
    {
        var mevcut = _sepetKalem.FindIndex(x => x.Urun.Id == u.Id);
        if (mevcut >= 0)
            _sepetKalem[mevcut] = (u, _sepetKalem[mevcut].Adet + 1);
        else
            _sepetKalem.Add((u, 1));
        SepetGuncelle();
    }

    private void SepetGuncelle()
    {
        _sepet.Items.Clear();
        decimal toplam = 0;
        foreach (var (urun, adet) in _sepetKalem)
        {
            var satir = adet * urun.BirimFiyat;
            toplam += satir;
            _sepet.Items.Add($"{adet} × {urun.Ad}   {satir:N0} ₺");
        }
        _lblToplam.Text = $"{toplam:N0} ₺";
        _btnHazirla.Text = $"Maç Öncesi Hazırla ({toplam:N0} ₺)";
    }

    private async Task HazirlaAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_sepetKalem.Count == 0)
            {
                XtraMessageBox.Show("Sepet boş.", "Sipariş");
                return;
            }

            if (_cmbRez.SelectedIndex < 0 || _cmbRez.SelectedIndex >= _yaklasan.Count)
            {
                XtraMessageBox.Show("Önce bir yaklaşan maç seçin veya rezervasyon oluşturun.", "Sipariş");
                return;
            }

            var rez = _yaklasan[_cmbRez.SelectedIndex];
            var kalemler = _sepetKalem.Select(x => (x.Urun.Id, x.Adet)).ToList();
            await _satisService.SatisYapAsync(
                Oturum.AktifMusteri!.Id, rez.Id, null, kalemler, OdemeTipi.Nakit);

            XtraMessageBox.Show("Sipariş maç öncesi hazırlanmak üzere alındı.", "Başarılı");
            _sepetKalem.Clear();
            SepetGuncelle();
        }, _btnHazirla);
    }
}
