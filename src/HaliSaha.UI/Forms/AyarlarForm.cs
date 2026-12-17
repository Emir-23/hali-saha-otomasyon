using DevExpress.XtraEditors;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.Configuration;

namespace HaliSaha.UI.Forms;

/// <summary>A12 — Sistem Ayarları: işletme, Gemini, yedekleme.</summary>
public class AyarlarForm : XtraForm
{
    private readonly IConfiguration _configuration;
    private readonly TextEdit _txtTesis = new();
    private readonly TextEdit _txtAcilis = new();
    private readonly TextEdit _txtKapanis = new();
    private readonly ComboBoxEdit _cmbPara = new();
    private readonly TextEdit _txtApiMaske = new();
    private readonly LabelControl _lblGeminiDurum = new();
    private readonly LabelControl _lblYedek = new();
    private readonly SimpleButton _btnRahat = new() { Text = "Rahat" };
    private readonly SimpleButton _btnYogun = new() { Text = "Yoğun" };
    private string _yogunluk = "Rahat";
    private SistemAyarlari _ayar = new();

    public AyarlarForm(IConfiguration configuration)
    {
        _configuration = configuration;
        Text = "Sistem Ayarları";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        _cmbPara.Properties.Items.AddRange(new object[] { "TRY (₺)", "USD ($)", "EUR (€)" });
        _cmbPara.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _txtApiMaske.Properties.ReadOnly = true;
        _txtAcilis.Properties.Mask.EditMask = "90:00";
        _txtKapanis.Properties.Mask.EditMask = "90:00";

        BuildUi();
        Load += (_, _) => Yukle();
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var title = new Label
        {
            Text = "Sistem Ayarları",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 16)
        };
        var sub = new Label
        {
            Text = "Tesis genel ayarları, arayüz yoğunluğu, yedekleme ve Gemini AI anahtar durumu.",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 46)
        };

        var btnKaydet = new SimpleButton { Text = "Ayarları Kaydet", Size = new Size(160, 48), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        NightPitchTheme.StyleAccentButton(btnKaydet);
        btnKaydet.Click += (_, _) => Kaydet();

        var body = new TableLayoutPanel
        {
            Location = new Point(24, 90),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));

        // Sol: işletme
        var isletme = NightPitchTheme.CreateCardPanel();
        isletme.Dock = DockStyle.Fill;
        isletme.Padding = new Padding(16);
        var iTitle = new Label
        {
            Text = "İşletme & Çalışma Düzeni",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 40
        };

        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(0, 8, 0, 0) };
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        fields.Controls.Add(Labeled("İşletme / Tesis Adı", _txtTesis), 0, 0);

        var saatRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        for (var i = 0; i < 3; i++) saatRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        saatRow.Controls.Add(Labeled("Varsayılan Açılış", _txtAcilis), 0, 0);
        saatRow.Controls.Add(Labeled("Varsayılan Kapanış", _txtKapanis), 1, 0);
        saatRow.Controls.Add(Labeled("Para Birimi", _cmbPara), 2, 0);
        fields.Controls.Add(saatRow, 0, 1);

        var yogunPanel = new Panel { Dock = DockStyle.Fill };
        yogunPanel.Controls.Add(new Label
        {
            Text = "Arayüz Yoğunluğu",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnCard,
            Location = new Point(0, 4),
            AutoSize = true
        });
        yogunPanel.Controls.Add(new Label
        {
            Text = "Tezgâh kullanımı için büyük tıklama hedefleri (Rahat: 44px+)",
            Font = NightPitchTheme.FontBody(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Location = new Point(0, 28),
            AutoSize = true
        });
        _btnRahat.Size = new Size(80, 36);
        _btnYogun.Size = new Size(80, 36);
        _btnRahat.Location = new Point(320, 16);
        _btnYogun.Location = new Point(410, 16);
        _btnRahat.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnYogun.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnRahat.Click += (_, _) => YogunlukSec("Rahat");
        _btnYogun.Click += (_, _) => YogunlukSec("Yoğun");
        yogunPanel.Controls.Add(_btnRahat);
        yogunPanel.Controls.Add(_btnYogun);
        fields.Controls.Add(yogunPanel, 0, 2);

        isletme.Controls.Add(fields);
        isletme.Controls.Add(iTitle);

        // Sağ: Gemini + yedek
        var sag = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };

        var gemini = NightPitchTheme.CreateCardPanel();
        gemini.Dock = DockStyle.Top;
        gemini.Height = 220;
        gemini.Padding = new Padding(16);
        var gHead = new Panel { Dock = DockStyle.Top, Height = 40 };
        gHead.Controls.Add(new Label
        {
            Text = "Gemini AI Entegrasyonu",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Left,
            AutoSize = true
        });
        _lblGeminiDurum.Text = "—";
        _lblGeminiDurum.Appearance.Font = NightPitchTheme.FontLabel(8.5f);
        _lblGeminiDurum.Appearance.Options.UseFont = true;
        _lblGeminiDurum.Dock = DockStyle.Right;
        _lblGeminiDurum.Padding = new Padding(8, 4, 8, 4);
        gHead.Controls.Add(_lblGeminiDurum);

        var apiLbl = new Label
        {
            Text = "API Anahtarı (Maskeli)",
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            Dock = DockStyle.Top,
            Height = 22
        };
        _txtApiMaske.Dock = DockStyle.Top;
        _txtApiMaske.Height = 40;
        var btnApi = new SimpleButton { Text = "API Anahtarını Güncelle", Dock = DockStyle.Bottom, Height = 44 };
        NightPitchTheme.StyleGhostButton(btnApi);
        btnApi.Appearance.ForeColor = NightPitchTheme.OnCard;
        btnApi.Appearance.BackColor = NightPitchTheme.SurfaceCardSubtle;
        btnApi.Click += (_, _) => ApiGuncelle();
        gemini.Controls.Add(_txtApiMaske);
        gemini.Controls.Add(apiLbl);
        gemini.Controls.Add(btnApi);
        gemini.Controls.Add(gHead);

        var yedek = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        yedek.Appearance.BackColor = NightPitchTheme.SurfacePanel;
        yedek.Appearance.BorderColor = NightPitchTheme.OutlineDark;
        yedek.Appearance.Options.UseBackColor = true;
        yedek.Appearance.Options.UseBorderColor = true;
        yedek.LookAndFeel.UseDefaultLookAndFeel = false;
        yedek.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        yedek.Padding = new Padding(16);
        yedek.Controls.Add(new Label
        {
            Text = "Yedekleme Hatırlatıcısı",
            Font = NightPitchTheme.FontHeadline(11f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Top,
            Height = 32
        });
        _lblYedek.Text = "—";
        _lblYedek.Appearance.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblYedek.Appearance.Font = NightPitchTheme.FontBody(9.5f);
        _lblYedek.Appearance.Options.UseForeColor = true;
        _lblYedek.Appearance.Options.UseFont = true;
        _lblYedek.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblYedek.Dock = DockStyle.Fill;
        var btnYedek = new SimpleButton { Text = "Şimdi Yedek Al", Dock = DockStyle.Bottom, Height = 44 };
        NightPitchTheme.StyleGhostButton(btnYedek);
        btnYedek.Click += (_, _) => YedekAl();
        yedek.Controls.Add(_lblYedek);
        yedek.Controls.Add(btnYedek);

        sag.Controls.Add(yedek);
        sag.Controls.Add(gemini);

        body.Controls.Add(isletme, 0, 0);
        body.Controls.Add(sag, 1, 0);

        root.Controls.Add(body);
        root.Controls.Add(btnKaydet);
        root.Controls.Add(sub);
        root.Controls.Add(title);
        Controls.Add(root);

        root.Resize += (_, _) =>
        {
            body.Width = root.ClientSize.Width - 48;
            body.Height = Math.Max(320, root.ClientSize.Height - 110);
            btnKaydet.Location = new Point(root.ClientSize.Width - 190, 20);
        };
    }

    private static Control Labeled(string label, Control editor)
    {
        var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 8, 0) };
        p.Controls.Add(new Label
        {
            Text = label,
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(0, 0)
        });
        editor.Dock = DockStyle.Bottom;
        editor.Height = 36;
        p.Controls.Add(editor);
        return p;
    }

    private void Yukle()
    {
        _ayar = SistemAyarlariStore.Yukle();
        _txtTesis.Text = _ayar.TesisAdi;
        _txtAcilis.Text = _ayar.Acilis;
        _txtKapanis.Text = _ayar.Kapanis;
        _cmbPara.Text = _ayar.ParaBirimi;
        YogunlukSec(_ayar.Yogunluk);

        var key = SistemAyarlariStore.GeminiAnahtariOku(_configuration);
        _txtApiMaske.Text = SistemAyarlariStore.Maskele(key);
        var ok = !string.IsNullOrWhiteSpace(key);
        _lblGeminiDurum.Text = ok ? "Yapılandırıldı" : "Eksik";
        _lblGeminiDurum.Appearance.BackColor = ok ? NightPitchTheme.SuccessContainer : NightPitchTheme.WarningContainer;
        _lblGeminiDurum.Appearance.ForeColor = ok ? Color.FromArgb(0x00, 0x39, 0x14) : Color.FromArgb(0x47, 0x2A, 0x00);
        _lblGeminiDurum.Appearance.Options.UseBackColor = true;
        _lblGeminiDurum.Appearance.Options.UseForeColor = true;

        _lblYedek.Text = string.IsNullOrWhiteSpace(_ayar.SonYedekZamani)
            ? "Henüz yerel yedek kaydı yok. Kasa kapanışında ek yedek alınması önerilir."
            : $"Son yerel veritabanı yedeği: {_ayar.SonYedekZamani}. Kasa kapanışında ek yedek alınması önerilir.";
    }

    private void YogunlukSec(string deger)
    {
        _yogunluk = deger;
        if (deger == "Rahat")
        {
            NightPitchTheme.StylePrimaryButton(_btnRahat);
            NightPitchTheme.StyleGhostButton(_btnYogun);
            _btnYogun.Appearance.ForeColor = NightPitchTheme.OnCard;
        }
        else
        {
            NightPitchTheme.StylePrimaryButton(_btnYogun);
            NightPitchTheme.StyleGhostButton(_btnRahat);
            _btnRahat.Appearance.ForeColor = NightPitchTheme.OnCard;
        }
    }

    private void Kaydet()
    {
        _ayar.TesisAdi = _txtTesis.Text.Trim();
        _ayar.Acilis = _txtAcilis.Text.Trim();
        _ayar.Kapanis = _txtKapanis.Text.Trim();
        _ayar.ParaBirimi = _cmbPara.Text;
        _ayar.Yogunluk = _yogunluk;
        SistemAyarlariStore.Kaydet(_ayar);
        XtraMessageBox.Show("Ayarlar kaydedildi.", "Sistem Ayarları");
    }

    private void ApiGuncelle()
    {
        using var dlg = new XtraForm
        {
            Text = "Gemini API Anahtarı",
            Size = new Size(420, 160),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        var txt = new TextEdit { Location = new Point(16, 20), Width = 370 };
        var ok = new SimpleButton { Text = "Kaydet", Location = new Point(210, 70), Size = new Size(90, 36) };
        var iptal = new SimpleButton { Text = "İptal", Location = new Point(310, 70), Size = new Size(80, 36) };
        ok.Click += (_, _) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
        iptal.Click += (_, _) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
        dlg.Controls.AddRange([txt, ok, iptal]);
        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(txt.Text)) return;
        SistemAyarlariStore.GeminiAnahtariYaz(txt.Text);
        Yukle();
        XtraMessageBox.Show("API anahtarı kaydedildi. Uygulamayı yeniden başlatmanız önerilir.", "Gemini");
    }

    private void YedekAl()
    {
        var conn = _configuration.GetConnectionString("Default") ?? "halisaha";
        var path = SistemAyarlariStore.YedekAl(conn);
        Yukle();
        XtraMessageBox.Show($"Yedek kaydı oluşturuldu:\n{path}", "Yedekleme");
    }
}
