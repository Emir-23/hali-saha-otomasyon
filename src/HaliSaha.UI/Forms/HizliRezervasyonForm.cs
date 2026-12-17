using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>B2 — Personel hızlı saha rezervasyonu (çoklu saha çizelgesi).</summary>
public class HizliRezervasyonForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISahaService _sahaService;
    private readonly IMusteriService _musteriService;
    private readonly IAnalizService _analizService;
    private readonly IKasaService _kasaService;

    private readonly Panel _cizelgeHost = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly LabelControl _lblSecili = new();
    private readonly TextEdit _txtTel = new();
    private readonly TextEdit _txtAd = new();
    private readonly ComboBoxEdit _cmbKapora = new();
    private readonly SimpleButton _btnOnayla = new() { Text = "Rezervasyonu Onayla" };
    private readonly List<SimpleButton> _tarihButonlari = new();

    private List<Saha> _sahalar = new();
    private DateTime _seciliTarih = DateTime.Today;
    private Saha? _seciliSaha;
    private TimeSpan _seciliBas;
    private TimeSpan _seciliBit;
    private decimal _seciliFiyat;

    public HizliRezervasyonForm(
        IRezervasyonService rezervasyonService,
        ISahaService sahaService,
        IMusteriService musteriService,
        IAnalizService analizService,
        IKasaService kasaService)
    {
        _rezervasyonService = rezervasyonService;
        _sahaService = sahaService;
        _musteriService = musteriService;
        _analizService = analizService;
        _kasaService = kasaService;

        Text = "Hızlı Rezervasyon";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        _cmbKapora.Properties.Items.AddRange(new object[]
        {
            "Tam Ödeme Alındı",
            "Kapora Alındı (500 ₺)",
            "Maçta Ödenecek"
        });
        _cmbKapora.SelectedIndex = 0;
        _cmbKapora.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        NightPitchTheme.StyleAccentButton(_btnOnayla);
        _btnOnayla.Click += async (_, _) => await OnaylaAsync();
        _txtTel.EditValueChanged += async (_, _) => await TelefonAraAsync();

        BuildUi();
        Load += async (_, _) =>
        {
            _sahalar = await _sahaService.ListeleAsync();
            await CizelgeYukleAsync();
        };
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var title = new Label
        {
            Text = "Hızlı Saha Rezervasyonu",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 12)
        };
        var sub = new Label
        {
            Text = "Boş saat dilimini seçin ve tezgâh üzerinden anında rezervasyon oluşturun",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 44)
        };

        var tarihler = new FlowLayoutPanel
        {
            Location = new Point(520, 16),
            Size = new Size(560, 50),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlowDirection = FlowDirection.RightToLeft
        };
        for (var i = 2; i >= 0; i--)
        {
            var d = DateTime.Today.AddDays(i);
            var label = i == 0 ? $"Bugün ({d:dd MMM})" : i == 1 ? $"Yarın ({d:dd MMM})" : d.ToString("dd MMM ddd", new System.Globalization.CultureInfo("tr-TR"));
            var b = new SimpleButton { Text = label, Width = 130, Height = 40, Tag = d };
            StyleTarih(b, i == 0);
            b.Click += async (_, _) =>
            {
                _seciliTarih = (DateTime)b.Tag!;
                foreach (var t in _tarihButonlari) StyleTarih(t, (DateTime)t.Tag! == _seciliTarih);
                await CizelgeYukleAsync();
            };
            _tarihButonlari.Add(b);
            tarihler.Controls.Add(b);
        }

        var body = new TableLayoutPanel
        {
            Location = new Point(24, 80),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

        var gridCard = NightPitchTheme.CreateCardPanel();
        gridCard.Dock = DockStyle.Fill;
        gridCard.Padding = new Padding(12);
        var gTitle = new Label
        {
            Text = "Saha Saat Çizelgesi",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 36
        };
        var legend = new Label
        {
            Text = "● Boş   ● Dolu   ● Beklemede",
            Font = NightPitchTheme.FontBody(8.5f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Top,
            Height = 22
        };
        gridCard.Controls.Add(_cizelgeHost);
        gridCard.Controls.Add(legend);
        gridCard.Controls.Add(gTitle);

        var formCard = NightPitchTheme.CreateCardPanel();
        formCard.Dock = DockStyle.Fill;
        formCard.Padding = new Padding(16);
        formCard.Margin = new Padding(8, 0, 0, 0);
        _lblSecili.Text = "Seçili Seans\n—";
        _lblSecili.Appearance.Font = NightPitchTheme.FontHeadline(12f);
        _lblSecili.Appearance.ForeColor = NightPitchTheme.OnCard;
        _lblSecili.Appearance.Options.UseFont = true;
        _lblSecili.Appearance.Options.UseForeColor = true;
        _lblSecili.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblSecili.Dock = DockStyle.Top;
        _lblSecili.AutoSizeMode = LabelAutoSizeMode.None;
        _lblSecili.Height = 56;

        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        fields.Controls.Add(Labeled("Müşteri Telefon / Ara", _txtTel), 0, 0);
        fields.Controls.Add(Labeled("Müşteri Adı Soyadı", _txtAd), 0, 1);
        fields.Controls.Add(Labeled("Kapora / Ön Ödeme", _cmbKapora), 0, 2);

        _btnOnayla.Dock = DockStyle.Bottom;
        _btnOnayla.Height = 52;
        formCard.Controls.Add(fields);
        formCard.Controls.Add(_btnOnayla);
        formCard.Controls.Add(_lblSecili);

        body.Controls.Add(gridCard, 0, 0);
        body.Controls.Add(formCard, 1, 0);

        root.Controls.Add(body);
        root.Controls.Add(tarihler);
        root.Controls.Add(sub);
        root.Controls.Add(title);
        Controls.Add(root);

        root.Resize += (_, _) =>
        {
            body.Width = root.ClientSize.Width - 48;
            body.Height = Math.Max(300, root.ClientSize.Height - 100);
            tarihler.Left = Math.Max(400, root.ClientSize.Width - 560);
        };
    }

    private static Control Labeled(string label, Control editor)
    {
        var p = new Panel { Dock = DockStyle.Fill };
        p.Controls.Add(new Label
        {
            Text = label,
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(0, 0)
        });
        editor.Dock = DockStyle.Bottom;
        editor.Height = 36;
        p.Controls.Add(editor);
        return p;
    }

    private void StyleTarih(SimpleButton b, bool aktif)
    {
        if (aktif) NightPitchTheme.StylePrimaryButton(b);
        else NightPitchTheme.StyleGhostButton(b);
    }

    private async Task CizelgeYukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var ozetler = await _analizService.TumSahalarGunlukAsync(_seciliTarih);
            var rezervasyonlar = await _rezervasyonService.ListeleAsync(_seciliTarih);
            _cizelgeHost.Controls.Clear();

            if (_sahalar.Count == 0) return;

            // Başlık satırı
            var header = new TableLayoutPanel
            {
                Location = new Point(0, 0),
                ColumnCount = _sahalar.Count + 1,
                RowCount = 1,
                Height = 36,
                Width = Math.Max(600, _cizelgeHost.ClientSize.Width - 8)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            foreach (var _ in _sahalar)
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _sahalar.Count));
            header.Controls.Add(new Label { Text = "SAAT", Font = NightPitchTheme.FontLabel(8f), ForeColor = NightPitchTheme.OnCardMuted, Dock = DockStyle.Fill }, 0, 0);
            for (var i = 0; i < _sahalar.Count; i++)
                header.Controls.Add(new Label
                {
                    Text = _sahalar[i].Ad,
                    Font = NightPitchTheme.FontLabel(10f),
                    ForeColor = NightPitchTheme.OnCard,
                    Dock = DockStyle.Fill
                }, i + 1, 0);
            _cizelgeHost.Controls.Add(header);

            var saatler = ozetler.SelectMany(o => o.Slotlar.Select(s => s.Baslangic)).Distinct().OrderBy(x => x).ToList();
            if (saatler.Count == 0)
            {
                // varsayılan akşam slotları
                for (var h = 17; h <= 23; h++)
                    saatler.Add(TimeSpan.FromHours(h));
            }

            var y = 40;
            foreach (var bas in saatler)
            {
                var bit = bas.Add(TimeSpan.FromHours(1));
                var row = new TableLayoutPanel
                {
                    Location = new Point(0, y),
                    ColumnCount = _sahalar.Count + 1,
                    RowCount = 1,
                    Height = 58,
                    Width = Math.Max(600, _cizelgeHost.ClientSize.Width - 8),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
                foreach (var _ in _sahalar)
                    row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _sahalar.Count));

                row.Controls.Add(new Label
                {
                    Text = $"{bas:hh\\:mm} – {bit:hh\\:mm}",
                    Font = NightPitchTheme.FontBody(8.5f),
                    ForeColor = NightPitchTheme.OnCardMuted,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft
                }, 0, 0);

                for (var i = 0; i < _sahalar.Count; i++)
                {
                    var saha = _sahalar[i];
                    var ozet = ozetler.FirstOrDefault(o => o.SahaId == saha.Id);
                    var slot = ozet?.Slotlar.FirstOrDefault(s => s.Baslangic == bas);
                    var rez = rezervasyonlar.FirstOrDefault(r =>
                        r.SahaId == saha.Id && r.BaslangicSaati == bas && r.Durum != RezervasyonDurumu.Iptal);

                    var btn = new SimpleButton { Dock = DockStyle.Fill, Margin = new Padding(3) };
                    if (rez is not null || (slot?.Dolu ?? false))
                    {
                        var durum = rez?.Durum ?? RezervasyonDurumu.Onaylandi;
                        btn.Text = $"{rez?.Musteri.AdSoyad ?? slot?.MusteriAdi ?? "Dolu"}\n{durum}";
                        btn.Enabled = false;
                        if (durum == RezervasyonDurumu.Beklemede)
                        {
                            btn.Appearance.BackColor = NightPitchTheme.WarningContainer;
                            btn.Appearance.ForeColor = Color.FromArgb(0x47, 0x2A, 0x00);
                        }
                        else if (durum == RezervasyonDurumu.Tamamlandi)
                        {
                            btn.Appearance.BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0);
                            btn.Appearance.ForeColor = Color.FromArgb(0x1E, 0x29, 0x3B);
                        }
                        else
                        {
                            btn.Appearance.BackColor = NightPitchTheme.DangerContainer;
                            btn.Appearance.ForeColor = Color.FromArgb(0x68, 0x00, 0x1A);
                        }
                    }
                    else
                    {
                        var fiyat = saha.SaatlikUcret;
                        btn.Text = $"Boş Slot\n{fiyat:N0} ₺";
                        btn.Appearance.BackColor = NightPitchTheme.SuccessContainer;
                        btn.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x14);
                        var sahaCap = saha;
                        var basCap = bas;
                        var bitCap = bit;
                        var fiyatCap = fiyat;
                        btn.Click += (_, _) => SlotSec(sahaCap, basCap, bitCap, fiyatCap, btn);
                    }
                    btn.Appearance.Options.UseBackColor = true;
                    btn.Appearance.Options.UseForeColor = true;
                    btn.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
                    btn.Appearance.Options.UseTextOptions = true;
                    btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
                    row.Controls.Add(btn, i + 1, 0);
                }

                _cizelgeHost.Controls.Add(row);
                y += 62;
            }
        });
    }

    private void SlotSec(Saha saha, TimeSpan bas, TimeSpan bit, decimal fiyat, SimpleButton btn)
    {
        _seciliSaha = saha;
        _seciliBas = bas;
        _seciliBit = bit;
        _seciliFiyat = fiyat;
        _lblSecili.Text = $"Seçili Seans\n{saha.Ad} • {bas:hh\\:mm} – {bit:hh\\:mm}";
        _btnOnayla.Text = $"Rezervasyonu Onayla ({fiyat:N0} ₺)";
        btn.Appearance.BackColor = NightPitchTheme.Accent;
        btn.Appearance.ForeColor = NightPitchTheme.OnAccent;
        btn.Text = $"Seçili Slot\n{fiyat:N0} ₺";
    }

    private async Task TelefonAraAsync()
    {
        var tel = _txtTel.Text.Trim();
        if (tel.Length < 7) return;
        var liste = await _musteriService.ListeleAsync(tel);
        var m = liste.FirstOrDefault();
        if (m is not null && string.IsNullOrWhiteSpace(_txtAd.Text))
            _txtAd.Text = m.AdSoyad;
    }

    private async Task OnaylaAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_seciliSaha is null)
                throw new InvalidOperationException("Önce boş bir slot seçin.");
            if (string.IsNullOrWhiteSpace(_txtAd.Text) || string.IsNullOrWhiteSpace(_txtTel.Text))
                throw new InvalidOperationException("Müşteri adı ve telefon zorunlu.");

            var musteriler = await _musteriService.ListeleAsync(_txtTel.Text.Trim());
            var musteri = musteriler.FirstOrDefault(m => m.Telefon.Contains(_txtTel.Text.Trim().Replace(" ", "")));
            if (musteri is null)
            {
                musteri = await _musteriService.EkleAsync(new Musteri
                {
                    AdSoyad = _txtAd.Text.Trim(),
                    Telefon = _txtTel.Text.Trim()
                });
            }

            var rez = await _rezervasyonService.OlusturAsync(new Rezervasyon
            {
                SahaId = _seciliSaha.Id,
                MusteriId = musteri.Id,
                Tarih = _seciliTarih,
                BaslangicSaati = _seciliBas,
                BitisSaati = _seciliBit,
                OlusturanKullaniciId = Oturum.AktifKullanici?.Id
            });

            if (_cmbKapora.SelectedIndex == 0)
            {
                await _kasaService.RezervasyonOdemesiAlAsync(
                    rez.Id, rez.Tutar, OdemeTipi.Nakit, Oturum.AktifKullanici?.Id, "Tam ödeme (tezgâh)");
            }
            else if (_cmbKapora.SelectedIndex == 1)
            {
                await _kasaService.RezervasyonOdemesiAlAsync(
                    rez.Id, Math.Min(500, rez.Tutar), OdemeTipi.Nakit, Oturum.AktifKullanici?.Id, "Kapora");
            }

            XtraMessageBox.Show($"Rezervasyon onaylandı. Tutar: {rez.Tutar:N0} ₺", "Rezervasyon");
            _seciliSaha = null;
            await CizelgeYukleAsync();
        });
    }
}
