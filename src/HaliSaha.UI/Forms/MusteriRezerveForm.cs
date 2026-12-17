using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>C3 — Müşteri Saha Rezerve Et.</summary>
public class MusteriRezerveForm : XtraForm
{
    private readonly ISahaService _sahaService;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly IUrunService _urunService;
    private readonly ISatisService _satisService;

    private readonly FlowLayoutPanel _sahaSecim = new() { WrapContents = true, Height = 80, Dock = DockStyle.Top };
    private readonly FlowLayoutPanel _tarihSecim = new() { WrapContents = false, Height = 56, Dock = DockStyle.Top, AutoScroll = true };
    private readonly FlowLayoutPanel _saatSecim = new() { WrapContents = true, Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Label _ozetSaha = new() { AutoSize = true };
    private readonly Label _ozetTarih = new() { AutoSize = true };
    private readonly Label _ozetSaat = new() { AutoSize = true };
    private readonly Label _ozetTakim = new() { AutoSize = true };
    private readonly Label _ozetToplam = new() { AutoSize = true };
    private readonly CheckedListBox _ekipman = new();
    private readonly SimpleButton _btnTamamla = new();

    private List<Saha> _sahalar = [];
    private List<Urun> _urunler = [];
    private int? _seciliSahaId;
    private DateTime _seciliTarih = DateTime.Today;
    private TimeSpan? _seciliBaslangic;
    private decimal _sahaFiyat;

    public MusteriRezerveForm(
        ISahaService sahaService,
        IRezervasyonService rezervasyonService,
        IUrunService urunService,
        ISatisService satisService)
    {
        _sahaService = sahaService;
        _rezervasyonService = rezervasyonService;
        _urunService = urunService;
        _satisService = satisService;

        Text = "Saha Rezerve Et";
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

        var left = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(20)
        };
        left.Controls.Add(_saatSecim);
        left.Controls.Add(_tarihSecim);
        left.Controls.Add(_sahaSecim);
        left.Controls.Add(new Label
        {
            Text = "Saha & Saat Seçimi\n1. Saha seçin • 2. Tarih ve boş saat dilimine tıklayın",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 56
        });

        var right = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(20),
            Margin = new Padding(16, 0, 0, 0)
        };
        right.Controls.Add(new Label
        {
            Text = "Rezervasyon Özeti",
            Font = NightPitchTheme.FontHeadline(14f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        });

        var ozet = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 120,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        StyleOzet(_ozetSaha, "Saha: —");
        StyleOzet(_ozetTarih, "Tarih: —");
        StyleOzet(_ozetSaat, "Saat: —");
        StyleOzet(_ozetTakim, $"Takım: {Oturum.AktifMusteri?.TakimAdi ?? "—"}");
        ozet.Controls.AddRange([_ozetSaha, _ozetTarih, _ozetSaat, _ozetTakim]);

        _ekipman.Dock = DockStyle.Top;
        _ekipman.Height = 140;
        _ekipman.CheckOnClick = true;
        _ekipman.Font = NightPitchTheme.FontBody(10f);
        _ekipman.ItemCheck += (_, _) => BeginInvoke(GuncelleToplam);

        _ozetToplam.Font = NightPitchTheme.FontDisplay(22f);
        _ozetToplam.ForeColor = NightPitchTheme.OnCard;
        _ozetToplam.Text = "0 ₺";
        _ozetToplam.Dock = DockStyle.Top;
        _ozetToplam.Height = 48;
        _ozetToplam.TextAlign = ContentAlignment.MiddleRight;

        _btnTamamla.Text = "Rezervasyonu Tamamla";
        _btnTamamla.Dock = DockStyle.Bottom;
        _btnTamamla.Height = 52;
        NightPitchTheme.StyleAccentButton(_btnTamamla);
        _btnTamamla.Click += async (_, _) => await TamamlaAsync();

        right.Controls.Add(_btnTamamla);
        right.Controls.Add(_ozetToplam);
        right.Controls.Add(new Label
        {
            Text = "Toplam Tutar",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Top,
            Height = 24
        });
        right.Controls.Add(_ekipman);
        right.Controls.Add(new Label
        {
            Text = "Opsiyonel Ekipman",
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Top,
            Height = 28
        });
        right.Controls.Add(ozet);

        root.Controls.Add(left, 0, 0);
        root.Controls.Add(right, 1, 0);
        Controls.Add(root);
    }

