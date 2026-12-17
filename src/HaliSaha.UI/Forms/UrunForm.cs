using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>A7 — Ürün &amp; Stok: kategori filtreleri + tablo + ekle/güncelle paneli.</summary>
public class UrunForm : XtraForm
{
    private readonly IUrunService _service;
    private readonly GridControl _grid;
    private readonly GridView _view;

    private readonly TextEdit _txtAd = new();
    private readonly ComboBoxEdit _cmbKategori = new();
    private readonly SpinEdit _numFiyat = new();
    private readonly SpinEdit _numStok = new();
    private readonly SpinEdit _numKritik = new();
    private readonly SimpleButton _btnKaydet = new() { Text = "Ürünü Kaydet" };

    private readonly List<SimpleButton> _filtreler = new();
    private string _aktifFiltre = "Tümü";
    private int? _seciliId;
    private List<Urun> _urunler = new();

    public UrunForm(IUrunService service)
    {
        _service = service;
        Text = "Ürün & Stok";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);

        _numFiyat.Properties.MinValue = 0;
        _numFiyat.Properties.MaxValue = 100000;
        _numFiyat.Properties.IsFloatValue = true;
        _numFiyat.Properties.EditMask = "n2";
        _numStok.Properties.MinValue = 0;
        _numStok.Properties.MaxValue = 100000;
        _numKritik.Properties.MinValue = 0;
        _numKritik.Properties.MaxValue = 100000;
        _cmbKategori.Properties.Items.AddRange(new[] { "İçecek", "Kiralama", "Ekipman" });
        _cmbKategori.SelectedIndex = 0;
        NightPitchTheme.StyleAccentButton(_btnKaydet);
        _btnKaydet.Dock = DockStyle.Bottom;
        _btnKaydet.Height = 48;

        BuildUi();
        _view.FocusedRowChanged += (_, _) => FormuDoldur();
        _view.RowCellStyle += View_RowCellStyle;
        _btnKaydet.Click += async (_, _) => await KaydetAsync();
        Load += async (_, _) => await YukleAsync();
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var title = new Label
        {
            Text = "Ürün & Stok Yönetimi",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(24, 16)
        };
        var sub = new Label
        {
            Text = "Büfe içecekleri, top/yelek kiralama ve ekipman stoklarını takip edin.",
            Font = NightPitchTheme.FontBody(9.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            Location = new Point(24, 46)
        };

        var chips = new FlowLayoutPanel
        {
            Location = new Point(520, 20),
            Size = new Size(560, 50),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlowDirection = FlowDirection.RightToLeft
        };
        foreach (var ad in new[] { "Ekipman", "Kiralama", "İçecek", "Tümü" })
        {
            var b = new SimpleButton { Text = ad, Width = 100, Height = 40, Tag = ad };
            StyleFiltre(b, ad == "Tümü");
            b.Click += (_, _) =>
            {
                _aktifFiltre = (string)b.Tag!;
                foreach (var f in _filtreler) StyleFiltre(f, (string)f.Tag! == _aktifFiltre);
                UygulaFiltre();
            };
            _filtreler.Add(b);
            chips.Controls.Add(b);
        }

        var body = new TableLayoutPanel
        {
            Location = new Point(24, 90),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

        var tableCard = NightPitchTheme.CreateCardPanel();
        tableCard.Dock = DockStyle.Fill;
        tableCard.Padding = new Padding(0);
        _grid.Dock = DockStyle.Fill;
        tableCard.Controls.Add(_grid);

        var formCard = NightPitchTheme.CreateCardPanel();
        formCard.Dock = DockStyle.Fill;
        formCard.Padding = new Padding(16);
        var formTitle = new Label
        {
            Text = "Ürün Ekle / Güncelle",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            Dock = DockStyle.Top,
            Height = 40
        };

        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(0, 8, 0, 8)
        };
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        fields.Controls.Add(Field("Ürün Adı", _txtAd), 0, 0);
        fields.Controls.Add(Field("Kategori", _cmbKategori), 0, 1);

        var fiyatStok = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        fiyatStok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        fiyatStok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        fiyatStok.Controls.Add(Field("Fiyat (₺)", _numFiyat), 0, 0);
        fiyatStok.Controls.Add(Field("Mevcut Stok", _numStok), 1, 0);
        fields.Controls.Add(fiyatStok, 0, 2);
        fields.Controls.Add(Field("Kritik Stok Seviyesi", _numKritik), 0, 3);

        var yeniBtn = new SimpleButton { Text = "Yeni Ürün", Height = 36 };
        NightPitchTheme.StyleGhostButton(yeniBtn);
        yeniBtn.Appearance.ForeColor = NightPitchTheme.OnCard;
        yeniBtn.Appearance.BackColor = NightPitchTheme.SurfaceCardSubtle;
        yeniBtn.Click += (_, _) => FormuTemizle();
        fields.Controls.Add(yeniBtn, 0, 4);

        formCard.Controls.Add(fields);
        formCard.Controls.Add(_btnKaydet);
        formCard.Controls.Add(formTitle);

        body.Controls.Add(tableCard, 0, 0);
        body.Controls.Add(formCard, 1, 0);

        root.Controls.Add(body);
        root.Controls.Add(chips);
        root.Controls.Add(sub);
        root.Controls.Add(title);
        Controls.Add(root);

        root.Resize += (_, _) =>
        {
            body.Width = root.ClientSize.Width - 48;
            body.Height = Math.Max(300, root.ClientSize.Height - 110);
            chips.Left = Math.Max(400, root.ClientSize.Width - 560);
        };
    }

