using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>A9 — Kasa &amp; Ödemeler: özet kartları + tablo + rezervasyon tahsil paneli.</summary>
public class KasaForm : XtraForm
{
    private readonly IKasaService _kasaService;
    private readonly IRezervasyonService _rezervasyonService;

    private readonly DateEdit _dtBas = new();
    private readonly DateEdit _dtBit = new();
    private readonly GridControl _grid;
    private readonly GridView _view;

    private readonly LabelControl _kpiToplam = new();
    private readonly LabelControl _kpiNakit = new();
    private readonly LabelControl _kpiKart = new();
    private readonly LabelControl _kpiHavale = new();

    private readonly ComboBoxEdit _cmbRez = new();
    private readonly LabelControl _lblKalan = new();
    private readonly SpinEdit _numTutar = new();
    private readonly ComboBoxEdit _cmbOdeme = new();
    private readonly SimpleButton _btnTahsil = new() { Text = "Tahsil Et" };

    private readonly ComboBoxEdit _cmbManuelTur = new();
    private readonly SpinEdit _numManuelTutar = new();
    private readonly TextEdit _txtManuelAciklama = new();
    private readonly SimpleButton _btnManuel = new() { Text = "Kasa Hareketini Kaydet" };

    private List<(int Id, string Text, decimal Kalan)> _rezList = new();

    public KasaForm(IKasaService kasaService, IRezervasyonService rezervasyonService)
    {
        _kasaService = kasaService;
        _rezervasyonService = rezervasyonService;

        Text = "Kasa / Ödemeler";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);
        _dtBas.DateTime = DateTime.Today;
        _dtBit.DateTime = DateTime.Today;
        _numTutar.Properties.MinValue = 0;
        _numTutar.Properties.MaxValue = 1000000;
        _numTutar.Properties.IsFloatValue = true;
        _numTutar.Properties.EditMask = "n2";
        _cmbOdeme.Properties.Items.AddRange(new object[] { "Nakit", "Kart", "Havale" });
        _cmbOdeme.SelectedIndex = 1;
        _cmbRez.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbOdeme.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbManuelTur.Properties.Items.AddRange(new object[] { "Kasa Çıkışı (Masraf)", "Kasa Girişi (Tahsilat)" });
        _cmbManuelTur.SelectedIndex = 0;
        _cmbManuelTur.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _numManuelTutar.Properties.MinValue = 0;
        _numManuelTutar.Properties.MaxValue = 1000000;
        _numManuelTutar.Properties.IsFloatValue = true;
        NightPitchTheme.StyleAccentButton(_btnTahsil);
        NightPitchTheme.StylePrimaryButton(_btnManuel);

        BuildUi();

        _cmbRez.SelectedIndexChanged += (_, _) =>
        {
            if (_cmbRez.SelectedIndex >= 0 && _cmbRez.SelectedIndex < _rezList.Count)
            {
                var kalan = _rezList[_cmbRez.SelectedIndex].Kalan;
                _numTutar.Value = kalan;
                _lblKalan.Text = $"{kalan:N0} ₺";
                _btnTahsil.Text = $"{kalan:N0} ₺ Tahsil Et";
            }
        };

