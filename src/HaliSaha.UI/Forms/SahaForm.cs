using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;

namespace HaliSaha.UI.Forms;

public class SahaForm : Form
{
    private readonly ISahaService _service;
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly TextBox _txtAd = new() { Width = 140 };
    private readonly NumericUpDown _numUcret = new() { DecimalPlaces = 2, Maximum = 100000, Width = 100 };
    private readonly TextBox _txtAciklama = new() { Width = 200 };
    private int? _seciliId;

    public SahaForm(ISahaService service)
    {
        _service = service;
        Text = "Sahalar";
        Width = 850;
        Height = 500;

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(8) };
        ust.Controls.AddRange([
            new Label { Text = "Ad", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _txtAd,
            new Label { Text = "Saatlik Ücret", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _numUcret,
            new Label { Text = "Açıklama", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _txtAciklama
        ]);

        var btnKaydet = new Button { Text = "Kaydet", Width = 90 };
        var btnPasif = new Button { Text = "Pasif Yap", Width = 90 };
        var btnYenile = new Button { Text = "Yenile", Width = 90 };
        btnKaydet.Click += async (_, _) => await KaydetAsync();
        btnPasif.Click += async (_, _) => await PasifAsync();
        btnYenile.Click += async (_, _) => await YukleAsync();
        ust.Controls.AddRange([btnKaydet, btnPasif, btnYenile]);

        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is Saha s)
            {
                _seciliId = s.Id;
                _txtAd.Text = s.Ad;
                _numUcret.Value = s.SaatlikUcret;
                _txtAciklama.Text = s.Aciklama ?? "";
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
                await _service.EkleAsync(new Saha
                {
                    Ad = _txtAd.Text.Trim(),
                    SaatlikUcret = _numUcret.Value,
                    Aciklama = _txtAciklama.Text.Trim()
                });
            }
            else
            {
                var s = await _service.GetirAsync(_seciliId.Value) ?? throw new InvalidOperationException("Saha yok.");
                s.Ad = _txtAd.Text.Trim();
                s.SaatlikUcret = _numUcret.Value;
                s.Aciklama = _txtAciklama.Text.Trim();
                await _service.GuncelleAsync(s);
            }

            _seciliId = null;
            await YukleAsync();
        });
    }

    private async Task PasifAsync()
    {
        if (_seciliId is null) return;
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            await _service.PasifYapAsync(_seciliId.Value);
            _seciliId = null;
            await YukleAsync();
        });
    }
}