    private static void StyleOzet(Label lbl, string text)
    {
        lbl.Text = text;
        lbl.Font = NightPitchTheme.FontBody(10f);
        lbl.ForeColor = NightPitchTheme.OnCard;
        lbl.Margin = new Padding(0, 4, 0, 4);
    }

    private async Task YukleAsync()
    {
        _sahalar = await _sahaService.ListeleAsync();
        _urunler = (await _urunService.ListeleAsync()).Take(6).ToList();
        _ekipman.Items.Clear();
        foreach (var u in _urunler)
            _ekipman.Items.Add($"{u.Ad}  (+{u.BirimFiyat:N0} ₺)", false);

        _sahaSecim.Controls.Clear();
        foreach (var s in _sahalar)
        {
            var btn = new SimpleButton
            {
                Text = $"{s.Ad}\n{s.SaatlikUcret:N0} ₺ / saat",
                Size = new Size(160, 64),
                Tag = s,
                Margin = new Padding(0, 0, 8, 8)
            };
            NightPitchTheme.StyleGhostButton(btn);
            btn.Appearance.ForeColor = NightPitchTheme.OnCard;
            btn.Appearance.BackColor = NightPitchTheme.SurfaceCard;
            btn.Click += async (_, _) =>
            {
                _seciliSahaId = s.Id;
                _sahaFiyat = s.SaatlikUcret;
                _ozetSaha.Text = $"Saha: {s.Ad}";
                foreach (SimpleButton b in _sahaSecim.Controls.OfType<SimpleButton>())
                {
                    if (b.Tag is Saha ss && ss.Id == s.Id) NightPitchTheme.StylePrimaryButton(b);
                    else
                    {
                        NightPitchTheme.StyleGhostButton(b);
                        b.Appearance.ForeColor = NightPitchTheme.OnCard;
                        b.Appearance.BackColor = NightPitchTheme.SurfaceCard;
                    }
                }
                GuncelleToplam();
                await SaatleriYukleAsync();
            };
            _sahaSecim.Controls.Add(btn);
        }

        _tarihSecim.Controls.Clear();
        for (var i = 0; i < 5; i++)
        {
            var d = DateTime.Today.AddDays(i);
            var btn = new SimpleButton
            {
                Text = d.ToString("dd MMM dddd", new System.Globalization.CultureInfo("tr-TR")),
                Size = new Size(140, 44),
                Tag = d,
                Margin = new Padding(0, 0, 8, 0)
            };
            if (i == 0) NightPitchTheme.StylePrimaryButton(btn);
            else
            {
                NightPitchTheme.StyleGhostButton(btn);
                btn.Appearance.ForeColor = NightPitchTheme.OnCard;
                btn.Appearance.BackColor = NightPitchTheme.SurfaceCard;
            }
            btn.Click += async (_, _) =>
            {
                _seciliTarih = d;
                _seciliBaslangic = null;
                foreach (SimpleButton b in _tarihSecim.Controls.OfType<SimpleButton>())
                {
                    if ((DateTime)b.Tag! == d) NightPitchTheme.StylePrimaryButton(b);
                    else
                    {
                        NightPitchTheme.StyleGhostButton(b);
                        b.Appearance.ForeColor = NightPitchTheme.OnCard;
                        b.Appearance.BackColor = NightPitchTheme.SurfaceCard;
                    }
                }
                _ozetTarih.Text = $"Tarih: {d:dd MMM yyyy}";
                await SaatleriYukleAsync();
            };
            _tarihSecim.Controls.Add(btn);
        }

        _ozetTarih.Text = $"Tarih: {_seciliTarih:dd MMM yyyy}";
        if (_sahalar.Count > 0)
            ((SimpleButton)_sahaSecim.Controls[0]).PerformClick();
    }

