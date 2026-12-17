using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>B5 / A — Müşteri hızlı kayıt + arama listesi.</summary>
public class MusteriForm : XtraForm
{
    private readonly IMusteriService _service;
    private readonly GridControl _grid;
    private readonly GridView _view;

    private readonly TextEdit _txtAd = new();
    private readonly TextEdit _txtTel = new();
    private readonly TextEdit _txtTakim = new();
    private readonly MemoEdit _txtNot = new();
    private readonly TextEdit _txtAra = new();
    private readonly SimpleButton _btnKaydet = new() { Text = "Müşteriyi Kaydet ve Rezervasyona Geç" };

    public MusteriForm(IMusteriService service)
    {
        _service = service;
        Text = "Müşteri Hızlı Kayıt";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);
        NightPitchTheme.StyleAccentButton(_btnKaydet);
        _btnKaydet.MinimumSize = new Size(200, 52);

        BuildUi();
        _btnKaydet.Click += async (_, _) => await KaydetAsync();
        _txtAra.EditValueChanged += async (_, _) => await YukleAsync();
        Load += async (_, _) => await YukleAsync();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(24),
            BackColor = NightPitchTheme.Surface
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

        var formCard = NightPitchTheme.CreateCardPanel();
        formCard.Dock = DockStyle.Fill;
        formCard.Padding = new Padding(16);
        formCard.Controls.Add(new Label
        {
            Text = "Yeni Müşteri Hızlı Kayıt",
            Font = NightPitchTheme.FontHeadline(14f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 32
        });
        formCard.Controls.Add(new Label
        {
            Text = "Telefonla arayan veya tezgâha gelen oyuncuyu anında kaydedin.",
            Font = NightPitchTheme.FontBody(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Top,
            Height = 28
        });

        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(0, 12, 0, 8)
        };
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        fields.Controls.Add(Labeled("Ad Soyad *", _txtAd), 0, 0);
        fields.Controls.Add(Labeled("Cep Telefonu *", _txtTel), 0, 1);
        fields.Controls.Add(Labeled("Takım Adı (Opsiyonel)", _txtTakim), 0, 2);
        _txtNot.Properties.NullValuePrompt = "Tercih ettiği saha, abonelik veya ekipman notu...";
        fields.Controls.Add(Labeled("Tezgâh Notu", _txtNot), 0, 3);

        _btnKaydet.Dock = DockStyle.Bottom;
        formCard.Controls.Add(fields);
        formCard.Controls.Add(_btnKaydet);

        var listCard = NightPitchTheme.CreateCardPanel();
        listCard.Dock = DockStyle.Fill;
        listCard.Margin = new Padding(12, 0, 0, 0);
        var head = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12) };
        head.Controls.Add(new Label
        {
            Text = "Kayıtlı Müşteri Ara",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Location = new Point(12, 16),
            AutoSize = true
        });
        _txtAra.Properties.NullValuePrompt = "İsim veya telefon ara...";
        _txtAra.Width = 220;
        _txtAra.Height = 36;
        _txtAra.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        head.Controls.Add(_txtAra);
        head.Resize += (_, _) => _txtAra.Location = new Point(head.Width - 240, 10);

        var btnRez = new SimpleButton { Text = "Rezervasyon Aç", Dock = DockStyle.Bottom, Height = 44 };
        NightPitchTheme.StylePrimaryButton(btnRez);
        btnRez.Click += (_, _) =>
        {
            Control? c = Parent;
            while (c is not null && c is not MainForm) c = c.Parent;
            if (c is MainForm main) main.Navigate("rezervasyon");
        };

        _grid.Dock = DockStyle.Fill;
        listCard.Controls.Add(_grid);
        listCard.Controls.Add(btnRez);
        listCard.Controls.Add(head);

        root.Controls.Add(formCard, 0, 0);
        root.Controls.Add(listCard, 1, 0);
        Controls.Add(root);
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
        if (editor is not MemoEdit) editor.Height = 40;
        p.Controls.Add(editor);
        return p;
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var liste = await _service.ListeleAsync(_txtAra.Text);
            DxGrid.Bind(_grid, liste.Select(m => new
            {
                m.Id,
                Musteri = m.AdSoyad,
                Telefon = m.Telefon,
                Takim = m.TakimAdi ?? "-",
                Not = m.Notlar ?? ""
            }).ToList());
        });
    }

    private async Task KaydetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            await _service.EkleAsync(new Musteri
            {
                AdSoyad = _txtAd.Text.Trim(),
                Telefon = _txtTel.Text.Trim(),
                TakimAdi = string.IsNullOrWhiteSpace(_txtTakim.Text) ? null : _txtTakim.Text.Trim(),
                Notlar = string.IsNullOrWhiteSpace(_txtNot.Text) ? null : _txtNot.Text.Trim()
            });

            _txtAd.Text = "";
            _txtTel.Text = "";
            _txtTakim.Text = "";
            _txtNot.Text = "";
            await YukleAsync();

            Control? c = Parent;
            while (c is not null && c is not MainForm) c = c.Parent;
            if (c is MainForm main)
            {
                XtraMessageBox.Show("Müşteri kaydedildi. Rezervasyon ekranına geçiliyor.", "Müşteri");
                main.Navigate("rezervasyon");
            }
            else
            {
                XtraMessageBox.Show("Müşteri kaydedildi.", "Müşteri");
            }
        });
    }
}
