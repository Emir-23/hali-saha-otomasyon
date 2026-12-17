using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>A11 — AI Operasyon Analizi (Gemini): soru paneli + bulgular + aksiyonlar + tablo.</summary>
public class AnalizForm : XtraForm
{
    private readonly IAnalizService _analizService;

    private readonly ComboBoxEdit _cmbDonem = new();
    private readonly TextEdit _txtSoru = new();
    private readonly SimpleButton _btnAnaliz = new() { Text = "Analiz Et" };
    private readonly LabelControl _lblDurum = new();
    private readonly Panel _bulgularHost = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Panel _aksiyonHost = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly GridControl _grid;
    private readonly GridView _view;

    public AnalizForm(IAnalizService analizService)
    {
        _analizService = analizService;
        Text = "AI Analiz (Gemini)";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);

        _cmbDonem.Properties.Items.AddRange(new object[]
        {
            "Son 7 Gün",
            "Son 30 Gün",
            "Bu Ay"
        });
        _cmbDonem.SelectedIndex = 1;
        _cmbDonem.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _txtSoru.Text = "Boş saatlere kampanya öner ve düşük doluluklu sahaları analiz et";
        NightPitchTheme.StyleAccentButton(_btnAnaliz);

        _lblDurum.Text = "Gemini API Bağlı";
        _lblDurum.Appearance.BackColor = NightPitchTheme.SuccessContainer;
        _lblDurum.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x14);
        _lblDurum.Appearance.Font = NightPitchTheme.FontLabel(8.5f);
        _lblDurum.Appearance.Options.UseBackColor = true;
        _lblDurum.Appearance.Options.UseForeColor = true;
        _lblDurum.Appearance.Options.UseFont = true;
        _lblDurum.Padding = new Padding(10, 6, 10, 6);

        BuildUi();
        _btnAnaliz.Click += async (_, _) => await AiAnalizAsync();
        Load += async (_, _) => await YerelOzetAsync();
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var title = new Label
        {
            Text = "AI Operasyon Analizi (Gemini)",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 16)
        };
        var sub = new Label
        {
            Text = "Doluluk, gelir ve stok verilerine dayalı karar destek çalışma alanı.",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 46)
        };
        _lblDurum.Location = new Point(720, 24);
        _lblDurum.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        var queryCard = new PanelControl
        {
            Location = new Point(24, 80),
            Size = new Size(1100, 130),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        queryCard.Appearance.BackColor = NightPitchTheme.SurfacePanel;
        queryCard.Appearance.BorderColor = NightPitchTheme.OutlineDark;
        queryCard.Appearance.Options.UseBackColor = true;
        queryCard.Appearance.Options.UseBorderColor = true;
        queryCard.LookAndFeel.UseDefaultLookAndFeel = false;
        queryCard.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        queryCard.Padding = new Padding(16);

        var donemLbl = new Label
        {
            Text = "Analiz Dönemi",
            Font = NightPitchTheme.FontLabel(8.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Location = new Point(16, 12),
            AutoSize = true
        };
        _cmbDonem.Location = new Point(16, 34);
        _cmbDonem.Size = new Size(200, 40);

        var soruLbl = new Label
        {
            Text = "Odak Sorusu",
            Font = NightPitchTheme.FontLabel(8.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Location = new Point(240, 12),
            AutoSize = true
        };
        _txtSoru.Location = new Point(240, 34);
        _txtSoru.Size = new Size(640, 40);
        _txtSoru.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _btnAnaliz.Location = new Point(900, 34);
        _btnAnaliz.Size = new Size(160, 44);
        _btnAnaliz.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnAnaliz.MinimumSize = new Size(120, 44);

        var hazir = new FlowLayoutPanel
        {
            Location = new Point(16, 88),
            Size = new Size(1040, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        hazir.Controls.Add(new Label
        {
            Text = "Hazır Sorular:",
            Font = NightPitchTheme.FontLabel(8.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Padding = new Padding(0, 8, 8, 0)
        });
        foreach (var (metin, aktif) in new[]
        {
            ("Boş saatlere kampanya öner", true),
            ("Hangi saha düşük dolu?", false),
            ("Stok riski var mı?", false)
        })
        {
            var b = new SimpleButton { Text = metin, Height = 32, AutoWidthInLayoutControl = true };
            b.Width = Math.Max(140, metin.Length * 8);
            if (aktif) NightPitchTheme.StylePrimaryButton(b);
            else NightPitchTheme.StyleGhostButton(b);
            b.MinimumSize = new Size(100, 32);
            b.Click += (_, _) => _txtSoru.Text = metin;
            hazir.Controls.Add(b);
        }

        queryCard.Controls.AddRange([donemLbl, _cmbDonem, soruLbl, _txtSoru, _btnAnaliz, hazir]);

        var mid = new TableLayoutPanel
        {
            Location = new Point(24, 230),
            Size = new Size(1100, 220),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        var bulgularCard = NightPitchTheme.CreateCardPanel();
        bulgularCard.Dock = DockStyle.Fill;
        bulgularCard.Margin = new Padding(0, 0, 8, 0);
        bulgularCard.Padding = new Padding(16);
        var bTitle = new Label
        {
            Text = "Temel Bulgular",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        };
        bulgularCard.Controls.Add(_bulgularHost);
        bulgularCard.Controls.Add(bTitle);

        var aksiyonCard = NightPitchTheme.CreateCardPanel();
        aksiyonCard.Dock = DockStyle.Fill;
        aksiyonCard.Margin = new Padding(8, 0, 0, 0);
        aksiyonCard.Padding = new Padding(16);
        var aTitle = new Label
        {
            Text = "Önerilen Aksiyonlar",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        };
        aksiyonCard.Controls.Add(_aksiyonHost);
        aksiyonCard.Controls.Add(aTitle);

        mid.Controls.Add(bulgularCard, 0, 0);
        mid.Controls.Add(aksiyonCard, 1, 0);

        var tableCard = NightPitchTheme.CreateCardPanel();
        tableCard.Location = new Point(24, 470);
        tableCard.Size = new Size(1100, 220);
        tableCard.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _grid.Dock = DockStyle.Fill;
        tableCard.Controls.Add(_grid);

        root.Controls.Add(tableCard);
        root.Controls.Add(mid);
        root.Controls.Add(queryCard);
        root.Controls.Add(_lblDurum);
        root.Controls.Add(sub);
        root.Controls.Add(title);
        Controls.Add(root);

        root.Resize += (_, _) =>
        {
            var w = root.ClientSize.Width - 48;
            queryCard.Width = w;
            mid.Width = w;
            tableCard.Width = w;
            tableCard.Height = Math.Max(160, root.ClientSize.Height - 500);
            _txtSoru.Width = Math.Max(300, queryCard.Width - 440);
            _btnAnaliz.Left = queryCard.Width - 180;
            _lblDurum.Left = Math.Max(500, root.ClientSize.Width - 180);
        };
    }

    private (DateTime Bas, DateTime Bit) DonemHesapla()
    {
        var bit = DateTime.Today;
        return _cmbDonem.SelectedIndex switch
        {
            0 => (bit.AddDays(-7), bit),
            2 => (new DateTime(bit.Year, bit.Month, 1), bit),
            _ => (bit.AddDays(-30), bit)
        };
    }

    private async Task YerelOzetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var (bas, bit) = DonemHesapla();
            var ozet = await _analizService.DonemOzetiAsync(bas, bit);
            DoldurBulgular(ozet);
            DxGrid.Bind(_grid, ozet.SahaOzetleri.Select(x => new
            {
                Saha = x.SahaAdi,
                Doluluk = $"%{x.DolulukYuzdesi}",
                Dolu = x.DoluSlot,
                Bos = x.BosSlot,
                Oneri = x.DolulukYuzdesi < 50 ? "%20 gece indirimi önerilir" :
                        x.DolulukYuzdesi > 90 ? "Yoğun saat fiyatı korunsun" : "Okul / turnuva paketi"
            }).ToList());
        });
    }

    private void DoldurBulgular(HaliSaha.Business.Models.DonemAnalizOzeti ozet)
    {
        _bulgularHost.Controls.Clear();
        _aksiyonHost.Controls.Clear();

        var bos = ozet.EnBosSaatler.Take(2).ToList();
        var bulgular = new List<(string Baslik, string Metin)>();
        if (bos.Count > 0)
            bulgular.Add(("1. Düşük doluluk saatleri",
                $"En boş dilimler: {string.Join(", ", bos)}. Bu aralıklara kampanya açılabilir."));
        if (ozet.SahaOzetleri.Count > 0)
        {
            var dusuk = ozet.SahaOzetleri.OrderBy(x => x.DolulukYuzdesi).First();
            bulgular.Add(("2. Düşük doluluklu saha",
                $"{dusuk.SahaAdi} ortalama %{dusuk.DolulukYuzdesi:0} dolulukta."));
        }
        if (bulgular.Count == 0)
            bulgular.Add(("Veri", "Seçilen dönemde yeterli rezervasyon verisi yok."));

        var y = 0;
        foreach (var (baslik, metin) in bulgular)
        {
            var box = new Panel
            {
                Location = new Point(0, y),
                Size = new Size(Math.Max(300, _bulgularHost.ClientSize.Width - 8), 70),
                BackColor = NightPitchTheme.SurfaceCardSubtle,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Padding = new Padding(10)
            };
            box.Controls.Add(new Label
            {
                Text = baslik,
                Font = NightPitchTheme.FontLabel(10f),
                ForeColor = NightPitchTheme.OnCard,
                Dock = DockStyle.Top,
                Height = 22
            });
            box.Controls.Add(new Label
            {
                Text = metin,
                Font = NightPitchTheme.FontBody(9f),
                ForeColor = NightPitchTheme.OnCardMuted,
                Dock = DockStyle.Fill
            });
            _bulgularHost.Controls.Add(box);
            y += 78;
        }

        var aksiyonlar = new List<(string Baslik, string Metin, string Badge, bool Uyari)>();
        if (bos.Count > 0)
            aksiyonlar.Add(("Gece Baykuş İndirimi (%20)",
                $"Boş saatlere ({string.Join(", ", bos)}) indirimli fiyat açın.",
                "Gelir potansiyeli", false));
        if (ozet.KritikStokUrunleri.Count > 0)
            aksiyonlar.Add(("Acil Stok Siparişi",
                string.Join(", ", ozet.KritikStokUrunleri.Take(3)),
                "Öncelikli", true));
        if (aksiyonlar.Count == 0)
            aksiyonlar.Add(("Mevcut tempo korunabilir",
                "Belirgin düşük doluluk veya stok riski görünmüyor.",
                "Stabil", false));

        y = 0;
        foreach (var (baslik, metin, badge, uyari) in aksiyonlar)
        {
            var box = new Panel
            {
                Location = new Point(0, y),
                Size = new Size(Math.Max(300, _aksiyonHost.ClientSize.Width - 8), 70),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Controls.Add(new Label
            {
                Text = baslik,
                Font = NightPitchTheme.FontLabel(10f),
                ForeColor = NightPitchTheme.OnCard,
                Location = new Point(8, 6),
                AutoSize = true
            });
            box.Controls.Add(new Label
            {
                Text = metin,
                Font = NightPitchTheme.FontBody(9f),
                ForeColor = NightPitchTheme.OnCardMuted,
                Location = new Point(8, 32),
                Size = new Size(box.Width - 120, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });
            var badgeLbl = new Label
            {
                Text = badge,
                Font = NightPitchTheme.FontLabel(8f),
                AutoSize = true,
                Location = new Point(box.Width - 110, 8),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Padding = new Padding(6, 2, 6, 2),
                BackColor = uyari ? NightPitchTheme.WarningContainer : NightPitchTheme.SuccessContainer,
                ForeColor = uyari ? Color.FromArgb(0x47, 0x2A, 0x00) : Color.FromArgb(0x00, 0x39, 0x14)
            };
            box.Controls.Add(badgeLbl);
            _aksiyonHost.Controls.Add(box);
            y += 78;
        }
    }

    private async Task AiAnalizAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var (bas, bit) = DonemHesapla();
            var sonuc = await _analizService.GeminiIleAnalizAsync(bas, bit, _txtSoru.Text);

            _bulgularHost.Controls.Clear();
            var box = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(4) };
            box.Controls.Add(new Label
            {
                Text = sonuc.Baslik + Environment.NewLine + Environment.NewLine + sonuc.AnalizMetni,
                Font = NightPitchTheme.FontBody(9.5f),
                ForeColor = NightPitchTheme.OnCard,
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(Math.Max(280, _bulgularHost.ClientSize.Width - 16), 0)
            });
            _bulgularHost.Controls.Add(box);

            _aksiyonHost.Controls.Clear();
            var y = 0;
            var oneriler = sonuc.Oneriler.Count > 0
                ? sonuc.Oneriler
                : new List<string> { "Gemini yanıtındaki aksiyon maddelerini uygulayın." };
            foreach (var o in oneriler)
            {
                var row = new Panel
                {
                    Location = new Point(0, y),
                    Size = new Size(Math.Max(280, _aksiyonHost.ClientSize.Width - 8), 56),
                    BackColor = NightPitchTheme.SurfaceCardSubtle,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    Padding = new Padding(8)
                };
                row.Controls.Add(new Label
                {
                    Text = o,
                    Font = NightPitchTheme.FontBody(9f),
                    ForeColor = NightPitchTheme.OnCard,
                    Dock = DockStyle.Fill
                });
                _aksiyonHost.Controls.Add(row);
                y += 62;
            }

            if (sonuc.HamVeri is not null)
            {
                DxGrid.Bind(_grid, sonuc.HamVeri.SahaOzetleri.Select(x => new
                {
                    Saha = x.SahaAdi,
                    Doluluk = $"%{x.DolulukYuzdesi}",
                    Dolu = x.DoluSlot,
                    Bos = x.BosSlot,
                    Oneri = x.DolulukYuzdesi < 50 ? "%20 gece indirimi önerilir" :
                            x.DolulukYuzdesi > 90 ? "Yoğun saat fiyatı korunsun" : "—"
                }).ToList());
            }
        }, this);
    }
}
