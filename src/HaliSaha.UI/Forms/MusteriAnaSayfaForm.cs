using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>C2 — Müşteri Ana Sayfa.</summary>
public class MusteriAnaSayfaForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISahaService _sahaService;
    private readonly Panel _nextCard = new();
    private readonly FlowLayoutPanel _sahaHost = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        WrapContents = true,
        BackColor = NightPitchTheme.Surface
    };

    public MusteriAnaSayfaForm(IRezervasyonService rezervasyonService, ISahaService sahaService)
    {
        _rezervasyonService = rezervasyonService;
        _sahaService = sahaService;
        Text = "Ana Sayfa";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);
        BuildUi();
        Load += async (_, _) => await YukleAsync();
    }

    private void BuildUi()
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface, Padding = new Padding(24) };

        var hero = new Panel
        {
            Height = 220,
            Dock = DockStyle.Top,
            BackColor = NightPitchTheme.SurfacePanel,
            Padding = new Padding(28),
            Margin = new Padding(0, 0, 0, 16)
        };
        var m = Oturum.AktifMusteri;
        hero.Controls.Add(new Label
        {
            Text = $"{m?.TakimAdi ?? "Takım"} • Hoş Geldin {m?.AdSoyad?.Split(' ').FirstOrDefault()}",
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
            BackColor = NightPitchTheme.PrimaryContainer,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Location = new Point(28, 24)
        });
        hero.Controls.Add(new Label
        {
            Text = "Bu Akşam Saha Seni Bekliyor",
            Font = NightPitchTheme.FontDisplay(26f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Location = new Point(28, 60)
        });
        hero.Controls.Add(new Label
        {
            Text = "Boş saatleri gör, saniyeler içinde saha ayırt ve maç öncesi su ile yelek siparişini hazırla.",
            Font = NightPitchTheme.FontBody(10f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Size = new Size(520, 40),
            Location = new Point(28, 110)
        });
        var btnRezerve = new SimpleButton
        {
            Text = "＋  Hemen Saha Rezerve Et",
            Size = new Size(240, 48),
            Location = new Point(28, 158)
        };
        NightPitchTheme.StyleAccentButton(btnRezerve);
        btnRezerve.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezerve");
        hero.Controls.Add(btnRezerve);

        _nextCard.Dock = DockStyle.Top;
        _nextCard.Height = 160;
        _nextCard.BackColor = NightPitchTheme.SurfaceCard;
        _nextCard.Padding = new Padding(20);
        _nextCard.Margin = new Padding(0, 0, 0, 16);

        var sectionTitle = new Label
        {
            Text = "Tesis Sahaları & Bugünkü Müsaitlik",
            Font = NightPitchTheme.FontHeadline(14f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(0, 8, 0, 0)
        };

        var topRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 240,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = NightPitchTheme.Surface
        };
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        topRow.Controls.Add(hero, 0, 0);
        topRow.Controls.Add(_nextCard, 1, 0);

        root.Controls.Add(_sahaHost);
        root.Controls.Add(sectionTitle);
        root.Controls.Add(topRow);
        Controls.Add(root);
    }

    private async Task YukleAsync()
    {
        var musteriId = Oturum.AktifMusteri?.Id ?? 0;
        var rezervasyonlar = await _rezervasyonService.MusteriyeGoreListeleAsync(musteriId);
        var siradaki = rezervasyonlar
            .Where(x => (x.Durum == RezervasyonDurumu.Onaylandi || x.Durum == RezervasyonDurumu.Beklemede)
                        && x.BitisDateTime >= DateTime.Now)
            .OrderBy(x => x.BaslangicDateTime)
            .FirstOrDefault();

        _nextCard.Controls.Clear();
        if (siradaki is null)
        {
            _nextCard.Controls.Add(new Label
            {
                Text = "SIRADAKİ MAÇIN",
                Font = NightPitchTheme.FontLabel(8.5f),
                ForeColor = NightPitchTheme.OnCardMuted,
                AutoSize = true,
                Location = new Point(20, 16)
            });
            _nextCard.Controls.Add(new Label
            {
                Text = "Yaklaşan rezervasyon yok",
                Font = NightPitchTheme.FontHeadline(16f),
                ForeColor = NightPitchTheme.OnCard,
                AutoSize = true,
                Location = new Point(20, 48)
            });
            var btn = new SimpleButton { Text = "Saha Rezerve Et", Size = new Size(160, 40), Location = new Point(20, 100) };
            NightPitchTheme.StylePrimaryButton(btn);
            btn.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezerve");
            _nextCard.Controls.Add(btn);
        }
        else
        {
            var kalan = siradaki.Tutar - (siradaki.Odemeler?.Sum(o => o.Tutar) ?? 0);
            _nextCard.Controls.Add(new Label
            {
                Text = "SIRADAKİ MAÇIN",
                Font = NightPitchTheme.FontLabel(8.5f),
                ForeColor = NightPitchTheme.OnCardMuted,
                AutoSize = true,
                Location = new Point(20, 12)
            });
            var badge = new Label
            {
                Text = DurumMetin(siradaki.Durum),
                Font = NightPitchTheme.FontLabel(8.5f),
                BackColor = NightPitchTheme.SuccessContainer,
                ForeColor = Color.FromArgb(0x00, 0x39, 0x14),
                AutoSize = true,
                Padding = new Padding(6, 2, 6, 2),
                Location = new Point(_nextCard.Width - 100, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _nextCard.Controls.Add(badge);
            _nextCard.Controls.Add(new Label
            {
                Text = siradaki.Saha?.Ad ?? "Saha",
                Font = NightPitchTheme.FontHeadline(18f),
                ForeColor = NightPitchTheme.OnCard,
                AutoSize = true,
                Location = new Point(20, 40)
            });
            _nextCard.Controls.Add(new Label
            {
                Text = $"{(siradaki.Tarih.Date == DateTime.Today ? "Bugün" : siradaki.Tarih.ToString("dd MMM"))} • {siradaki.BaslangicSaati:hh\\:mm} – {siradaki.BitisSaati:hh\\:mm}",
                Font = NightPitchTheme.FontHeadline(13f),
                ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
                AutoSize = true,
                Location = new Point(20, 72)
            });
            _nextCard.Controls.Add(new Label
            {
                Text = kalan > 0
                    ? $"Kalan ödeme: {kalan:N0} ₺ (Tezgâhta veya online ödenebilir)"
                    : "Ödeme tamamlandı",
                Font = NightPitchTheme.FontBody(9f),
                ForeColor = NightPitchTheme.OnCardMuted,
                AutoSize = true,
                Location = new Point(20, 100)
            });
            var btnExtra = new SimpleButton { Text = "Ekstra Sipariş Ver", Size = new Size(140, 36), Location = new Point(20, 124) };
            NightPitchTheme.StylePrimaryButton(btnExtra);
            btnExtra.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("siparis");
            var btnDetay = new SimpleButton { Text = "Maç Detayı", Size = new Size(110, 36), Location = new Point(170, 124) };
            NightPitchTheme.StyleGhostButton(btnDetay);
            btnDetay.Appearance.ForeColor = NightPitchTheme.OnCard;
            btnDetay.Appearance.BackColor = NightPitchTheme.SurfaceCard;
            btnDetay.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezervasyonlarim");
            _nextCard.Controls.Add(btnExtra);
            _nextCard.Controls.Add(btnDetay);
        }

        var sahalar = await _sahaService.ListeleAsync();
        var bugun = await _rezervasyonService.ListeleAsync(DateTime.Today);
        _sahaHost.Controls.Clear();
        foreach (var s in sahalar)
        {
            var dolu = bugun
                .Where(r => r.SahaId == s.Id && r.Durum != RezervasyonDurumu.Iptal)
                .Select(r => r.BaslangicSaati)
                .ToHashSet();
            var sonrakiBos = Enumerable.Range(18, 7)
                .Select(h => new TimeSpan(h % 24, 0, 0))
                .FirstOrDefault(t => !dolu.Contains(t));

            var card = new Panel
            {
                Size = new Size(340, 140),
                BackColor = NightPitchTheme.SurfaceCard,
                Margin = new Padding(0, 8, 16, 8),
                Padding = new Padding(16)
            };
            card.Controls.Add(new Label
            {
                Text = s.Ad,
                Font = NightPitchTheme.FontHeadline(13f),
                ForeColor = NightPitchTheme.OnCard,
                AutoSize = true,
                Location = new Point(16, 12)
            });
            card.Controls.Add(new Label
            {
                Text = $"{s.SaatlikUcret:N0} ₺ / saat",
                Font = NightPitchTheme.FontLabel(11f),
                ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
                AutoSize = true,
                Location = new Point(200, 14)
            });
            card.Controls.Add(new Label
            {
                Text = string.IsNullOrWhiteSpace(s.Aciklama) ? "Halı saha" : s.Aciklama,
                Font = NightPitchTheme.FontBody(9f),
                ForeColor = NightPitchTheme.OnCardMuted,
                Size = new Size(300, 36),
                Location = new Point(16, 48)
            });
            card.Controls.Add(new Label
            {
                Text = sonrakiBos == default ? "Bugün dolu" : $"Sonraki Boş: {sonrakiBos:hh\\:mm}",
                Font = NightPitchTheme.FontLabel(9f),
                ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
                AutoSize = true,
                Location = new Point(16, 100)
            });
            var btn = new SimpleButton { Text = "Saatleri Gör", Size = new Size(110, 36), Location = new Point(210, 92) };
            NightPitchTheme.StylePrimaryButton(btn);
            btn.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezerve");
            card.Controls.Add(btn);
            _sahaHost.Controls.Add(card);
        }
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
