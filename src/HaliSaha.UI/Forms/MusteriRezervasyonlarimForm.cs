using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>C4 — Müşteri Rezervasyonlarım.</summary>
public class MusteriRezervasyonlarimForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly SimpleButton _btnYaklasan = new();
    private readonly SimpleButton _btnGecmis = new();
    private readonly SimpleButton _btnIptal = new();
    private string _filtre = "yaklasan";

    public MusteriRezervasyonlarimForm(IRezervasyonService rezervasyonService)
    {
        _rezervasyonService = rezervasyonService;
        Text = "Rezervasyonlarım";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);
        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);
        BuildUi();
        Load += async (_, _) => await YukleAsync();
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var header = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = NightPitchTheme.Surface };
        header.Controls.Add(new Label
        {
            Text = "Rezervasyonlarım",
            Font = NightPitchTheme.FontDisplay(20f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(0, 4)
        });
        header.Controls.Add(new Label
        {
            Text = "Yaklaşan maçlarınızı yönetin, ekstra ürün ekleyin veya geçmiş maç makbuzlarını görün",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(0, 42)
        });

        var filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 56,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        SetupFilter(_btnYaklasan, "Yaklaşan", "yaklasan", true);
        SetupFilter(_btnGecmis, "Geçmiş Maçlar", "gecmis", false);
        SetupFilter(_btnIptal, "İptal Edilenler", "iptal", false);
        filters.Controls.AddRange([_btnYaklasan, _btnGecmis, _btnIptal]);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            FlowDirection = FlowDirection.LeftToRight
        };
        var btnExtra = new SimpleButton { Text = "Ekstra Ekle", Size = new Size(130, 44), Margin = new Padding(0, 4, 8, 0) };
        NightPitchTheme.StylePrimaryButton(btnExtra);
        btnExtra.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("siparis");

        var btnIptalEt = new SimpleButton { Text = "İptal Et", Size = new Size(110, 44), Margin = new Padding(0, 4, 8, 0) };
        NightPitchTheme.StyleGhostButton(btnIptalEt);
        btnIptalEt.Appearance.ForeColor = NightPitchTheme.Danger;
        btnIptalEt.Click += async (_, _) => await IptalAsync();

        var btnTekrar = new SimpleButton { Text = "Tekrar Rezerve Et", Size = new Size(150, 44), Margin = new Padding(0, 4, 8, 0) };
        NightPitchTheme.StyleGhostButton(btnTekrar);
        btnTekrar.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezerve");

        actions.Controls.AddRange([btnExtra, btnIptalEt, btnTekrar]);

        _grid.Dock = DockStyle.Fill;
        root.Controls.Add(_grid);
        root.Controls.Add(actions);
        root.Controls.Add(filters);
        root.Controls.Add(header);
        Controls.Add(root);
    }

    private void SetupFilter(SimpleButton btn, string text, string key, bool aktif)
    {
        btn.Text = text;
        btn.Size = new Size(140, 44);
        btn.Margin = new Padding(0, 0, 8, 0);
        if (aktif) NightPitchTheme.StylePrimaryButton(btn);
        else NightPitchTheme.StyleGhostButton(btn);
        btn.Click += async (_, _) =>
        {
            _filtre = key;
            NightPitchTheme.StylePrimaryButton(_btnYaklasan);
            NightPitchTheme.StyleGhostButton(_btnGecmis);
            NightPitchTheme.StyleGhostButton(_btnIptal);
            if (key == "yaklasan") NightPitchTheme.StylePrimaryButton(_btnYaklasan);
            else if (key == "gecmis")
            {
                NightPitchTheme.StyleGhostButton(_btnYaklasan);
                NightPitchTheme.StylePrimaryButton(_btnGecmis);
            }
            else
            {
                NightPitchTheme.StyleGhostButton(_btnYaklasan);
                NightPitchTheme.StylePrimaryButton(_btnIptal);
            }
            await YukleAsync();
        };
    }

    private async Task YukleAsync()
    {
        var list = await _rezervasyonService.MusteriyeGoreListeleAsync(Oturum.AktifMusteri!.Id);
        var now = DateTime.Now;

        var filtered = _filtre switch
        {
            "iptal" => list.Where(x => x.Durum == RezervasyonDurumu.Iptal),
            "gecmis" => list.Where(x => x.Durum == RezervasyonDurumu.Tamamlandi
                                        || (x.Durum != RezervasyonDurumu.Iptal && x.BitisDateTime < now)),
            _ => list.Where(x => (x.Durum == RezervasyonDurumu.Onaylandi || x.Durum == RezervasyonDurumu.Beklemede)
                                 && x.BitisDateTime >= now)
        };

        _btnYaklasan.Text =
            $"Yaklaşan ({list.Count(x => (x.Durum == RezervasyonDurumu.Onaylandi || x.Durum == RezervasyonDurumu.Beklemede) && x.BitisDateTime >= now)})";

        _grid.DataSource = filtered.Select(x => new
        {
            x.Id,
            TarihSaat = $"{x.Tarih:dd MMM yyyy} • {x.BaslangicSaati:hh\\:mm} – {x.BitisSaati:hh\\:mm}",
            Saha = x.Saha?.Ad,
            Ekstra = x.Satislar?.SelectMany(s => s.Detaylar).Any() == true
                ? string.Join(", ", x.Satislar.SelectMany(s => s.Detaylar).Select(d => $"{d.Adet}x {d.Urun?.Ad}"))
                : "Henüz eklenmedi",
            Tutar = $"{x.Tutar:N0} ₺",
            Durum = DurumMetin(x.Durum)
        }).ToList();

        _view.Columns["Id"]!.Visible = false;
        if (_view.Columns["TarihSaat"] is { } c1) c1.Caption = "TARİH & SAAT";
        if (_view.Columns["Saha"] is { } c2) c2.Caption = "SAHA";
        if (_view.Columns["Ekstra"] is { } c3) c3.Caption = "EKSTRA SİPARİŞ";
        if (_view.Columns["Tutar"] is { } c4) { c4.Caption = "TUTAR"; c4.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far; }
        if (_view.Columns["Durum"] is { } c5) c5.Caption = "DURUM";
        _view.BestFitColumns();
    }

    private async Task IptalAsync()
    {
        if (_view.GetFocusedRowCellValue("Id") is not int id)
        {
            XtraMessageBox.Show("Satır seçiniz.", "İptal");
            return;
        }

        if (XtraMessageBox.Show("Bu rezervasyonu iptal etmek istiyor musunuz?", "İptal",
                MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;

        await _rezervasyonService.DurumGuncelleAsync(id, RezervasyonDurumu.Iptal);
        await YukleAsync();
    }

    private static string DurumMetin(RezervasyonDurumu d) => d switch
    {
        RezervasyonDurumu.Onaylandi => "Onaylandı",
        RezervasyonDurumu.Beklemede => "Beklemede",
        RezervasyonDurumu.Tamamlandi => "Tamamlandı",
        RezervasyonDurumu.Iptal => "İptal",
        _ => d.ToString()
    };
}
