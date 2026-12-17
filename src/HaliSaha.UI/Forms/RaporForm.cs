using System.Text;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>A10 — Gelir &amp; Doluluk Raporları: KPI + doluluk barları + çok satan ürünler.</summary>
public class RaporForm : XtraForm
{
    private readonly IAnalizService _analizService;
    private readonly IKasaService _kasaService;
    private readonly ISatisService _satisService;

    private readonly ComboBoxEdit _cmbDonem = new();
    private readonly LabelControl _kpiRez = new();
    private readonly LabelControl _kpiRezAlt = new();
    private readonly LabelControl _kpiPos = new();
    private readonly LabelControl _kpiPosAlt = new();
    private readonly LabelControl _kpiToplam = new();
    private readonly LabelControl _kpiToplamAlt = new();
    private readonly Panel _dolulukHost = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly GridControl _gridUrun;
    private readonly GridView _viewUrun;
    private string _ozetMetin = "";

    public RaporForm(IAnalizService analizService, IKasaService kasaService, ISatisService satisService)
    {
        _analizService = analizService;
        _kasaService = kasaService;
        _satisService = satisService;

        Text = "Raporlar";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_gridUrun, _viewUrun) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_gridUrun, _viewUrun);

        _cmbDonem.Properties.Items.AddRange(new object[]
        {
            "Bugün",
            "Bu Hafta",
            "Bu Ay"
        });
        _cmbDonem.SelectedIndex = 2;
        _cmbDonem.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDonem.Width = 180;

        BuildUi();
        Load += async (_, _) => await OlusturAsync();
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var title = new Label
        {
            Text = "Gelir & Doluluk Raporları",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 16)
        };
        var sub = new Label
        {
            Text = "Saha ve ürün performans özeti.",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 46)
        };

        var actions = new FlowLayoutPanel
        {
            Location = new Point(480, 20),
            Size = new Size(600, 50),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlowDirection = FlowDirection.RightToLeft
        };
        var btnCsv = new SimpleButton { Text = "CSV Dışa Aktar", Width = 140, Height = 40 };
        NightPitchTheme.StyleAccentButton(btnCsv);
        btnCsv.MinimumSize = new Size(120, 40);
        var btnKopyala = new SimpleButton { Text = "Özeti Kopyala", Width = 120, Height = 40 };
        NightPitchTheme.StyleGhostButton(btnKopyala);
        btnCsv.Click += (_, _) => DisaAktar();
        btnKopyala.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_ozetMetin))
            {
                Clipboard.SetText(_ozetMetin);
                XtraMessageBox.Show("Özet panoya kopyalandı.", "Raporlar");
            }
        };
        _cmbDonem.SelectedIndexChanged += async (_, _) => await OlusturAsync();
        actions.Controls.Add(btnCsv);
        actions.Controls.Add(btnKopyala);
        actions.Controls.Add(_cmbDonem);

        var kpis = new TableLayoutPanel
        {
            Location = new Point(24, 90),
            Size = new Size(1100, 120),
            ColumnCount = 3,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        for (var i = 0; i < 3; i++)
            kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        kpis.Controls.Add(MakeKpi("REZERVASYON GELİRİ", _kpiRez, _kpiRezAlt), 0, 0);
        kpis.Controls.Add(MakeKpi("ÜRÜN SATIŞI (POS)", _kpiPos, _kpiPosAlt), 1, 0);
        kpis.Controls.Add(MakeKpi("TOPLAM TAHSİLAT", _kpiToplam, _kpiToplamAlt), 2, 0);

        var bottom = new TableLayoutPanel
        {
            Location = new Point(24, 230),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        var dolulukCard = NightPitchTheme.CreateCardPanel();
        dolulukCard.Dock = DockStyle.Fill;
        dolulukCard.Margin = new Padding(0, 0, 8, 0);
        dolulukCard.Padding = new Padding(16);
        var dolulukTitle = new Label
        {
            Text = "Saha Bazlı Doluluk Oranı",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        };
        dolulukCard.Controls.Add(_dolulukHost);
        dolulukCard.Controls.Add(dolulukTitle);

        var urunCard = NightPitchTheme.CreateCardPanel();
        urunCard.Dock = DockStyle.Fill;
        urunCard.Margin = new Padding(8, 0, 0, 0);
        var urunTitle = new Label
        {
            Text = "En Çok Satan Ürünler",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(16, 12, 0, 0)
        };
        _gridUrun.Dock = DockStyle.Fill;
        urunCard.Controls.Add(_gridUrun);
        urunCard.Controls.Add(urunTitle);

        bottom.Controls.Add(dolulukCard, 0, 0);
        bottom.Controls.Add(urunCard, 1, 0);

        root.Controls.Add(bottom);
        root.Controls.Add(kpis);
        root.Controls.Add(actions);
        root.Controls.Add(sub);
        root.Controls.Add(title);
        Controls.Add(root);

        root.Resize += (_, _) =>
        {
            kpis.Width = root.ClientSize.Width - 48;
            bottom.Width = root.ClientSize.Width - 48;
            bottom.Height = Math.Max(260, root.ClientSize.Height - 250);
            actions.Left = Math.Max(400, root.ClientSize.Width - 620);
        };
    }

    private static Control MakeKpi(string caption, LabelControl value, LabelControl alt)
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
            Height = 20
        };
        value.Text = "—";
        value.Appearance.Font = NightPitchTheme.FontDisplay(20f);
        value.Appearance.ForeColor = NightPitchTheme.OnCard;
        value.Appearance.Options.UseFont = true;
        value.Appearance.Options.UseForeColor = true;
        value.Dock = DockStyle.Top;
        value.AutoSizeMode = LabelAutoSizeMode.None;
        value.Height = 42;

        alt.Text = "";
        alt.Appearance.Font = NightPitchTheme.FontLabel(8.5f);
        alt.Appearance.Options.UseFont = true;
        alt.Dock = DockStyle.Top;
        alt.AutoSizeMode = LabelAutoSizeMode.None;
        alt.Height = 24;

        card.Controls.Add(alt);
        card.Controls.Add(value);
        card.Controls.Add(c);
        return card;
    }

    private (DateTime Bas, DateTime Bit) DonemHesapla()
    {
        var bugun = DateTime.Today;
        return _cmbDonem.SelectedIndex switch
        {
            0 => (bugun, bugun),
            1 => (bugun.AddDays(-(int)bugun.DayOfWeek + (int)DayOfWeek.Monday), bugun),
            _ => (new DateTime(bugun.Year, bugun.Month, 1), bugun)
        };
    }

    private async Task OlusturAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var (bas, bit) = DonemHesapla();
            var ozet = await _analizService.DonemOzetiAsync(bas, bit);
            var odemeler = await _kasaService.ListeleAsync(bas, bit);
            var tahsilat = odemeler.Sum(x => x.Tutar);
            var acik = Math.Max(0, ozet.ToplamGelir - tahsilat);
            var macOrt = ozet.ToplamRezervasyon > 0
                ? ozet.UrunSatisGeliri / ozet.ToplamRezervasyon
                : 0;

            _kpiRez.Text = $"{ozet.RezervasyonGeliri:N0} ₺";
            _kpiRezAlt.Text = $"{ozet.ToplamRezervasyon - ozet.IptalSayisi} tamamlanan maç";
            _kpiRezAlt.Appearance.BackColor = NightPitchTheme.SuccessContainer;
            _kpiRezAlt.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x14);
            _kpiRezAlt.Appearance.Options.UseBackColor = true;
            _kpiRezAlt.Appearance.Options.UseForeColor = true;

            _kpiPos.Text = $"{ozet.UrunSatisGeliri:N0} ₺";
            _kpiPosAlt.Text = $"Maç başı ort. {macOrt:N0} ₺";
            _kpiPosAlt.Appearance.BackColor = NightPitchTheme.PrimaryContainer;
            _kpiPosAlt.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x1A);
            _kpiPosAlt.Appearance.Options.UseBackColor = true;
            _kpiPosAlt.Appearance.Options.UseForeColor = true;

            _kpiToplam.Text = $"{tahsilat:N0} ₺";
            _kpiToplamAlt.Text = $"{acik:N0} ₺ açık bakiye";
            _kpiToplamAlt.Appearance.BackColor = NightPitchTheme.WarningContainer;
            _kpiToplamAlt.Appearance.ForeColor = Color.FromArgb(0x47, 0x2A, 0x00);
            _kpiToplamAlt.Appearance.Options.UseBackColor = true;
            _kpiToplamAlt.Appearance.Options.UseForeColor = true;

            _dolulukHost.Controls.Clear();
            var y = 8;
            foreach (var s in ozet.SahaOzetleri)
            {
                var row = new Panel { Location = new Point(0, y), Size = new Size(Math.Max(360, _dolulukHost.ClientSize.Width - 16), 56), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                var ad = new Label
                {
                    Text = s.SahaAdi,
                    Font = NightPitchTheme.FontLabel(10f),
                    ForeColor = NightPitchTheme.OnCard,
                    Location = new Point(0, 0),
                    AutoSize = true
                };
                var pct = new Label
                {
                    Text = $"%{s.DolulukYuzdesi:0}",
                    Font = NightPitchTheme.FontLabel(10f),
                    ForeColor = NightPitchTheme.OnCard,
                    Location = new Point(row.Width - 50, 0),
                    AutoSize = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                var track = new Panel
                {
                    Location = new Point(0, 28),
                    Size = new Size(row.Width - 8, 14),
                    BackColor = NightPitchTheme.SurfaceCardSubtle,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                var fill = new Panel
                {
                    Location = new Point(0, 0),
                    Size = new Size(Math.Max(4, (int)(track.Width * s.DolulukYuzdesi / 100.0)), 14),
                    BackColor = NightPitchTheme.Primary
                };
                track.Controls.Add(fill);
                row.Controls.AddRange([ad, pct, track]);
                _dolulukHost.Controls.Add(row);
                y += 64;
            }

            DxGrid.Bind(_gridUrun, ozet.CokSatanUrunler.Select(u => new
            {
                Urun = u.UrunAdi,
                Adet = u.Adet,
                Ciro = $"{u.Ciro:N0} ₺"
            }).ToList());

            var sb = new StringBuilder();
            sb.AppendLine($"Dönem: {bas:dd.MM.yyyy} - {bit:dd.MM.yyyy}");
            sb.AppendLine($"Rezervasyon geliri: {ozet.RezervasyonGeliri:N0} ₺");
            sb.AppendLine($"POS: {ozet.UrunSatisGeliri:N0} ₺");
            sb.AppendLine($"Tahsilat: {tahsilat:N0} ₺ | Açık: {acik:N0} ₺");
            foreach (var s in ozet.SahaOzetleri)
                sb.AppendLine($"  {s.SahaAdi}: %{s.DolulukYuzdesi}");
            _ozetMetin = sb.ToString();
        }, this);
    }

    private void DisaAktar()
    {
        if (string.IsNullOrWhiteSpace(_ozetMetin)) return;
        using var dlg = new SaveFileDialog
        {
            Filter = "CSV|*.csv",
            FileName = $"halisaha-rapor-{DateTime.Today:yyyyMMdd}.csv"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, _ozetMetin.Replace(": ", ";"), Encoding.UTF8);
        XtraMessageBox.Show("CSV kaydedildi.", "Raporlar");
    }
}