    private static Control Field(string label, Control editor)
    {
        var p = new Panel { Dock = DockStyle.Fill };
        var lbl = new Label
        {
            Text = label,
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(0, 0)
        };
        editor.Dock = DockStyle.Bottom;
        editor.Height = 36;
        p.Controls.Add(editor);
        p.Controls.Add(lbl);
        return p;
    }

    private void StyleFiltre(SimpleButton b, bool aktif)
    {
        if (aktif)
        {
            NightPitchTheme.StylePrimaryButton(b);
            b.Appearance.ForeColor = NightPitchTheme.OnAccent;
        }
        else
        {
            NightPitchTheme.StyleGhostButton(b);
        }
    }

    private void View_RowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.RowHandle < 0) return;
        var durum = _view.GetRowCellValue(e.RowHandle, "Durum")?.ToString();
        if (durum == "Kritik Stok")
        {
            e.Appearance.BackColor = Color.FromArgb(0xFF, 0xEE, 0xDE);
            e.Appearance.ForeColor = Color.FromArgb(0x47, 0x2A, 0x00);
        }
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            _urunler = await _service.ListeleAsync(false);
            UygulaFiltre();
        });
    }

    private void UygulaFiltre()
    {
        IEnumerable<Urun> q = _urunler;
        if (_aktifFiltre != "Tümü")
            q = q.Where(u => string.Equals(u.Kategori, _aktifFiltre, StringComparison.OrdinalIgnoreCase));

        DxGrid.Bind(_grid, q.Select(u => new
        {
            u.Id,
            UrunAdi = u.Ad,
            Kategori = u.Kategori ?? "-",
            Fiyat = $"{u.BirimFiyat:N0} ₺",
            Stok = u.StokAdedi,
            KritikSeviye = u.KritikStok,
            Durum = u.StokAdedi <= u.KritikStok ? "Kritik Stok" : "Yeterli"
        }).ToList());
    }

    private void FormuDoldur()
    {
        var idObj = DxGrid.SeciliDeger(_view, "Id");
        if (idObj is not int id) return;
        var u = _urunler.FirstOrDefault(x => x.Id == id);
        if (u is null) return;

        _seciliId = u.Id;
        _txtAd.Text = u.Ad;
        _cmbKategori.Text = u.Kategori ?? "İçecek";
        _numFiyat.Value = u.BirimFiyat;
        _numStok.Value = u.StokAdedi;
        _numKritik.Value = u.KritikStok;
    }

    private void FormuTemizle()
    {
        _seciliId = null;
        _txtAd.Text = "";
        _cmbKategori.SelectedIndex = 0;
        _numFiyat.Value = 0;
        _numStok.Value = 0;
        _numKritik.Value = 5;
        _txtAd.Focus();
    }

    private async Task KaydetAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(_txtAd.Text))
                throw new InvalidOperationException("Ürün adı gerekli.");

            if (_seciliId is null)
            {
                await _service.EkleAsync(new Urun
                {
                    Ad = _txtAd.Text.Trim(),
                    Kategori = _cmbKategori.Text.Trim(),
                    BirimFiyat = _numFiyat.Value,
                    StokAdedi = (int)_numStok.Value,
                    KritikStok = (int)_numKritik.Value
                });
            }
            else
            {
                var u = await _service.GetirAsync(_seciliId.Value)
                    ?? throw new InvalidOperationException("Ürün yok.");
                u.Ad = _txtAd.Text.Trim();
                u.Kategori = _cmbKategori.Text.Trim();
                u.BirimFiyat = _numFiyat.Value;
                u.StokAdedi = (int)_numStok.Value;
                u.KritikStok = (int)_numKritik.Value;
                await _service.GuncelleAsync(u);
            }

            FormuTemizle();
            await YukleAsync();
            XtraMessageBox.Show("Ürün kaydedildi.", "Ürün & Stok");
        });
    }
}
