using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;

namespace HaliSaha.UI.Forms;

public class RezervasyonForm : Form
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISahaService _sahaService;
    private readonly IMusteriService _musteriService;

    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly DateTimePicker _dtTarih = new() { Format = DateTimePickerFormat.Short, Width = 120 };
    private readonly ComboBox _cmbSaha = new() { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbMusteri = new() { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _numBas = new() { Minimum = 0, Maximum = 23, Value = 18, Width = 50 };
    private readonly NumericUpDown _numBit = new() { Minimum = 1, Maximum = 24, Value = 19, Width = 50 };
    private readonly CheckBox _chkYogun = new() { Text = "Yoğun saat fiyatı", AutoSize = true };

    public RezervasyonForm(IRezervasyonService rezervasyonService, ISahaService sahaService, IMusteriService musteriService)
    {
        _rezervasyonService = rezervasyonService;
        _sahaService = sahaService;
        _musteriService = musteriService;

        Text = "Rezervasyonlar";
        Width = 1000;
        Height = 600;

        _grid.Columns.AddRange(
            new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 },
            new DataGridViewTextBoxColumn { HeaderText = "Tarih", DataPropertyName = "TarihText", Width = 90 },
            new DataGridViewTextBoxColumn { HeaderText = "Saha", DataPropertyName = "SahaAd", Width = 100 },
            new DataGridViewTextBoxColumn { HeaderText = "Müşteri", DataPropertyName = "MusteriAd", Width = 140 },
            new DataGridViewTextBoxColumn { HeaderText = "Saat", DataPropertyName = "SaatText", Width = 100 },
            new DataGridViewTextBoxColumn { HeaderText = "Durum", DataPropertyName = "Durum", Width = 90 },
            new DataGridViewTextBoxColumn { HeaderText = "Tutar", DataPropertyName = "Tutar", Width = 90 });

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 90, Padding = new Padding(8) };
        ust.Controls.AddRange([
            new Label { Text = "Tarih", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _dtTarih,
            new Label { Text = "Saha", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _cmbSaha,
            new Label { Text = "Müşteri", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _cmbMusteri,
            new Label { Text = "Baş", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _numBas,
            new Label { Text = "Bit", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _numBit,
            _chkYogun
        ]);

        var btnEkle = new Button { Text = "Rezervasyon Ekle", Width = 130 };
        var btnIptal = new Button { Text = "İptal Et", Width = 90 };
        var btnYenile = new Button { Text = "Yenile", Width = 90 };
        btnEkle.Click += async (_, _) => await EkleAsync();
        btnIptal.Click += async (_, _) => await IptalAsync();
        btnYenile.Click += async (_, _) => await YukleAsync();
        ust.Controls.AddRange([btnEkle, btnIptal, btnYenile]);

        Controls.Add(_grid);
        Controls.Add(ust);
        Load += async (_, _) =>
        {
            await KombolariDoldurAsync();
            await YukleAsync();
        };
    }

    private async Task KombolariDoldurAsync()
    {
        var sahalar = await _sahaService.ListeleAsync();
        _cmbSaha.DataSource = sahalar;
        _cmbSaha.DisplayMember = nameof(Saha.Ad);
        _cmbSaha.ValueMember = nameof(Saha.Id);

        var musteriler = await _musteriService.ListeleAsync();
        _cmbMusteri.DataSource = musteriler;
        _cmbMusteri.DisplayMember = nameof(Musteri.AdSoyad);
        _cmbMusteri.ValueMember = nameof(Musteri.Id);
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var liste = await _rezervasyonService.ListeleAsync(_dtTarih.Value.Date);
            _grid.DataSource = liste.Select(r => new
            {
                r.Id,
                TarihText = r.Tarih.ToString("dd.MM.yyyy"),
                SahaAd = r.Saha.Ad,
                MusteriAd = r.Musteri.AdSoyad,
                SaatText = $"{r.BaslangicSaati:hh\\:mm}-{r.BitisSaati:hh\\:mm}",
                Durum = r.Durum.ToString(),
                Tutar = r.Tutar
            }).ToList();
        });
    }

    private async Task EkleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_cmbSaha.SelectedValue is null || _cmbMusteri.SelectedValue is null)
                throw new InvalidOperationException("Saha ve müşteri seçiniz.");

            var rezervasyon = new Rezervasyon
            {
                SahaId = (int)_cmbSaha.SelectedValue,
                MusteriId = (int)_cmbMusteri.SelectedValue,
                Tarih = _dtTarih.Value.Date,
                BaslangicSaati = TimeSpan.FromHours((double)_numBas.Value),
                BitisSaati = TimeSpan.FromHours((double)_numBit.Value),
                OlusturanKullaniciId = Oturum.AktifKullanici?.Id
            };

            await _rezervasyonService.OlusturAsync(rezervasyon, _chkYogun.Checked);
            MessageBox.Show("Rezervasyon oluşturuldu.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await YukleAsync();
        });
    }

    private async Task IptalAsync()
    {
        if (_grid.CurrentRow is null) return;
        var idObj = _grid.CurrentRow.Cells[0].Value;
        if (idObj is null) return;
        var id = Convert.ToInt32(idObj);

        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            await _rezervasyonService.DurumGuncelleAsync(id, RezervasyonDurumu.Iptal);
            await YukleAsync();
        });
    }
}
