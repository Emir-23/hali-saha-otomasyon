using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>A6 — Rezervasyon: boş saat şeridi + oluşturma formu + gün kayıtları.</summary>
public class RezervasyonForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISahaService _sahaService;
    private readonly IMusteriService _musteriService;
    private readonly IAnalizService _analizService;

    private readonly DateEdit _dtSol = new() { Width = 140 };
    private readonly ComboBoxEdit _cmbSahaSol = new() { Width = 200 };
    private readonly FlowLayoutPanel _slotPanel = new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true };
    private readonly LabelControl _lblTahmini = new();

    private readonly ComboBoxEdit _cmbSahaForm = new();
    private readonly ComboBoxEdit _cmbMusteri = new();
    private readonly DateEdit _dtForm = new();
    private readonly SpinEdit _numBas = new();
    private readonly SpinEdit _numBit = new();
    private readonly CheckEdit _chkYogun = new() { Text = "Yoğun Saat Fiyatı" };
    private readonly SimpleButton _btnEkle = new() { Text = "Rezervasyon Ekle" };

    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly LabelControl _lblTabloBaslik = new();

    private List<Saha> _sahalar = new();
    private List<Musteri> _musteriler = new();

    public RezervasyonForm(
        IRezervasyonService rezervasyonService,
        ISahaService sahaService,
        IMusteriService musteriService,
        IAnalizService analizService)
    {
        _rezervasyonService = rezervasyonService;
        _sahaService = sahaService;
        _musteriService = musteriService;
        _analizService = analizService;

        Text = "Rezervasyonlar";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);
        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);

        _dtSol.DateTime = DateTime.Today;
        _dtForm.DateTime = DateTime.Today;
        _numBas.Properties.MinValue = 0; _numBas.Properties.MaxValue = 23; _numBas.Value = 18;
        _numBit.Properties.MinValue = 1; _numBit.Properties.MaxValue = 24; _numBit.Value = 19;
        _cmbSahaSol.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbSahaForm.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbMusteri.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        NightPitchTheme.StyleAccentButton(_btnEkle);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16),
            BackColor = NightPitchTheme.Surface
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

        root.Controls.Add(BuildSolKart(), 0, 0);
        root.Controls.Add(BuildSagKolon(), 1, 0);
        Controls.Add(root);

        _dtSol.EditValueChanged += async (_, _) => { _dtForm.DateTime = _dtSol.DateTime; await YenileHepsiAsync(); };
        _cmbSahaSol.SelectedIndexChanged += async (_, _) =>
        {
            if (_cmbSahaSol.SelectedIndex >= 0) _cmbSahaForm.SelectedIndex = _cmbSahaSol.SelectedIndex;
            await YenileHepsiAsync();
        };
        _btnEkle.Click += async (_, _) => await EkleAsync();
        _numBas.EditValueChanged += (_, _) => GuncelleTahmini();
        _numBit.EditValueChanged += (_, _) => GuncelleTahmini();
        _chkYogun.CheckedChanged += (_, _) => GuncelleTahmini();
        _cmbSahaForm.SelectedIndexChanged += (_, _) => GuncelleTahmini();

        Load += async (_, _) =>
        {
            await KombolariDoldurAsync();
            await YenileHepsiAsync();
        };
    }

    private Control BuildSolKart()
    {
        var card = NightPitchTheme.CreateCardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(16);

        var title = new Label
        {
            Text = "Boş Saat Şeridi",
            Font = NightPitchTheme.FontHeadline(13f),
            ForeColor = NightPitchTheme.OnCard,
            AutoSize = true,
            Location = new Point(16, 12)
        };
        var sub = new Label
        {
            Text = "Boş saate çift tıklayarak formu doldurun.",
            Font = NightPitchTheme.FontBody(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(16, 40)
        };

        var filters = new FlowLayoutPanel { Location = new Point(12, 70), Size = new Size(420, 50) };
        filters.Controls.AddRange([
            new Label { Text = "Tarih", AutoSize = true, Padding = new Padding(0, 10, 4, 0), ForeColor = NightPitchTheme.OnCardMuted },
            _dtSol,
            new Label { Text = "Saha", AutoSize = true, Padding = new Padding(8, 10, 4, 0), ForeColor = NightPitchTheme.OnCardMuted },
            _cmbSahaSol
        ]);

        var slotHost = new Panel { Location = new Point(12, 130), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        _slotPanel.BackColor = NightPitchTheme.SurfaceCard;
        slotHost.Controls.Add(_slotPanel);

        var legend = new Label
        {
            Text = "● Boş Saat     ● Dolu (çakışma korumalı)",
            Font = NightPitchTheme.FontBody(8.5f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Bottom,
            Height = 28,
            Padding = new Padding(16, 6, 0, 0)
        };

        card.Controls.Add(slotHost);
        card.Controls.Add(filters);
        card.Controls.Add(sub);
        card.Controls.Add(title);
        card.Controls.Add(legend);
        card.Resize += (_, _) =>
        {
            slotHost.Width = card.ClientSize.Width - 24;
            slotHost.Height = Math.Max(120, card.ClientSize.Height - 170);
        };
        return card;
    }

    private Control BuildSagKolon()
    {
        var col = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };

        var formCard = NightPitchTheme.CreateCardPanel();
        formCard.Dock = DockStyle.Top;
        formCard.Height = 200;
        formCard.Padding = new Padding(16);

        var formTitle = new Label
        {
            Text = "Yeni Rezervasyon Oluştur",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Location = new Point(16, 12),
            AutoSize = true
        };
        _lblTahmini.Text = "Tahmini: —";
        _lblTahmini.Appearance.Font = NightPitchTheme.FontHeadline(12f);
        _lblTahmini.Appearance.ForeColor = NightPitchTheme.Primary;
        _lblTahmini.Appearance.Options.UseFont = true;
        _lblTahmini.Appearance.Options.UseForeColor = true;
        _lblTahmini.Location = new Point(320, 12);

        _cmbSahaForm.Location = new Point(16, 55); _cmbSahaForm.Width = 180;
        _cmbMusteri.Location = new Point(210, 55); _cmbMusteri.Width = 200;
        _dtForm.Location = new Point(420, 55); _dtForm.Width = 120;
        _numBas.Location = new Point(16, 110); _numBas.Width = 70;
        _numBit.Location = new Point(100, 110); _numBit.Width = 70;
        _chkYogun.Location = new Point(190, 115); _chkYogun.Width = 140;
        _btnEkle.Location = new Point(350, 105); _btnEkle.Size = new Size(180, 44);

        formCard.Controls.AddRange([
            formTitle, _lblTahmini,
            new Label { Text = "Saha", Location = new Point(16, 38), AutoSize = true, ForeColor = NightPitchTheme.OnCardMuted },
            _cmbSahaForm,
            new Label { Text = "Müşteri", Location = new Point(210, 38), AutoSize = true, ForeColor = NightPitchTheme.OnCardMuted },
            _cmbMusteri,
            new Label { Text = "Tarih", Location = new Point(420, 38), AutoSize = true, ForeColor = NightPitchTheme.OnCardMuted },
            _dtForm,
            new Label { Text = "Baş", Location = new Point(16, 92), AutoSize = true, ForeColor = NightPitchTheme.OnCardMuted },
            _numBas,
            new Label { Text = "Bit", Location = new Point(100, 92), AutoSize = true, ForeColor = NightPitchTheme.OnCardMuted },
            _numBit, _chkYogun, _btnEkle
        ]);

        var tableCard = NightPitchTheme.CreateCardPanel();
        tableCard.Dock = DockStyle.Fill;
        tableCard.Padding = new Padding(0);
        _lblTabloBaslik.Text = "Günlük Kayıtlar";
        _lblTabloBaslik.Appearance.Font = NightPitchTheme.FontHeadline(11f);
        _lblTabloBaslik.Appearance.ForeColor = NightPitchTheme.OnCard;
        _lblTabloBaslik.Appearance.Options.UseFont = true;
        _lblTabloBaslik.Dock = DockStyle.Top;
        _lblTabloBaslik.AutoSizeMode = LabelAutoSizeMode.None;
        _lblTabloBaslik.Height = 40;
        _lblTabloBaslik.Padding = new Padding(16, 10, 0, 0);

        var aksiyon = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Padding = new Padding(12, 6, 0, 0),
            FlowDirection = FlowDirection.RightToLeft
        };
        var btnIptal = new SimpleButton { Text = "İptal Et", Width = 100, Height = 36 };
        var btnTamam = new SimpleButton { Text = "Tamamlandı", Width = 110, Height = 36 };
        NightPitchTheme.StylePrimaryButton(btnTamam);
        btnTamam.MinimumSize = new Size(100, 36);
        btnIptal.Appearance.BackColor = NightPitchTheme.DangerContainer;
        btnIptal.Appearance.ForeColor = Color.FromArgb(0x68, 0x00, 0x1A);
        btnIptal.Appearance.Options.UseBackColor = true;
        btnIptal.Appearance.Options.UseForeColor = true;
        btnIptal.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        btnTamam.Click += async (_, _) => await DurumAsync(RezervasyonDurumu.Tamamlandi);
        btnIptal.Click += async (_, _) => await DurumAsync(RezervasyonDurumu.Iptal);
        aksiyon.Controls.Add(btnIptal);
        aksiyon.Controls.Add(btnTamam);

        _grid.Dock = DockStyle.Fill;
        tableCard.Controls.Add(_grid);
        tableCard.Controls.Add(aksiyon);
        tableCard.Controls.Add(_lblTabloBaslik);

        col.Controls.Add(tableCard);
        col.Controls.Add(formCard);
        return col;
    }

    private async Task KombolariDoldurAsync()
    {
        _sahalar = await _sahaService.ListeleAsync();
        _musteriler = await _musteriService.ListeleAsync();

        _cmbSahaSol.Properties.Items.Clear();
        _cmbSahaForm.Properties.Items.Clear();
        foreach (var s in _sahalar)
        {
            _cmbSahaSol.Properties.Items.Add(s.Ad);
            _cmbSahaForm.Properties.Items.Add(s.Ad);
        }
        if (_sahalar.Count > 0) { _cmbSahaSol.SelectedIndex = 0; _cmbSahaForm.SelectedIndex = 0; }

        _cmbMusteri.Properties.Items.Clear();
        foreach (var m in _musteriler)
            _cmbMusteri.Properties.Items.Add($"{m.AdSoyad} ({m.Telefon})");
        if (_musteriler.Count > 0) _cmbMusteri.SelectedIndex = 0;
    }

    private async Task YenileHepsiAsync()
    {
        await SlotlariYukleAsync();
        await TabloYukleAsync();
        GuncelleTahmini();
    }

    private void GuncelleTahmini()
    {
        if (_cmbSahaForm.SelectedIndex < 0 || _cmbSahaForm.SelectedIndex >= _sahalar.Count) return;
        var saha = _sahalar[_cmbSahaForm.SelectedIndex];
        var saat = Math.Max(1, (double)(_numBit.Value - _numBas.Value));
        var tutar = saha.SaatlikUcret * (decimal)saat;
        if (_chkYogun.Checked) tutar *= 1.1m;
        _lblTahmini.Text = $"Tahmini: {tutar:N0} ₺";
    }

    private async Task SlotlariYukleAsync()
    {
        if (_cmbSahaSol.SelectedIndex < 0) return;
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var saha = _sahalar[_cmbSahaSol.SelectedIndex];
            var ozet = await _analizService.GunlukDolulukAsync(saha.Id, _dtSol.DateTime.Date);
            _slotPanel.Controls.Clear();
            foreach (var slot in ozet.Slotlar)
            {
                var btn = new SimpleButton
                {
                    Size = new Size(170, 44),
                    Margin = new Padding(4),
                    Text = $"{slot.Baslangic:hh\\:mm} – {slot.Bitis:hh\\:mm}   {(slot.Dolu ? "Dolu" : "Boş")}",
                    Tag = slot
                };
                if (slot.Dolu)
                {
                    btn.Appearance.BackColor = NightPitchTheme.DangerContainer;
                    btn.Appearance.ForeColor = Color.FromArgb(0x68, 0x00, 0x1A);
                }
                else
                {
                    btn.Appearance.BackColor = NightPitchTheme.SuccessContainer;
                    btn.Appearance.ForeColor = Color.FromArgb(0x00, 0x39, 0x14);
                }
                btn.Appearance.Options.UseBackColor = true;
                btn.Appearance.Options.UseForeColor = true;
                btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
                if (!slot.Dolu)
                {
                    btn.DoubleClick += (_, _) =>
                    {
                        _numBas.Value = slot.Baslangic.Hours;
                        _numBit.Value = slot.Bitis.Hours == 0 ? 24 : slot.Bitis.Hours;
                        GuncelleTahmini();
                    };
                    btn.Click += (_, _) =>
                    {
                        _numBas.Value = slot.Baslangic.Hours;
                        _numBit.Value = slot.Bitis.Hours == 0 ? 24 : slot.Bitis.Hours;
                        GuncelleTahmini();
                    };
                }
                _slotPanel.Controls.Add(btn);
            }
        });
    }

    private async Task TabloYukleAsync()
    {
        if (_cmbSahaSol.SelectedIndex < 0) return;
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var saha = _sahalar[_cmbSahaSol.SelectedIndex];
            var liste = await _rezervasyonService.ListeleAsync(_dtSol.DateTime.Date, saha.Id);
            _lblTabloBaslik.Text = $"{saha.Ad} — {_dtSol.DateTime:dd MMM yyyy} Kayıtları ({liste.Count})";
            DxGrid.Bind(_grid, liste.Select(r => new
            {
                r.Id,
                Saat = $"{r.BaslangicSaati:hh\\:mm} – {r.BitisSaati:hh\\:mm}",
                Musteri = r.Musteri.AdSoyad,
                Tutar = $"{r.Tutar:N0} ₺",
                Durum = r.Durum.ToString()
            }).ToList());
        });
    }

    private async Task EkleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_cmbSahaForm.SelectedIndex < 0 || _cmbMusteri.SelectedIndex < 0)
                throw new InvalidOperationException("Saha ve müşteri seçiniz.");

            var rezervasyon = new Rezervasyon
            {
                SahaId = _sahalar[_cmbSahaForm.SelectedIndex].Id,
                MusteriId = _musteriler[_cmbMusteri.SelectedIndex].Id,
                Tarih = _dtForm.DateTime.Date,
                BaslangicSaati = TimeSpan.FromHours((double)_numBas.Value),
                BitisSaati = TimeSpan.FromHours((double)_numBit.Value),
                OlusturanKullaniciId = Oturum.AktifKullanici?.Id
            };
            await _rezervasyonService.OlusturAsync(rezervasyon, _chkYogun.Checked);
            XtraMessageBox.Show("Rezervasyon oluşturuldu.", "Bilgi");
            await YenileHepsiAsync();
        });
    }

    private async Task DurumAsync(RezervasyonDurumu durum)
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var idObj = DxGrid.SeciliDeger(_view, "Id");
            if (idObj is not int id)
                throw new InvalidOperationException("Önce bir rezervasyon seçin.");

            await _rezervasyonService.DurumGuncelleAsync(id, durum);
            await YenileHepsiAsync();
        });
    }
}
