using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;

namespace HaliSaha.UI.Forms;

public class UrunForm : Form
{
    private readonly IUrunService _service;
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly TextBox _txtAd = new() { Width = 140 };
    private readonly TextBox _txtKategori = new() { Width = 100 };
    private readonly NumericUpDown _numFiyat = new() { DecimalPlaces = 2, Maximum = 100000, Width = 90 };
    private readonly NumericUpDown _numStok = new() { Maximum = 100000, Width = 70 };
    private int? _seciliId;

    public UrunForm(IUrunService service)
    {
        _service = service;
        Text = "Ürün / Stok";
        Width = 900;
        Height = 520;

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(8) };
        ust.Controls.AddRange([
            new Label { Text = "Ad", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _txtAd,
            new Label { Text = "Kategori", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _txtKategori,
            new Label { Text = "Fiyat", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _numFiyat,
            new Label { Text = "Stok", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _numStok
        ]);

        var btnKaydet = new Button { Text = "Kaydet", Width = 90 };
        var btnPasif = new Button { Text = "Pasif Yap", Width = 90 };
        var btnYenile = new Button { Text = "Yenile", Width = 90 };
        var btnKritik = new Button { Text = "Kritik Stok", Width = 100 };
        btnKaydet.Click += async (_, _) => await KaydetAsync();
        btnPasif.Click += async (_, _) =>
        {
            if (_seciliId is null) return;
            await UiHelpers.GuvenliCalistirAsync(async () =>
            {
                await _service.PasifYapAsync(_seciliId.Value);
                _seciliId = null;
                await YukleAsync();
            });
        };
        btnYenile.Click += async (_, _) => await YukleAsync();
        btnKritik.Click += async (_, _) =>
            await UiHelpers.GuvenliCalistirAsync(async () => _grid.DataSource = await _service.KritikStokListeleAsync());
        ust.Controls.AddRange([btnKaydet, btnPasif, btnYenile, btnKritik]);

        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is Urun u)
            {
                _seciliId = u.Id;
                _txtAd.Text = u.Ad;
                _txtKategori.Text = u.Kategori ?? "";
                _numFiyat.Value = u.BirimFiyat;
                _numStok.Value = u.StokAdedi;
            }
        };

        Controls.Add(_grid);
        Controls.Add(ust);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync() =>
        await UiHelpers.GuvenliCalistirAsync(async () => _grid.DataSource = await _service.ListeleAsync(false));

    private async Task KaydetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_seciliId is null)
            {
                await _service.EkleAsync(new Urun
                {
                    Ad = _txtAd.Text.Trim(),
                    Kategori = _txtKategori.Text.Trim(),
                    BirimFiyat = _numFiyat.Value,
                    StokAdedi = (int)_numStok.Value
                });
            }
            else
            {
                var u = await _service.GetirAsync(_seciliId.Value) ?? throw new InvalidOperationException("Ürün yok.");
                u.Ad = _txtAd.Text.Trim();
                u.Kategori = _txtKategori.Text.Trim();
                u.BirimFiyat = _numFiyat.Value;
                u.StokAdedi = (int)_numStok.Value;
                await _service.GuncelleAsync(u);
            }

            _seciliId = null;
            await YukleAsync();
        });
    }
}
