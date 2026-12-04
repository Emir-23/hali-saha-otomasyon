using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;

namespace HaliSaha.UI.Forms;

public class AnalizForm : Form
{
    private readonly IAnalizService _analizService;
    private readonly DateTimePicker _dtBas = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = DateTime.Today.AddDays(-7) };
    private readonly DateTimePicker _dtBit = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = DateTime.Today };
    private readonly TextBox _txtSoru = new() { Width = 420, PlaceholderText = "Örn: Bu hafta hangi saatlere kampanya yapayım?" };
    private readonly TextBox _txtSonuc = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Font = new Font("Consolas", 10f) };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Bottom, Height = 180, ReadOnly = true, AutoGenerateColumns = true };

    public AnalizForm(IAnalizService analizService)
    {
        _analizService = analizService;
        Text = "AI Doluluk & Gelir Analizi (Gemini)";
        Width = 1000;
        Height = 700;

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(8) };
        var btnGunluk = new Button { Text = "Bugün Boş Saatler", Width = 140 };
        var btnAi = new Button { Text = "Gemini ile Analiz Et", Width = 150 };
        btnGunluk.Click += async (_, _) => await GunlukAsync();
        btnAi.Click += async (_, _) => await AiAnalizAsync();

        ust.Controls.AddRange([
            new Label { Text = "Başlangıç", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _dtBas,
            new Label { Text = "Bitiş", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, _dtBit,
            _txtSoru, btnGunluk, btnAi
        ]);

        Controls.Add(_txtSonuc);
        Controls.Add(_grid);
        Controls.Add(ust);
    }

    private async Task GunlukAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var liste = await _analizService.TumSahalarGunlukAsync(DateTime.Today);
            _grid.DataSource = liste.Select(x => new
            {
                x.SahaAdi,
                Tarih = x.Tarih.ToString("dd.MM.yyyy"),
                x.ToplamSlot,
                x.DoluSlot,
                x.BosSlot,
                Doluluk = $"%{x.DolulukYuzdesi}",
                BosSaatler = string.Join(", ", x.BosSaatler)
            }).ToList();

            _txtSonuc.Text = string.Join(Environment.NewLine + Environment.NewLine,
                liste.Select(x =>
                    $"{x.SahaAdi} — Doluluk %{x.DolulukYuzdesi}\r\nBoş: {(x.BosSaatler.Count == 0 ? "yok" : string.Join(", ", x.BosSaatler))}"));
        });
    }

    private async Task AiAnalizAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var sonuc = await _analizService.GeminiIleAnalizAsync(_dtBas.Value.Date, _dtBit.Value.Date, _txtSoru.Text);
            _txtSonuc.Text = sonuc.Baslik + Environment.NewLine + new string('=', 40) + Environment.NewLine + sonuc.AnalizMetni;

            if (sonuc.HamVeri is not null)
            {
                _grid.DataSource = sonuc.HamVeri.SahaOzetleri.Select(x => new
                {
                    x.SahaAdi,
                    Doluluk = $"%{x.DolulukYuzdesi}",
                    x.DoluSlot,
                    x.BosSlot,
                    x.ToplamSlot
                }).ToList();
            }
        }, this);
    }
}