    private async Task SaatleriYukleAsync()
    {
        _saatSecim.Controls.Clear();
        if (_seciliSahaId is null) return;

        var mevcut = await _rezervasyonService.ListeleAsync(_seciliTarih, _seciliSahaId);
        var dolu = mevcut
            .Where(x => x.Durum != RezervasyonDurumu.Iptal)
            .Select(x => x.BaslangicSaati)
            .ToHashSet();

        foreach (var saat in Enumerable.Range(17, 8).Select(h => new TimeSpan(h % 24, 0, 0)))
        {
            var bitis = saat.Add(TimeSpan.FromHours(1));
            var musait = !dolu.Contains(saat);
            var btn = new SimpleButton
            {
                Size = new Size(150, 56),
                Margin = new Padding(0, 0, 8, 8),
                Enabled = musait,
                Tag = saat,
                Text = musait
                    ? $"{saat:hh\\:mm} – {bitis:hh\\:mm}\nMüsait"
                    : $"{saat:hh\\:mm} – {bitis:hh\\:mm}\nDolu"
            };

            if (!musait)
            {
                btn.Appearance.BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0);
                btn.Appearance.ForeColor = Color.FromArgb(0x1E, 0x29, 0x3B);
                btn.Appearance.Options.UseBackColor = true;
                btn.Appearance.Options.UseForeColor = true;
                btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            }
            else if (_seciliBaslangic == saat)
            {
                NightPitchTheme.StyleAccentButton(btn);
            }
            else
            {
                btn.Appearance.BackColor = NightPitchTheme.SuccessContainer;
                btn.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x14);
                btn.Appearance.Options.UseBackColor = true;
                btn.Appearance.Options.UseForeColor = true;
                btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            }

            if (musait)
            {
                btn.Click += async (_, _) =>
                {
                    _seciliBaslangic = saat;
                    _ozetSaat.Text = $"Saat: {saat:hh\\:mm} – {bitis:hh\\:mm}";
                    GuncelleToplam();
                    await SaatleriYukleAsync();
                };
            }

            _saatSecim.Controls.Add(btn);
        }
    }

    private void GuncelleToplam()
    {
        decimal ekstra = 0;
        for (var i = 0; i < _ekipman.Items.Count; i++)
        {
            if (!_ekipman.GetItemChecked(i) || i >= _urunler.Count) continue;
            ekstra += _urunler[i].BirimFiyat;
        }

        var toplam = (_seciliBaslangic.HasValue ? _sahaFiyat : 0) + ekstra;
        _ozetToplam.Text = $"{toplam:N0} ₺";
    }

    private async Task TamamlaAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_seciliSahaId is null || _seciliBaslangic is null)
            {
                XtraMessageBox.Show("Saha ve saat seçiniz.", "Rezervasyon");
                return;
            }

            var musteri = Oturum.AktifMusteri!;
            var rez = await _rezervasyonService.OlusturAsync(new Rezervasyon
            {
                SahaId = _seciliSahaId.Value,
                MusteriId = musteri.Id,
                Tarih = _seciliTarih.Date,
                BaslangicSaati = _seciliBaslangic.Value,
                BitisSaati = _seciliBaslangic.Value.Add(TimeSpan.FromHours(1)),
                Durum = RezervasyonDurumu.Onaylandi
            });

            var kalemler = new List<(int UrunId, int Adet)>();
            for (var i = 0; i < _ekipman.Items.Count; i++)
            {
                if (_ekipman.GetItemChecked(i) && i < _urunler.Count)
                    kalemler.Add((_urunler[i].Id, 1));
            }

            if (kalemler.Count > 0)
            {
                await _satisService.SatisYapAsync(
                    musteri.Id, rez.Id, null, kalemler, OdemeTipi.Nakit);
            }

            XtraMessageBox.Show("Rezervasyonunuz oluşturuldu.", "Başarılı");
            FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezervasyonlarim");
        }, _btnTamamla);
    }
}