        Load += async (_, _) =>
        {
            await RezervasyonlariDoldurAsync();
            await YukleAsync();
        };
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var title = new Label
        {
            Text = "Kasa & Ödemeler",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 16)
        };
        var sub = new Label
        {
            Text = "Günlük tahsilatlar, ödeme tipi dağılımı ve kalan bakiye kapatma.",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 46)
        };

        var filtre = new FlowLayoutPanel
        {
            Location = new Point(520, 20),
            Size = new Size(560, 50),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlowDirection = FlowDirection.RightToLeft
        };
        var btnFiltre = new SimpleButton { Text = "Filtrele", Width = 100, Height = 40 };
        NightPitchTheme.StylePrimaryButton(btnFiltre);
        btnFiltre.Click += async (_, _) => await YukleAsync();
        _dtBas.Width = 130;
        _dtBit.Width = 130;
        filtre.Controls.Add(btnFiltre);
        filtre.Controls.Add(_dtBit);
        filtre.Controls.Add(new Label { Text = "—", AutoSize = true, Padding = new Padding(4, 12, 4, 0), ForeColor = NightPitchTheme.OnSurfaceMuted });
        filtre.Controls.Add(_dtBas);

        var kpis = new TableLayoutPanel
        {
            Location = new Point(24, 90),
            Size = new Size(1100, 90),
            ColumnCount = 4,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        for (var i = 0; i < 4; i++)
            kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        kpis.Controls.Add(MakeKpi("TOPLAM TAHSİLAT", _kpiToplam), 0, 0);
        kpis.Controls.Add(MakeKpi("NAKİT", _kpiNakit), 1, 0);
        kpis.Controls.Add(MakeKpi("KREDİ / BANKA KARTI", _kpiKart), 2, 0);
        kpis.Controls.Add(MakeKpi("HAVALE / EFT", _kpiHavale), 3, 0);

        var body = new TableLayoutPanel
        {
            Location = new Point(24, 200),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

        var tableCard = NightPitchTheme.CreateCardPanel();
        tableCard.Dock = DockStyle.Fill;
        _grid.Dock = DockStyle.Fill;
        tableCard.Controls.Add(_grid);

        var sag = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };

        var tahsilCard = NightPitchTheme.CreateCardPanel();
        tahsilCard.Dock = DockStyle.Top;
        tahsilCard.Height = 340;
        tahsilCard.Padding = new Padding(16);
        var tahsilTitle = new Label
        {
            Text = "Rezervasyon Tahsil Et",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        };

        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(0, 4, 0, 4)
        };
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));

        fields.Controls.Add(Labeled("Bekleyen Rezervasyon", _cmbRez), 0, 0);

        var kalanPanel = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.WarningContainer, Padding = new Padding(10) };
        var kalanLbl = new Label
        {
            Text = "Kalan Bakiye",
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = Color.FromArgb(0x47, 0x2A, 0x00),
            Dock = DockStyle.Left,
            Width = 110,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _lblKalan.Text = "0 ₺";
        _lblKalan.Appearance.Font = NightPitchTheme.FontHeadline(12f);
        _lblKalan.Appearance.ForeColor = Color.FromArgb(0x47, 0x2A, 0x00);
        _lblKalan.Appearance.Options.UseFont = true;
        _lblKalan.Appearance.Options.UseForeColor = true;
        _lblKalan.Dock = DockStyle.Right;
        kalanPanel.Controls.Add(_lblKalan);
        kalanPanel.Controls.Add(kalanLbl);
        fields.Controls.Add(kalanPanel, 0, 1);
        fields.Controls.Add(Labeled("Tahsil Edilecek Tutar (₺)", _numTutar), 0, 2);
        fields.Controls.Add(Labeled("Ödeme Yöntemi", _cmbOdeme), 0, 3);

        _btnTahsil.Dock = DockStyle.Bottom;
        _btnTahsil.Height = 44;
        _btnTahsil.Click += async (_, _) => await TahsilAsync();
        tahsilCard.Controls.Add(fields);
        tahsilCard.Controls.Add(_btnTahsil);
        tahsilCard.Controls.Add(tahsilTitle);

        var manuelCard = NightPitchTheme.CreateCardPanel();
        manuelCard.Dock = DockStyle.Fill;
        manuelCard.Padding = new Padding(16);
        manuelCard.Controls.Add(new Label
        {
            Text = "Hızlı Kasa Giriş / Çıkış",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        });
        var mFields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        mFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        mFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        mFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        mFields.Controls.Add(Labeled("İşlem Türü", _cmbManuelTur), 0, 0);
        mFields.Controls.Add(Labeled("Tutar (₺)", _numManuelTutar), 0, 1);
        mFields.Controls.Add(Labeled("Açıklama", _txtManuelAciklama), 0, 2);
        _btnManuel.Dock = DockStyle.Bottom;
        _btnManuel.Height = 44;
        _btnManuel.Click += async (_, _) => await ManuelKaydetAsync();
        manuelCard.Controls.Add(mFields);
        manuelCard.Controls.Add(_btnManuel);

        sag.Controls.Add(manuelCard);
        sag.Controls.Add(tahsilCard);

        body.Controls.Add(tableCard, 0, 0);
        body.Controls.Add(sag, 1, 0);

        root.Controls.Add(body);
        root.Controls.Add(kpis);
        root.Controls.Add(filtre);
        root.Controls.Add(sub);
        root.Controls.Add(title);
        Controls.Add(root);

        root.Resize += (_, _) =>
        {
            kpis.Width = root.ClientSize.Width - 48;
            body.Width = root.ClientSize.Width - 48;
            body.Height = Math.Max(280, root.ClientSize.Height - 220);
            filtre.Left = Math.Max(400, root.ClientSize.Width - 560);
        };
    }

    private static Control MakeKpi(string caption, LabelControl value)
    {
        var card = NightPitchTheme.CreateCardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 12, 0);
        card.Padding = new Padding(16);
        var c = new Label
        {
            Text = caption,
            Font = NightPitchTheme.FontLabel(8f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Top,
            Height = 22
        };
        value.Text = "—";
        value.Appearance.Font = NightPitchTheme.FontHeadline(16f);
        value.Appearance.ForeColor = NightPitchTheme.OnCard;
        value.Appearance.Options.UseFont = true;
        value.Appearance.Options.UseForeColor = true;
        value.Dock = DockStyle.Fill;
        card.Controls.Add(value);
        card.Controls.Add(c);
        return card;
    }

    private static Control Labeled(string label, Control editor)
    {
        var p = new Panel { Dock = DockStyle.Fill };
        var lbl = new Label
        {
            Text = label,
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(0, 0)
        };
        editor.Dock = DockStyle.Bottom;
        editor.Height = 36;
        p.Controls.Add(editor);
        p.Controls.Add(lbl);
        return p;
    }

    private async Task RezervasyonlariDoldurAsync()
    {
        var liste = await _rezervasyonService.ListeleAsync(DateTime.Today);
        var odemeler = await _kasaService.ListeleAsync(DateTime.Today.AddDays(-30), DateTime.Today.AddDays(1));

        var aktif = liste.Where(x => x.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.Beklemede or RezervasyonDurumu.Tamamlandi).ToList();
        _rezList = aktif.Select(r =>
        {
            var odenen = odemeler.Where(o => o.RezervasyonId == r.Id).Sum(o => o.Tutar);
            var kalan = Math.Max(0, r.Tutar - odenen);
            return (
                r.Id,
                $"{r.BaslangicSaati:hh\\:mm} • {r.Saha.Ad} — {r.Musteri.AdSoyad}",
                kalan
            );
        }).Where(x => x.Item3 > 0).ToList();

        _cmbRez.Properties.Items.Clear();
        foreach (var item in _rezList)
            _cmbRez.Properties.Items.Add(item.Text);
        if (_rezList.Count > 0)
        {
            _cmbRez.SelectedIndex = 0;
            _numTutar.Value = _rezList[0].Kalan;
            _lblKalan.Text = $"{_rezList[0].Kalan:N0} ₺";
            _btnTahsil.Text = $"{_rezList[0].Kalan:N0} ₺ Tahsil Et";
        }
        else
        {
            _lblKalan.Text = "0 ₺";
            _btnTahsil.Text = "Tahsil Et";
        }
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var odemeler = await _kasaService.ListeleAsync(_dtBas.DateTime.Date, _dtBit.DateTime.Date);
            DxGrid.Bind(_grid, odemeler.Select(o => new
            {
                Zaman = o.OdemeTarihi.ToString("HH:mm"),
                Tip = o.OdemeTipi switch
                {
                    OdemeTipi.Nakit => "Nakit",
                    OdemeTipi.Kart => "Kart",
                    OdemeTipi.Havale => "Havale",
                    _ => o.OdemeTipi.ToString()
                },
                Kaynak = o.RezervasyonId != null
                    ? $"Rezervasyon {(o.Rezervasyon?.Saha?.Ad is string s ? $"({s})" : $"#{o.RezervasyonId}")}"
                    : o.SatisId != null ? "Ürün Satışı (POS)" : "-",
                Musteri = o.Rezervasyon?.Musteri?.AdSoyad ?? "-",
                AlanPersonel = o.AlanKullanici?.AdSoyad ?? "-",
                Tutar = $"{o.Tutar:N0} ₺"
            }).ToList());

            _kpiToplam.Text = $"{odemeler.Sum(x => x.Tutar):N0} ₺";
            _kpiNakit.Text = $"{odemeler.Where(x => x.OdemeTipi == OdemeTipi.Nakit).Sum(x => x.Tutar):N0} ₺";
            _kpiKart.Text = $"{odemeler.Where(x => x.OdemeTipi == OdemeTipi.Kart).Sum(x => x.Tutar):N0} ₺";
            _kpiHavale.Text = $"{odemeler.Where(x => x.OdemeTipi == OdemeTipi.Havale).Sum(x => x.Tutar):N0} ₺";
        });
    }

    private async Task TahsilAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_cmbRez.SelectedIndex < 0)
                throw new InvalidOperationException("Rezervasyon seçiniz.");

            var tip = _cmbOdeme.Text switch
            {
                "Nakit" => OdemeTipi.Nakit,
                "Havale" => OdemeTipi.Havale,
                _ => OdemeTipi.Kart
            };

            await _kasaService.RezervasyonOdemesiAlAsync(
                _rezList[_cmbRez.SelectedIndex].Id,
                _numTutar.Value,
                tip,
                Oturum.AktifKullanici?.Id);

            XtraMessageBox.Show("Ödeme kaydedildi.", "Kasa");
            await RezervasyonlariDoldurAsync();
            await YukleAsync();
        });
    }

    private async Task ManuelKaydetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var cikis = _cmbManuelTur.SelectedIndex == 0;
            await _kasaService.ManuelHareketKaydetAsync(
                _numManuelTutar.Value,
                OdemeTipi.Nakit,
                _txtManuelAciklama.Text,
                Oturum.AktifKullanici?.Id,
                cikis);

            _numManuelTutar.Value = 0;
            _txtManuelAciklama.Text = "";
            XtraMessageBox.Show("Kasa hareketi kaydedildi.", "Kasa");
            await YukleAsync();
        });
    }
}
