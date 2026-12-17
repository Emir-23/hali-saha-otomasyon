using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>B1 — Personel Tezgâh Operasyon Paneli.</summary>
public class PersonelDashboardForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly IKasaService _kasaService;
    private readonly ISatisService _satisService;
    private readonly IAnalizService _analizService;
    private readonly ISahaService _sahaService;

    private readonly LabelControl _kpiMac = new();
    private readonly LabelControl _kpiMacAlt = new();
    private readonly LabelControl _kpiKasa = new();
    private readonly LabelControl _kpiKasaAlt = new();
    private readonly LabelControl _kpiBufe = new();
    private readonly LabelControl _kpiBufeAlt = new();
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly Panel _sahaDurumHost = new() { Dock = DockStyle.Fill, AutoScroll = true };

    public PersonelDashboardForm(
        IRezervasyonService rezervasyonService,
        IKasaService kasaService,
        ISatisService satisService,
        IAnalizService analizService,
        ISahaService sahaService)
    {
        _rezervasyonService = rezervasyonService;
        _kasaService = kasaService;
        _satisService = satisService;
        _analizService = analizService;
        _sahaService = sahaService;

        Text = "Ana Panel";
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

        var title = new Label
        {
            Text = "Tezgâh Operasyon Paneli",
            Font = NightPitchTheme.FontDisplay(20f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 12)
        };
        var sub = new Label
        {
            Text = DateTime.Now.ToString("dd MMMM yyyy, dddd — Sıradaki maçlar ve hızlı kasa işlemleri",
                new System.Globalization.CultureInfo("tr-TR")),
            Font = NightPitchTheme.FontBody(10f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 48)
        };

        var actions = new FlowLayoutPanel
        {
            Location = new Point(24, 85),
            Size = new Size(1100, 60),
            WrapContents = false
        };
        actions.Controls.Add(MakeAccent("＋  Yeni Rezervasyon", () => ParentNavigate("rezervasyon")));
        actions.Controls.Add(MakeGhost("Hızlı Ürün Satışı", () => ParentNavigate("satis")));
        actions.Controls.Add(MakeGhost("Tahsilat Al", () => ParentNavigate("kasa")));
        actions.Controls.Add(MakeGhost("Müşteri Kaydı", () => ParentNavigate("musteri")));

        var kpis = new TableLayoutPanel
        {
            Location = new Point(24, 155),
            Size = new Size(1100, 100),
            ColumnCount = 3,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        for (var i = 0; i < 3; i++) kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        kpis.Controls.Add(MakeKpi("Sıradaki Maçlar (2 Saat)", _kpiMac, _kpiMacAlt), 0, 0);
        kpis.Controls.Add(MakeKpi("Vardiya Kasası", _kpiKasa, _kpiKasaAlt), 1, 0);
        kpis.Controls.Add(MakeKpi("Büfe & Ekipman Satışı", _kpiBufe, _kpiBufeAlt), 2, 0);

        var bottom = new TableLayoutPanel
        {
            Location = new Point(24, 275),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

        var tableCard = NightPitchTheme.CreateCardPanel();
        tableCard.Dock = DockStyle.Fill;
        var tTitle = new Label
        {
            Text = "Sıradaki Maçlar & Giriş Kontrolü",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(16, 12, 0, 0)
        };
        _grid.Dock = DockStyle.Fill;
        tableCard.Controls.Add(_grid);
        tableCard.Controls.Add(tTitle);

        var sahaCard = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
            Margin = new Padding(8, 0, 0, 0)
        };
        sahaCard.Appearance.BackColor = NightPitchTheme.SurfacePanel;
        sahaCard.Appearance.BorderColor = NightPitchTheme.OutlineDark;
        sahaCard.Appearance.Options.UseBackColor = true;
        sahaCard.Appearance.Options.UseBorderColor = true;
        sahaCard.LookAndFeel.UseDefaultLookAndFeel = false;
        sahaCard.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        sahaCard.Padding = new Padding(12);
        var sTitle = new Label
        {
            Text = "Anlık Saha Durumu",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Top,
            Height = 36
        };
        var btnIsik = new SimpleButton { Text = "Saha Aydınlatmasını Yönet", Dock = DockStyle.Bottom, Height = 44 };
        NightPitchTheme.StyleGhostButton(btnIsik);
        btnIsik.Click += (_, _) => XtraMessageBox.Show("Aydınlatma entegrasyonu sonraki aşamada bağlanacak.", "Saha");
        sahaCard.Controls.Add(_sahaDurumHost);
        sahaCard.Controls.Add(btnIsik);
        sahaCard.Controls.Add(sTitle);

        bottom.Controls.Add(tableCard, 0, 0);
        bottom.Controls.Add(sahaCard, 1, 0);

        root.Controls.Add(bottom);
        root.Controls.Add(kpis);
        root.Controls.Add(actions);
        root.Controls.Add(sub);
        root.Controls.Add(title);
        Controls.Add(root);

        root.Resize += (_, _) =>
        {
            kpis.Width = root.ClientSize.Width - 48;
            actions.Width = root.ClientSize.Width - 48;
            bottom.Width = root.ClientSize.Width - 48;
            bottom.Height = Math.Max(260, root.ClientSize.Height - 290);
        };
    }

    private Control MakeKpi(string title, LabelControl value, LabelControl alt)
    {
        var card = NightPitchTheme.CreateCardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 12, 0);
        card.Padding = new Padding(16);
        card.Controls.Add(new Label
        {
            Text = title,
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Top,
            Height = 22
        });
        value.Text = "—";
        value.Appearance.Font = NightPitchTheme.FontHeadline(16f);
        value.Appearance.ForeColor = NightPitchTheme.OnCard;
        value.Appearance.Options.UseFont = true;
        value.Appearance.Options.UseForeColor = true;
        value.Dock = DockStyle.Top;
        value.AutoSizeMode = LabelAutoSizeMode.None;
        value.Height = 36;
        alt.Text = "";
        alt.Appearance.Font = NightPitchTheme.FontLabel(8.5f);
        alt.Appearance.Options.UseFont = true;
        alt.Dock = DockStyle.Top;
        alt.AutoSizeMode = LabelAutoSizeMode.None;
        alt.Height = 22;
        card.Controls.Add(alt);
        card.Controls.Add(value);
        return card;
    }

    private static SimpleButton MakeAccent(string text, Action onClick)
    {
        var b = new SimpleButton { Text = text, Size = new Size(180, 52), Margin = new Padding(0, 0, 8, 0) };
        NightPitchTheme.StyleAccentButton(b);
        b.Click += (_, _) => onClick();
        return b;
    }

    private static SimpleButton MakeGhost(string text, Action onClick)
    {
        var b = new SimpleButton { Text = text, Size = new Size(150, 52), Margin = new Padding(0, 0, 8, 0) };
        NightPitchTheme.StyleGhostButton(b);
        b.Click += (_, _) => onClick();
        return b;
    }

    private void ParentNavigate(string key)
    {
        Control? c = Parent;
        while (c is not null && c is not MainForm) c = c.Parent;
        if (c is MainForm main) main.Navigate(key);
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var bugun = DateTime.Today;
            var rez = await _rezervasyonService.ListeleAsync(bugun);
            var simdi = DateTime.Now.TimeOfDay;
            var ikiSaat = simdi.Add(TimeSpan.FromHours(2));
            var siradaki = rez.Where(r =>
                r.Durum != RezervasyonDurumu.Iptal &&
                r.BaslangicSaati >= simdi.Subtract(TimeSpan.FromMinutes(30)) &&
                r.BaslangicSaati <= ikiSaat).OrderBy(r => r.BaslangicSaati).ToList();

            var odemeler = await _kasaService.ListeleAsync(bugun, bugun);
            var odenen = odemeler.Where(o => o.RezervasyonId != null)
                .GroupBy(o => o.RezervasyonId!.Value)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Tutar));

            var bekleme = siradaki.Count(r =>
            {
                var kalan = r.Tutar - (odenen.TryGetValue(r.Id, out var o) ? o : 0);
                return kalan > 0;
            });

            _kpiMac.Text = $"{siradaki.Count} Maç";
            _kpiMacAlt.Text = $"{bekleme} Ödeme Bekliyor";
            _kpiMacAlt.Appearance.BackColor = NightPitchTheme.SuccessContainer;
            _kpiMacAlt.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x14);
            _kpiMacAlt.Appearance.Options.UseBackColor = true;
            _kpiMacAlt.Appearance.Options.UseForeColor = true;

            var ozet = await _kasaService.GunlukOzetAsync(bugun);
            _kpiKasa.Text = $"{ozet.ToplamTahsilat:N0} ₺";
            _kpiKasaAlt.Text = $"Nakit {ozet.Nakit:N0} ₺ • Kart {ozet.Kart:N0} ₺";

            var satislar = await _satisService.ListeleAsync(bugun, bugun);
            _kpiBufe.Text = $"{satislar.Sum(s => s.ToplamTutar):N0} ₺";
            _kpiBufeAlt.Text = $"{satislar.Count} İşlem";
            _kpiBufeAlt.Appearance.BackColor = NightPitchTheme.PrimaryContainer;
            _kpiBufeAlt.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x1A);
            _kpiBufeAlt.Appearance.Options.UseBackColor = true;
            _kpiBufeAlt.Appearance.Options.UseForeColor = true;

            DxGrid.Bind(_grid, siradaki.Select(r =>
            {
                var odenenTutar = odenen.TryGetValue(r.Id, out var o) ? o : 0m;
                var kalan = Math.Max(0, r.Tutar - odenenTutar);
                var durum = kalan <= 0 ? "Ödendi" : r.Durum.ToString();
                return new
                {
                    r.Id,
                    Saat = $"{r.BaslangicSaati:hh\\:mm} – {r.BitisSaati:hh\\:mm}",
                    Saha = r.Saha.Ad,
                    Musteri = r.Musteri.AdSoyad,
                    Kalan = $"{kalan:N0} ₺",
                    Durum = durum
                };
            }).ToList());

            var sahalar = await _sahaService.ListeleAsync();
            var doluluk = await _analizService.TumSahalarGunlukAsync(bugun);
            _sahaDurumHost.Controls.Clear();
            var y = 0;
            foreach (var s in sahalar)
            {
                var aktif = rez.FirstOrDefault(r =>
                    r.SahaId == s.Id
                    && (r.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.Tamamlandi or RezervasyonDurumu.Beklemede)
                    && r.BaslangicSaati <= simdi && r.BitisSaati > simdi);
                var bekle = rez.FirstOrDefault(r =>
                    r.SahaId == s.Id && r.Durum == RezervasyonDurumu.Beklemede &&
                    r.BaslangicSaati > simdi && r.BaslangicSaati <= simdi.Add(TimeSpan.FromHours(1)));

                string durumText;
                Color bg, fg;
                string alt;
                if (aktif is not null)
                {
                    durumText = "Maçta";
                    bg = NightPitchTheme.DangerContainer;
                    fg = Color.FromArgb(0x68, 0x00, 0x1A);
                    alt = $"{aktif.Musteri.AdSoyad} • {aktif.BaslangicSaati:hh\\:mm}–{aktif.BitisSaati:hh\\:mm}";
                }
                else if (bekle is not null)
                {
                    durumText = "Bekliyor";
                    bg = NightPitchTheme.WarningContainer;
                    fg = Color.FromArgb(0x47, 0x2A, 0x00);
                    alt = $"{bekle.Musteri.AdSoyad} • Giriş Bekliyor";
                }
                else
                {
                    durumText = "Boş";
                    bg = NightPitchTheme.SuccessContainer;
                    fg = Color.FromArgb(0x00, 0x39, 0x14);
                    alt = "Şu an boş";
                }

                var box = new Panel
                {
                    Location = new Point(0, y),
                    Size = new Size(Math.Max(220, _sahaDurumHost.ClientSize.Width - 8), 64),
                    BackColor = NightPitchTheme.SurfacePanelElevated,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    Padding = new Padding(10)
                };
                box.Controls.Add(new Label
                {
                    Text = s.Ad,
                    Font = NightPitchTheme.FontLabel(10f),
                    ForeColor = NightPitchTheme.OnSurface,
                    Location = new Point(10, 8),
                    AutoSize = true
                });
                box.Controls.Add(new Label
                {
                    Text = alt,
                    Font = NightPitchTheme.FontBody(8.5f),
                    ForeColor = NightPitchTheme.OnSurfaceMuted,
                    Location = new Point(10, 32),
                    AutoSize = true
                });
                var badge = new Label
                {
                    Text = durumText,
                    Font = NightPitchTheme.FontLabel(8f),
                    BackColor = bg,
                    ForeColor = fg,
                    AutoSize = true,
                    Location = new Point(box.Width - 70, 12),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Padding = new Padding(6, 2, 6, 2)
                };
                box.Controls.Add(badge);
                _sahaDurumHost.Controls.Add(box);
                y += 72;
            }

            _ = doluluk; // dönem özeti gerekirse
        });
    }
}
