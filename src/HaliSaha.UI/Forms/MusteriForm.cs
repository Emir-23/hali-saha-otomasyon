using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;

namespace HaliSaha.UI.Forms;

public class MusteriForm : Form
{
    private readonly IMusteriService _service;
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false };
    private readonly TextBox _txtAd = new() { Width = 180 };
    private readonly TextBox _txtTel = new() { Width = 140 };
    private readonly TextBox _txtEmail = new() { Width = 160 };
    private readonly TextBox _txtAra = new() { Width = 160 };
    private int? _seciliId;

    public MusteriForm(IMusteriService service)
    {
        _service = service;
        Text = "Müşteriler";
        Width = 900;
        Height = 550;

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, Padding = new Padding(8) };
        ust.Controls.Add(new Label { Text = "Ad Soyad", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        ust.Controls.Add(_txtAd);
        ust.Controls.Add(new Label { Text = "Telefon", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        ust.Controls.Add(_txtTel);
        ust.Controls.Add(new Label { Text = "E-posta", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        ust.Controls.Add(_txtEmail);

        var btnKaydet = new Button { Text = "Kaydet", Width = 90 };
        var btnSil = new Button { Text = "Pasif Yap", Width = 90 };
        var btnYenile = new Button { Text = "Yenile", Width = 90 };
        btnKaydet.Click += async (_, _) => await KaydetAsync();
        btnSil.Click += async (_, _) => await PasifAsync();
        btnYenile.Click += async (_, _) => await YukleAsync();
        ust.Controls.Add(btnKaydet);
        ust.Controls.Add(btnSil);
        ust.Controls.Add(btnYenile);
        ust.Controls.Add(new Label { Text = "Ara", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
        ust.Controls.Add(_txtAra);
        var btnAra = new Button { Text = "Ara", Width = 70 };
        btnAra.Click += async (_, _) => await YukleAsync();
        ust.Controls.Add(btnAra);

        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is Musteri m)
            {
                _seciliId = m.Id;
                _txtAd.Text = m.AdSoyad;
                _txtTel.Text = m.Telefon;
                _txtEmail.Text = m.Email ?? "";
            }
        };

        Controls.Add(_grid);
        Controls.Add(ust);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            _grid.DataSource = await _service.ListeleAsync(_txtAra.Text);
        });
    }

    private async Task KaydetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_seciliId is null)
            {
                await _service.EkleAsync(new Musteri
                {
                    AdSoyad = _txtAd.Text.Trim(),
                    Telefon = _txtTel.Text.Trim(),
                    Email = string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim()
                });
            }
            else
            {
                var m = await _service.GetirAsync(_seciliId.Value)
                        ?? throw new InvalidOperationException("Müşteri bulunamadı.");
                m.AdSoyad = _txtAd.Text.Trim();
                m.Telefon = _txtTel.Text.Trim();
                m.Email = string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim();
                await _service.GuncelleAsync(m);
            }

            _seciliId = null;
            _txtAd.Clear();
            _txtTel.Clear();
            _txtEmail.Clear();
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
