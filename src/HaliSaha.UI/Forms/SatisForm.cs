using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>A8 — POS: ürün karoları + sepet + ödeme paneli.</summary>
public class SatisForm : XtraForm
{
    private readonly ISatisService _satisService;
    private readonly IUrunService _urunService;
    private readonly IMusteriService _musteriService;

    private readonly FlowLayoutPanel _urunGrid = new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true };
    private readonly Panel _sepetListe = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly LabelControl _lblSepetBaslik = new();
    private readonly LabelControl _lblAraToplam = new();
    private readonly LabelControl _lblToplam = new();
    private readonly ComboBoxEdit _cmbMusteri = new();
    private readonly SimpleButton _btnNakit = new() { Text = "Nakit", Height = 48 };
    private readonly SimpleButton _btnKart = new() { Text = "Kredi / Banka Kartı", Height = 48 };
    private readonly SimpleButton _btnHavale = new() { Text = "Havale / EFT", Height = 48 };
    private readonly SimpleButton _btnTamamla = new() { Text = "Satışı Tamamla" };
    private readonly SimpleButton _btnTemizle = new() { Text = "Temizle" };

    private OdemeTipi _odemeTipi = OdemeTipi.Nakit;
    private List<Urun> _urunler = new();
    private List<Musteri> _musteriler = new();
    private readonly List<SepetKalemi> _sepet = new();
    private string _kategoriFiltre = "Tümü";
    private readonly FlowLayoutPanel _filtreBar = new() { Dock = DockStyle.Top, Height = 48, WrapContents = false };

    private sealed class SepetKalemi
    {
        public int UrunId { get; set; }
        public string Ad { get; set; } = "";
        public decimal Fiyat { get; set; }
        public int Adet { get; set; }
    }

    public SatisForm(ISatisService satisService, IUrunService urunService, IMusteriService musteriService)
    {
        _satisService = satisService;
        _urunService = urunService;
        _musteriService = musteriService;

        Text = "Ürün Satışı (POS)";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        _cmbMusteri.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        NightPitchTheme.StyleAccentButton(_btnTamamla);
        _btnTamamla.MinimumSize = new Size(120, 56);
        _btnTemizle.Appearance.BackColor = NightPitchTheme.DangerContainer;
        _btnTemizle.Appearance.ForeColor = Color.FromArgb(0x68, 0x00, 0x1A);
        _btnTemizle.Appearance.Options.UseBackColor = true;
        _btnTemizle.Appearance.Options.UseForeColor = true;
        _btnTemizle.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        BuildUi();
        OdemeSec(OdemeTipi.Nakit);

        _btnNakit.Click += (_, _) => OdemeSec(OdemeTipi.Nakit);
        _btnKart.Click += (_, _) => OdemeSec(OdemeTipi.Kart);
        _btnHavale.Click += (_, _) => OdemeSec(OdemeTipi.Havale);
        _btnTemizle.Click += (_, _) => { _sepet.Clear(); SepetYenile(); };
        _btnTamamla.Click += async (_, _) => await SatisYapAsync();
        Load += async (_, _) => await DoldurAsync();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(16),
            BackColor = NightPitchTheme.Surface
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

        // Sol: ürün karoları
        var sol = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 8, 0) };
        var solBaslik = new Label
        {
            Text = "Hızlı Satış (POS)",
            Font = NightPitchTheme.FontHeadline(13f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Top,
            Height = 28
        };
        foreach (var ad in new[] { "Tümü", "İçecek", "Kiralama", "Ekipman" })
        {
            var b = new SimpleButton { Text = ad, Width = 90, Height = 36, Margin = new Padding(0, 0, 6, 0), Tag = ad };
            StyleFiltre(b, ad == "Tümü");
            b.Click += (_, _) =>
            {
                _kategoriFiltre = (string)b.Tag!;
                foreach (Control c in _filtreBar.Controls)
                    if (c is SimpleButton sb) StyleFiltre(sb, (string)sb.Tag! == _kategoriFiltre);
                UrunKarolariCiz();
            };
            _filtreBar.Controls.Add(b);
        }
        _urunGrid.Padding = new Padding(0, 8, 0, 0);
        sol.Controls.Add(_urunGrid);
        sol.Controls.Add(_filtreBar);
        sol.Controls.Add(solBaslik);

        // Orta: sepet
        var sepetCard = NightPitchTheme.CreateCardPanel();
        sepetCard.Dock = DockStyle.Fill;
        sepetCard.Padding = new Padding(16);
        var sepetHead = new Panel { Dock = DockStyle.Top, Height = 44 };
        _lblSepetBaslik.Text = "Sepet (0 Kalem)";
        _lblSepetBaslik.Appearance.Font = NightPitchTheme.FontHeadline(12f);
        _lblSepetBaslik.Appearance.ForeColor = NightPitchTheme.OnCard;
        _lblSepetBaslik.Appearance.Options.UseFont = true;
        _lblSepetBaslik.Appearance.Options.UseForeColor = true;
        _lblSepetBaslik.Dock = DockStyle.Left;
        _btnTemizle.Dock = DockStyle.Right;
        _btnTemizle.Width = 80;
        sepetHead.Controls.Add(_btnTemizle);
        sepetHead.Controls.Add(_lblSepetBaslik);

        var sepetFoot = new Panel { Dock = DockStyle.Bottom, Height = 48 };
        var araLbl = new Label
        {
            Text = "Ara Toplam",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Left,
            Width = 100,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _lblAraToplam.Text = "0,00 ₺";
        _lblAraToplam.Appearance.Font = NightPitchTheme.FontHeadline(12f);
        _lblAraToplam.Appearance.ForeColor = NightPitchTheme.OnCard;
        _lblAraToplam.Appearance.Options.UseFont = true;
        _lblAraToplam.Appearance.Options.UseForeColor = true;
        _lblAraToplam.Dock = DockStyle.Right;
        sepetFoot.Controls.Add(_lblAraToplam);
        sepetFoot.Controls.Add(araLbl);

        sepetCard.Controls.Add(_sepetListe);
        sepetCard.Controls.Add(sepetFoot);
        sepetCard.Controls.Add(sepetHead);

        // Sağ: ödeme
        var odeme = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        odeme.Appearance.BackColor = NightPitchTheme.SurfacePanel;
        odeme.Appearance.BorderColor = NightPitchTheme.OutlineDark;
        odeme.Appearance.Options.UseBackColor = true;
        odeme.Appearance.Options.UseBorderColor = true;
        odeme.LookAndFeel.UseDefaultLookAndFeel = false;
        odeme.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        odeme.Padding = new Padding(16);

        var odemeTop = new Panel { Dock = DockStyle.Fill };
        var musteriLbl = new Label
        {
            Text = "Müşteri (Opsiyonel)",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Top,
            Height = 24
        };
        _cmbMusteri.Dock = DockStyle.Top;
        _cmbMusteri.Height = 40;

        var tipLbl = new Label
        {
            Text = "Ödeme Tipi",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(0, 12, 0, 0)
        };
        var tipStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 170,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        _btnNakit.Width = 220;
        _btnKart.Width = 220;
        _btnHavale.Width = 220;
        tipStack.Controls.AddRange([_btnNakit, _btnKart, _btnHavale]);

        odemeTop.Controls.Add(tipStack);
        odemeTop.Controls.Add(tipLbl);
        odemeTop.Controls.Add(_cmbMusteri);
        odemeTop.Controls.Add(musteriLbl);

        var odemeBottom = new Panel { Dock = DockStyle.Bottom, Height = 120 };
        var toplamRow = new Panel { Dock = DockStyle.Top, Height = 50 };
        var toplamLbl = new Label
        {
            Text = "TOPLAM",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Dock = DockStyle.Left,
            Width = 80,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _lblToplam.Text = "0 ₺";
        _lblToplam.Appearance.Font = NightPitchTheme.FontDisplay(22f);
        _lblToplam.Appearance.ForeColor = NightPitchTheme.Accent;
        _lblToplam.Appearance.Options.UseFont = true;
        _lblToplam.Appearance.Options.UseForeColor = true;
        _lblToplam.Dock = DockStyle.Fill;
        _lblToplam.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        toplamRow.Controls.Add(_lblToplam);
        toplamRow.Controls.Add(toplamLbl);
        _btnTamamla.Dock = DockStyle.Bottom;
        odemeBottom.Controls.Add(_btnTamamla);
        odemeBottom.Controls.Add(toplamRow);

        odeme.Controls.Add(odemeTop);
        odeme.Controls.Add(odemeBottom);

        root.Controls.Add(sol, 0, 0);
        root.Controls.Add(sepetCard, 1, 0);
        root.Controls.Add(odeme, 2, 0);
        Controls.Add(root);
    }

    private void OdemeSec(OdemeTipi tip)
    {
        _odemeTipi = tip;
        StyleOdeme(_btnNakit, tip == OdemeTipi.Nakit);
        StyleOdeme(_btnKart, tip == OdemeTipi.Kart);
        StyleOdeme(_btnHavale, tip == OdemeTipi.Havale);
    }

    private static void StyleOdeme(SimpleButton b, bool aktif)
    {
        if (aktif)
        {
            NightPitchTheme.StylePrimaryButton(b);
            b.Appearance.ForeColor = Color.White;
        }
        else
        {
            b.Appearance.BackColor = NightPitchTheme.SurfacePanelElevated;
            b.Appearance.ForeColor = NightPitchTheme.OnSurface;
            b.Appearance.BorderColor = NightPitchTheme.OutlineDark;
            b.Appearance.Options.UseBackColor = true;
            b.Appearance.Options.UseForeColor = true;
            b.Appearance.Options.UseBorderColor = true;
            b.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        }
    }

    private async Task DoldurAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            _urunler = await _urunService.ListeleAsync();
            _musteriler = await _musteriService.ListeleAsync();

            _cmbMusteri.Properties.Items.Clear();
            _cmbMusteri.Properties.Items.Add("Peşin Müşteri (Kayıtsız)");
            foreach (var m in _musteriler)
                _cmbMusteri.Properties.Items.Add(m.AdSoyad);
            _cmbMusteri.SelectedIndex = 0;

            UrunKarolariCiz();
        });
    }

    private void StyleFiltre(SimpleButton b, bool aktif)
    {
        if (aktif) NightPitchTheme.StylePrimaryButton(b);
        else NightPitchTheme.StyleGhostButton(b);
        b.MinimumSize = new Size(70, 36);
    }

    private void UrunKarolariCiz()
    {
        _urunGrid.Controls.Clear();
        IEnumerable<Urun> q = _urunler;
        if (_kategoriFiltre != "Tümü")
            q = q.Where(u => string.Equals(u.Kategori, _kategoriFiltre, StringComparison.OrdinalIgnoreCase)
                          || (_kategoriFiltre == "İçecek" && (u.Kategori?.Contains("İçecek", StringComparison.OrdinalIgnoreCase) ?? false)));

        foreach (var u in q)
        {
            var stokEtiket = u.StokAdedi <= u.KritikStok ? $"Stok: {u.StokAdedi}" : $"Stok: {u.StokAdedi}";
            var tile = new SimpleButton
            {
                Size = new Size(150, 110),
                Margin = new Padding(4),
                Tag = u,
                Text = $"{u.Ad}\n{stokEtiket}\n{u.BirimFiyat:N0} ₺"
            };
            tile.Appearance.BackColor = NightPitchTheme.SurfaceCard;
            tile.Appearance.ForeColor = NightPitchTheme.OnCard;
            tile.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            tile.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
            tile.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            tile.Appearance.Options.UseBackColor = true;
            tile.Appearance.Options.UseForeColor = true;
            tile.Appearance.Options.UseTextOptions = true;
            tile.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
            tile.Appearance.BorderColor = NightPitchTheme.OutlineLight;
            tile.Appearance.Options.UseBorderColor = true;
            tile.Click += (_, _) =>
            {
                if (tile.Tag is Urun urun) SepeteEkle(urun);
            };
            _urunGrid.Controls.Add(tile);
        }
    }

    private void SepeteEkle(Urun urun)
    {
        var mevcut = _sepet.FirstOrDefault(x => x.UrunId == urun.Id);
        if (mevcut is null)
            _sepet.Add(new SepetKalemi { UrunId = urun.Id, Ad = urun.Ad, Fiyat = urun.BirimFiyat, Adet = 1 });
        else
            mevcut.Adet++;
        SepetYenile();
    }

    private void SepetYenile()
    {
        _sepetListe.Controls.Clear();
        _lblSepetBaslik.Text = $"Sepet ({_sepet.Count} Kalem)";
        var y = 0;
        foreach (var item in _sepet.ToList())
        {
            var row = new Panel
            {
                Location = new Point(0, y),
                Size = new Size(Math.Max(280, _sepetListe.ClientSize.Width - 8), 56),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            var ad = new Label
            {
                Text = item.Ad,
                Font = NightPitchTheme.FontLabel(10f),
                ForeColor = NightPitchTheme.OnCard,
                Location = new Point(0, 4),
                AutoSize = true
            };
            var detay = new Label
            {
                Text = $"{item.Fiyat:N0} ₺ × {item.Adet}",
                Font = NightPitchTheme.FontBody(8.5f),
                ForeColor = NightPitchTheme.OnCardMuted,
                Location = new Point(0, 28),
                AutoSize = true
            };
            var eksi = new SimpleButton { Text = "−", Size = new Size(36, 36), Location = new Point(160, 8) };
            var adetLbl = new Label
            {
                Text = item.Adet.ToString(),
                Font = NightPitchTheme.FontLabel(10f),
                ForeColor = NightPitchTheme.OnCard,
                Location = new Point(200, 14),
                Size = new Size(28, 24),
                TextAlign = ContentAlignment.MiddleCenter
            };
            var arti = new SimpleButton { Text = "+", Size = new Size(36, 36), Location = new Point(230, 8) };
            var tutar = new Label
            {
                Text = $"{item.Fiyat * item.Adet:N0} ₺",
                Font = NightPitchTheme.FontLabel(10f),
                ForeColor = NightPitchTheme.OnCard,
                Location = new Point(280, 14),
                AutoSize = true
            };

            var kalem = item;
            eksi.Click += (_, _) =>
            {
                kalem.Adet--;
                if (kalem.Adet <= 0) _sepet.Remove(kalem);
                SepetYenile();
            };
            arti.Click += (_, _) => { kalem.Adet++; SepetYenile(); };

            row.Controls.AddRange([ad, detay, eksi, adetLbl, arti, tutar]);
            _sepetListe.Controls.Add(row);
            y += 60;
        }

        var toplam = _sepet.Sum(x => x.Adet * x.Fiyat);
        _lblAraToplam.Text = $"{toplam:N2} ₺";
        _lblToplam.Text = $"{toplam:N0} ₺";
    }

    private async Task SatisYapAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_sepet.Count == 0)
                throw new InvalidOperationException("Sepet boş.");

            int? musteriId = _cmbMusteri.SelectedIndex > 0
                ? _musteriler[_cmbMusteri.SelectedIndex - 1].Id
                : null;

            var kalemler = _sepet.Select(x => (x.UrunId, x.Adet)).ToList();
            var satis = await _satisService.SatisYapAsync(
                musteriId, null, Oturum.AktifKullanici?.Id, kalemler, _odemeTipi);

            XtraMessageBox.Show($"Satış tamamlandı. Tutar: {satis.ToplamTutar:N2} ₺", "POS");
            _sepet.Clear();
            SepetYenile();
            await DoldurAsync();
        });
    }
}
