using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

public class DashboardForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly IAnalizService _analizService;
    private readonly IKasaService _kasaService;
    private readonly IUrunService _urunService;
    private readonly LabelControl _lblHosgeldin = new();
    private readonly LabelControl _lblTarih = new();
    private readonly LabelControl _kpiRez = new();
    private readonly LabelControl _kpiKasa = new();
    private readonly LabelControl _kpiStok = new();
    private readonly LabelControl _kpiDoluluk = new();
    private readonly LabelControl _dikkat1 = new();
    private readonly LabelControl _dikkat2 = new();
    private readonly GridControl _grid;
    private readonly GridView _view;

    public DashboardForm(
        IRezervasyonService rezervasyonService,
        IAnalizService analizService,
        IKasaService kasaService,
        IUrunService urunService)
    {
        _rezervasyonService = rezervasyonService;
        _analizService = analizService;
        _kasaService = kasaService;
        _urunService = urunService;

        Text = "Gösterge Paneli";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);

        BuildUi();
        Load += async (_, _) => await YukleAsync();
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        // Üst: karşılama
        _lblHosgeldin.Text = $"Hoş Geldiniz, {Oturum.AktifKullanici?.AdSoyad}";
        _lblHosgeldin.Appearance.Font = NightPitchTheme.FontDisplay(22f);
        _lblHosgeldin.Appearance.ForeColor = NightPitchTheme.OnSurface;
        _lblHosgeldin.Appearance.Options.UseFont = true;
        _lblHosgeldin.Appearance.Options.UseForeColor = true;
        _lblHosgeldin.Location = new Point(24, 16);

        _lblTarih.Text = DateTime.Now.ToString("dd MMMM yyyy, dddd — Operasyon özeti", new System.Globalization.CultureInfo("tr-TR"));
        _lblTarih.Appearance.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblTarih.Appearance.Font = NightPitchTheme.FontBody(10f);
        _lblTarih.Appearance.Options.UseForeColor = true;
        _lblTarih.Appearance.Options.UseFont = true;
        _lblTarih.Location = new Point(24, 52);

        // Hızlı aksiyonlar
        var actions = new FlowLayoutPanel
        {
            Location = new Point(24, 90),
            Size = new Size(1200, 60),
            WrapContents = false
        };
        actions.Controls.Add(MakeAccent("＋  Yeni Rezervasyon", () => ParentNavigate("rezervasyon")));
        actions.Controls.Add(MakeGhost("Ürün Satışı", () => ParentNavigate("satis")));
        actions.Controls.Add(MakeGhost("Kasa", () => ParentNavigate("kasa")));
        actions.Controls.Add(MakeGhost("AI Analiz", () => ParentNavigate("ai")));
        actions.Controls.Add(MakeGhost("Yenile", () => _ = YukleAsync()));

        // KPI kartları
        var kpis = new TableLayoutPanel
        {
            Location = new Point(24, 160),
            Size = new Size(1200, 110),
            ColumnCount = 4,
            RowCount = 1
        };
        for (var i = 0; i < 4; i++)
            kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

        kpis.Controls.Add(MakeKpiCard("Bugünkü Rezervasyon", _kpiRez), 0, 0);
        kpis.Controls.Add(MakeKpiCard("Günlük Kasa", _kpiKasa), 1, 0);
        kpis.Controls.Add(MakeKpiCard("Kritik Stok", _kpiStok), 2, 0);
        kpis.Controls.Add(MakeKpiCard("Ortalama Doluluk", _kpiDoluluk), 3, 0);

        // Alt: tablo + dikkat
        var bottom = new Panel { Location = new Point(24, 290), Size = new Size(1200, 420) };

        var tableCard = NightPitchTheme.CreateCardPanel();
        tableCard.Location = new Point(0, 0);
        tableCard.Size = new Size(860, 420);
        var tableTitle = new Label
        {
            Text = "Bugünkü Rezervasyonlar",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(16, 12, 0, 0)
        };
        _grid.Dock = DockStyle.Fill;
        tableCard.Controls.Add(_grid);
        tableCard.Controls.Add(tableTitle);

        var dikkat = new Panel
        {
            Location = new Point(880, 0),
            Size = new Size(320, 420),
            BackColor = NightPitchTheme.SurfacePanel
        };
        var dikkatTitle = new Label
        {
            Text = "⚠  Dikkat",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnSurface,
            Location = new Point(16, 16),
            AutoSize = true
        };
        _dikkat1.AutoSize = false;
        _dikkat1.Size = new Size(288, 90);
        _dikkat1.Location = new Point(16, 60);
        _dikkat1.Appearance.BackColor = NightPitchTheme.SurfacePanelElevated;
        _dikkat1.Appearance.ForeColor = NightPitchTheme.OnSurface;
        _dikkat1.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _dikkat1.Appearance.Options.UseBackColor = true;
        _dikkat1.Appearance.Options.UseForeColor = true;
        _dikkat1.Padding = new Padding(10);
        _dikkat1.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;

        _dikkat2.AutoSize = false;
        _dikkat2.Size = new Size(288, 90);
        _dikkat2.Location = new Point(16, 170);
        _dikkat2.Appearance.BackColor = NightPitchTheme.SurfacePanelElevated;
        _dikkat2.Appearance.ForeColor = NightPitchTheme.OnSurface;
        _dikkat2.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _dikkat2.Appearance.Options.UseBackColor = true;
        _dikkat2.Appearance.Options.UseForeColor = true;
        _dikkat2.Padding = new Padding(10);
        _dikkat2.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;

        dikkat.Controls.AddRange([dikkatTitle, _dikkat1, _dikkat2]);

        bottom.Controls.Add(tableCard);
        bottom.Controls.Add(dikkat);

        root.Controls.Add(_lblHosgeldin);
        root.Controls.Add(_lblTarih);
        root.Controls.Add(actions);
        root.Controls.Add(kpis);
        root.Controls.Add(bottom);

        root.Resize += (_, _) =>
        {
            var w = Math.Max(900, root.ClientSize.Width - 48);
            actions.Width = w;
            kpis.Width = w;
            bottom.Width = w;
            bottom.Height = Math.Max(300, root.ClientSize.Height - 310);
            tableCard.Width = (int)(w * 0.72);
            tableCard.Height = bottom.Height;
            dikkat.Left = tableCard.Right + 16;
            dikkat.Width = w - tableCard.Width - 16;
            dikkat.Height = bottom.Height;
        };

        Controls.Add(root);
    }

    private Panel MakeKpiCard(string title, LabelControl valueLabel)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 12, 0),
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(16)
        };
        var t = new Label
        {
            Text = title,
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(16, 14)
        };
        valueLabel.Appearance.Font = NightPitchTheme.FontDisplay(18f);
        valueLabel.Appearance.ForeColor = NightPitchTheme.OnCard;
        valueLabel.Appearance.Options.UseFont = true;
        valueLabel.Appearance.Options.UseForeColor = true;
        valueLabel.Location = new Point(16, 48);
        valueLabel.Text = "—";
        card.Controls.Add(t);
        card.Controls.Add(valueLabel);
        return card;
    }

    private SimpleButton MakeAccent(string text, Action onClick)
    {
        var b = new SimpleButton { Text = text, Size = new Size(180, 52), Margin = new Padding(0, 0, 8, 0) };
        NightPitchTheme.StyleAccentButton(b);
        b.Click += (_, _) => onClick();
        return b;
    }

    private SimpleButton MakeGhost(string text, Action onClick)
    {
        var b = new SimpleButton { Text = text, Size = new Size(130, 52), Margin = new Padding(0, 0, 8, 0) };
        NightPitchTheme.StyleGhostButton(b);
        b.Click += (_, _) => onClick();
        return b;
    }

    private void ParentNavigate(string key)
    {
        Control? c = Parent;
        while (c is not null && c is not MainForm)
            c = c.Parent;
        if (c is MainForm main)
            main.Navigate(key);
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var bugun = DateTime.Today;
            var rezervasyonlar = await _rezervasyonService.ListeleAsync(bugun);
            var aktif = rezervasyonlar.Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
            var kasa = await _kasaService.GunlukOzetAsync(bugun);
            var kritik = await _urunService.KritikStokListeleAsync();
            var doluluklar = await _analizService.TumSahalarGunlukAsync(bugun);
            var ort = doluluklar.Count == 0 ? 0 : doluluklar.Average(x => x.DolulukYuzdesi);

            _kpiRez.Text = $"{aktif.Count} Maç";
            _kpiKasa.Text = $"{kasa.ToplamTahsilat:N0} ₺";
            _kpiStok.Text = $"{kritik.Count} Ürün";
            _kpiDoluluk.Text = $"%{ort:0.#}";

            DxGrid.Bind(_grid, aktif.Select(r => new
            {
                Saat = $"{r.BaslangicSaati:hh\\:mm} – {r.BitisSaati:hh\\:mm}",
                Saha = r.Saha.Ad,
                Musteri = r.Musteri.AdSoyad,
                Telefon = r.Musteri.Telefon,
                Tutar = $"{r.Tutar:N0} ₺",
                Durum = r.Durum.ToString()
            }).ToList());

            _dikkat1.Text = kritik.Count == 0
                ? "Kritik Stok\nSorun yok — stok seviyeleri normal."
                : $"Kritik Stok\n{string.Join(", ", kritik.Take(3).Select(x => $"{x.Ad} ({x.StokAdedi})"))}";

            var bos = doluluklar.OrderBy(x => x.DolulukYuzdesi).FirstOrDefault();
            _dikkat2.Text = bos is null
                ? "Boş Saat Uyarısı\nSaha verisi yok."
                : $"Boş Saat Uyarısı\n{bos.SahaAdi} doluluk %{bos.DolulukYuzdesi}. Boş slot: {bos.BosSlot}";
        });
    }
}
