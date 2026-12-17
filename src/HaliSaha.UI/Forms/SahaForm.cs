using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

public class SahaForm : XtraForm
{
    private readonly ISahaService _service;
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly TextEdit _txtAd = new() { Width = 140 };
    private readonly SpinEdit _numUcret = new() { Width = 100 };
    private readonly TextEdit _txtAciklama = new() { Width = 200 };
    private int? _seciliId;

    public SahaForm(ISahaService service)
    {
        _service = service;
        Text = "Sahalar";
        Width = 900;
        Height = 520;
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);
        _numUcret.Properties.MinValue = 0;
        _numUcret.Properties.MaxValue = 100000;
        _numUcret.Properties.IsFloatValue = true;
        _numUcret.Properties.EditMask = "n2";

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(8) };
        var btnKaydet = new SimpleButton { Text = "Kaydet", Width = 90 };
        var btnPasif = new SimpleButton { Text = "Pasif Yap", Width = 90 };
        var btnYenile = new SimpleButton { Text = "Yenile", Width = 90 };
        btnKaydet.Click += async (_, _) => await KaydetAsync();
        btnPasif.Click += async (_, _) => await PasifAsync();
        btnYenile.Click += async (_, _) => await YukleAsync();

        ust.Controls.AddRange([
            new LabelControl { Text = "Ad", Padding = new Padding(0, 8, 0, 0) }, _txtAd,
            new LabelControl { Text = "Saatlik Ücret", Padding = new Padding(0, 8, 0, 0) }, _numUcret,
            new LabelControl { Text = "Açıklama", Padding = new Padding(0, 8, 0, 0) }, _txtAciklama,
            btnKaydet, btnPasif, btnYenile
        ]);

        _view.FocusedRowChanged += (_, _) =>
        {
            var s = DxGrid.SeciliSatir<Saha>(_view);
            if (s is null) return;
            _seciliId = s.Id;
            _txtAd.Text = s.Ad;
            _numUcret.Value = s.SaatlikUcret;
            _txtAciklama.Text = s.Aciklama ?? "";
        };

        Controls.Add(_grid);
        Controls.Add(ust);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync() =>
        await UiHelpers.GuvenliCalistirAsync(async () =>
            DxGrid.Bind(_grid, await _service.ListeleAsync(false)));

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
