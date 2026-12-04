using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;

namespace HaliSaha.UI.Forms;

public class SatisForm : Form
{
    private readonly ISatisService _satisService;
    private readonly IUrunService _urunService;
    private readonly IMusteriService _musteriService;

    private readonly ComboBox _cmbMusteri = new() { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbUrun = new() { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _numAdet = new() { Minimum = 1, Maximum = 1000, Value = 1, Width = 60 };
    private readonly ComboBox _cmbOdeme = new() { Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ListBox _lstSepet = new() { Dock = DockStyle.Fill };
    private readonly List<(int UrunId, string Ad, int Adet, decimal Fiyat)> _sepet = new();

    public SatisForm(ISatisService satisService, IUrunService urunService, IMusteriService musteriService)
    {
        _satisService = satisService;
        _urunService = urunService;
        _musteriService = musteriService;

        Text = "Ürün Satışı";
        Width = 750;
        Height = 500;

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, Padding = new Padding(8) };
        _cmbOdeme.Items.AddRange(Enum.GetNames<OdemeTipi>());
        _cmbOdeme.SelectedIndex = 0;

        ust.Controls.AddRange([
            new Label { Text = "Müşteri", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _cmbMusteri,
            new Label { Text = "Ürün", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _cmbUrun,
            new Label { Text = "Adet", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _numAdet,
            new Label { Text = "Ödeme", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _cmbOdeme
        ]);

        var btnEkle = new Button { Text = "Sepete Ekle", Width = 100 };
        var btnSat = new Button { Text = "Satışı Tamamla", Width = 120 };
        var btnTemizle = new Button { Text = "Sepeti Temizle", Width = 110 };
        btnEkle.Click += (_, _) => SepeteEkle();
        btnSat.Click += async (_, _) => await SatisYapAsync();
        btnTemizle.Click += (_, _) => { _sepet.Clear(); SepetYenile(); };
        ust.Controls.AddRange([btnEkle, btnSat, btnTemizle]);

        Controls.Add(_lstSepet);
        Controls.Add(ust);
        Load += async (_, _) => await DoldurAsync();
    }

    private async Task DoldurAsync()
    {
        var musteriler = (await _musteriService.ListeleAsync()).ToList();
        musteriler.Insert(0, new Musteri { Id = 0, AdSoyad = "(Müşterisiz)", Telefon = "-" });
        _cmbMusteri.DataSource = musteriler;
        _cmbMusteri.DisplayMember = nameof(Musteri.AdSoyad);
        _cmbMusteri.ValueMember = nameof(Musteri.Id);

        _cmbUrun.DataSource = await _urunService.ListeleAsync();
        _cmbUrun.DisplayMember = nameof(Urun.Ad);
        _cmbUrun.ValueMember = nameof(Urun.Id);
    }

    private void SepeteEkle()
    {
        if (_cmbUrun.SelectedItem is not Urun urun) return;
        _sepet.Add((urun.Id, urun.Ad, (int)_numAdet.Value, urun.BirimFiyat));
        SepetYenile();
    }

    private void SepetYenile()
    {
        _lstSepet.Items.Clear();
        foreach (var item in _sepet)
            _lstSepet.Items.Add($"{item.Ad} x{item.Adet} = {item.Adet * item.Fiyat:C2}");
        var toplam = _sepet.Sum(x => x.Adet * x.Fiyat);
        _lstSepet.Items.Add("----------------------");
        _lstSepet.Items.Add($"TOPLAM: {toplam:C2}");
    }

    private async Task SatisYapAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_sepet.Count == 0)
                throw new InvalidOperationException("Sepet boş.");

            int? musteriId = _cmbMusteri.SelectedValue is int id && id > 0 ? id : null;
            var odeme = Enum.Parse<OdemeTipi>(_cmbOdeme.SelectedItem!.ToString()!);
            var kalemler = _sepet.Select(x => (x.UrunId, x.Adet)).ToList();

            var satis = await _satisService.SatisYapAsync(
                musteriId, null, Oturum.AktifKullanici?.Id, kalemler, odeme);

            MessageBox.Show($"Satış tamamlandı. Tutar: {satis.ToplamTutar:C2}", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _sepet.Clear();
            SepetYenile();
            await DoldurAsync();
        });
    }
}
