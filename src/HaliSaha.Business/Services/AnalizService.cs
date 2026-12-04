using System.Text;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.Data.Context;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class AnalizService : IAnalizService
{
    private readonly HaliSahaDbContext _db;
    private readonly IGeminiAiService _gemini;

    public AnalizService(HaliSahaDbContext db, IGeminiAiService gemini)
    {
        _db = db;
        _gemini = gemini;
    }

    public async Task<SahaDolulukOzeti> GunlukDolulukAsync(int sahaId, DateTime tarih)
    {
        var saha = await _db.Sahalar.FirstAsync(x => x.Id == sahaId);
        var rezervasyonlar = await _db.Rezervasyonlar
            .Include(x => x.Musteri)
            .Where(x => x.SahaId == sahaId &&
                        x.Tarih.Date == tarih.Date &&
                        x.Durum != RezervasyonDurumu.Iptal)
            .ToListAsync();

        var ozet = new SahaDolulukOzeti
        {
            SahaId = saha.Id,
            SahaAdi = saha.Ad,
            Tarih = tarih.Date
        };

        for (var saat = saha.AcilisSaati; saat < saha.KapanisSaati; saat = saat.Add(TimeSpan.FromHours(1)))
        {
            var bitis = saat.Add(TimeSpan.FromHours(1));
            if (bitis > saha.KapanisSaati) bitis = saha.KapanisSaati;

            var bulunan = rezervasyonlar.FirstOrDefault(r =>
                saat < r.BitisSaati && bitis > r.BaslangicSaati);

            var slot = new SaatSlotu
            {
                Baslangic = saat,
                Bitis = bitis,
                Dolu = bulunan is not null,
                MusteriAdi = bulunan?.Musteri?.AdSoyad
            };

            ozet.Slotlar.Add(slot);
            ozet.ToplamSlot++;
            if (slot.Dolu) ozet.DoluSlot++;
            else
            {
                ozet.BosSlot++;
                ozet.BosSaatler.Add($"{saat:hh\\:mm}-{bitis:hh\\:mm}");
            }
        }

        return ozet;
    }

    public async Task<List<SahaDolulukOzeti>> TumSahalarGunlukAsync(DateTime tarih)
    {
        var sahalar = await _db.Sahalar.Where(x => x.Aktif).OrderBy(x => x.Ad).ToListAsync();
        var liste = new List<SahaDolulukOzeti>();
        foreach (var saha in sahalar)
            liste.Add(await GunlukDolulukAsync(saha.Id, tarih));
        return liste;
    }

    public async Task<DonemAnalizOzeti> DonemOzetiAsync(DateTime baslangic, DateTime bitis)
    {
        baslangic = baslangic.Date;
        bitis = bitis.Date;

        var rezervasyonlar = await _db.Rezervasyonlar
            .Include(x => x.Saha)
            .Where(x => x.Tarih.Date >= baslangic && x.Tarih.Date <= bitis)
            .ToListAsync();

        var satislar = await _db.Satislar
            .Include(x => x.Detaylar).ThenInclude(d => d.Urun)
            .Where(x => x.SatisTarihi.Date >= baslangic && x.SatisTarihi.Date <= bitis)
            .ToListAsync();

        var aktifRez = rezervasyonlar.Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();

        var ozet = new DonemAnalizOzeti
        {
            Baslangic = baslangic,
            Bitis = bitis,
            ToplamRezervasyon = aktifRez.Count,
            IptalSayisi = rezervasyonlar.Count(x => x.Durum == RezervasyonDurumu.Iptal),
            RezervasyonGeliri = aktifRez.Sum(x => x.Tutar),
            UrunSatisGeliri = satislar.Sum(x => x.ToplamTutar)
        };

        var gunSayisi = Math.Max(1, (bitis - baslangic).Days + 1);
        var ornekTarih = baslangic;
        // Dönem boyunca her saha için ortalama doluluk (örnek: her gün toplanır)
        var sahaIds = await _db.Sahalar.Where(x => x.Aktif).Select(x => x.Id).ToListAsync();
        foreach (var sahaId in sahaIds)
        {
            var gunlukler = new List<SahaDolulukOzeti>();
            for (var i = 0; i < gunSayisi && i < 14; i++) // performans: max 14 gün detay
                gunlukler.Add(await GunlukDolulukAsync(sahaId, ornekTarih.AddDays(i)));

            var temsil = gunlukler.First();
            temsil.ToplamSlot = gunlukler.Sum(x => x.ToplamSlot);
            temsil.DoluSlot = gunlukler.Sum(x => x.DoluSlot);
            temsil.BosSlot = gunlukler.Sum(x => x.BosSlot);
            temsil.BosSaatler = gunlukler
                .SelectMany(x => x.BosSaatler.Select(s => $"{x.Tarih:dd.MM} {s}"))
                .Take(20)
                .ToList();
            ozet.SahaOzetleri.Add(temsil);
        }

        var saatGrup = aktifRez
            .GroupBy(x => x.BaslangicSaati.Hours)
            .Select(g => new { Saat = g.Key, Adet = g.Count() })
            .OrderByDescending(x => x.Adet)
            .ToList();

        ozet.EnDoluSaatler = saatGrup.Take(3).Select(x => $"{x.Saat:00}:00 ({x.Adet} rezervasyon)").ToList();
        ozet.EnBosSaatler = saatGrup.OrderBy(x => x.Adet).Take(3)
            .Select(x => $"{x.Saat:00}:00 ({x.Adet} rezervasyon)").ToList();

        ozet.CokSatanUrunler = satislar
            .SelectMany(x => x.Detaylar)
            .GroupBy(x => x.Urun.Ad)
            .Select(g => new UrunSatisOzeti
            {
                UrunAdi = g.Key,
                Adet = g.Sum(x => x.Adet),
                Ciro = g.Sum(x => x.Adet * x.BirimFiyat)
            })
            .OrderByDescending(x => x.Adet)
            .Take(5)
            .ToList();

        ozet.KritikStokUrunleri = await _db.Urunler
            .Where(x => x.Aktif && x.StokAdedi <= x.KritikStok)
            .Select(x => $"{x.Ad} (stok: {x.StokAdedi})")
            .ToListAsync();

        return ozet;
    }

    public async Task<AiAnalizSonucu> GeminiIleAnalizAsync(DateTime baslangic, DateTime bitis, string? ekstraSoru = null)
    {
        var ham = await DonemOzetiAsync(baslangic, bitis);
        var veriMetni = OzetiMetneCevir(ham);

        var sistem = """
            Sen bir halı saha işletmesi analistisin. Sana yapılandırılmış işletme verisi verilecek.
            Görevlerin:
            1) Boş saatleri ve düşük doluluklu sahaları net şekilde işaretle
            2) Kampanya / fiyat / saat önerileri ver
            3) Ürün satış ve stok risklerini yorumla
            4) Kısa, uygulanabilir, Türkçe madde madde yaz
            Uydurma sayı üretme; yalnızca verilen veriye dayan.
            """;

        var kullanici = new StringBuilder();
        kullanici.AppendLine("Aşağıdaki dönem verisini analiz et:");
        kullanici.AppendLine(veriMetni);
        if (!string.IsNullOrWhiteSpace(ekstraSoru))
        {
            kullanici.AppendLine();
            kullanici.AppendLine("Ek soru / odak:");
            kullanici.AppendLine(ekstraSoru);
        }

        string aiMetin;
        if (_gemini.YapilandirilmisMi)
        {
            aiMetin = await _gemini.AnalizUretAsync(sistem, kullanici.ToString());
        }
        else
        {
            aiMetin = YerelYedekAnaliz(ham);
        }

        return new AiAnalizSonucu
        {
            Baslik = $"{baslangic:dd.MM.yyyy} – {bitis:dd.MM.yyyy} İşletme Analizi",
            AnalizMetni = aiMetin,
            Oneriler = OneriCikar(aiMetin),
            HamVeri = ham
        };
    }

    private static string OzetiMetneCevir(DonemAnalizOzeti o)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Dönem: {o.Baslangic:dd.MM.yyyy} - {o.Bitis:dd.MM.yyyy}");
        sb.AppendLine($"Toplam rezervasyon: {o.ToplamRezervasyon}, İptal: {o.IptalSayisi}");
        sb.AppendLine($"Rezervasyon geliri: {o.RezervasyonGeliri:C}, Ürün satışı: {o.UrunSatisGeliri:C}, Toplam: {o.ToplamGelir:C}");
        sb.AppendLine("Saha dolulukları:");
        foreach (var s in o.SahaOzetleri)
        {
            sb.AppendLine($"- {s.SahaAdi}: %{s.DolulukYuzdesi} dolu ({s.DoluSlot}/{s.ToplamSlot}), boş örnekleri: {string.Join(", ", s.BosSaatler.Take(8))}");
        }

        sb.AppendLine("En dolu saatler: " + string.Join(", ", o.EnDoluSaatler));
        sb.AppendLine("En boş / düşük saatler: " + string.Join(", ", o.EnBosSaatler));
        sb.AppendLine("Çok satan ürünler:");
        foreach (var u in o.CokSatanUrunler)
            sb.AppendLine($"- {u.UrunAdi}: {u.Adet} adet, {u.Ciro:C}");
        sb.AppendLine("Kritik stok: " + (o.KritikStokUrunleri.Count == 0 ? "yok" : string.Join(", ", o.KritikStokUrunleri)));
        return sb.ToString();
    }

    private static string YerelYedekAnaliz(DonemAnalizOzeti o)
    {
        var sb = new StringBuilder();
        sb.AppendLine("(Gemini API anahtarı yok — yerel kural tabanlı analiz)");
        sb.AppendLine();
        sb.AppendLine($"Dönem cirosu: {o.ToplamGelir:C2} (saha: {o.RezervasyonGeliri:C2}, ürün: {o.UrunSatisGeliri:C2}).");
        foreach (var s in o.SahaOzetleri.OrderBy(x => x.DolulukYuzdesi))
        {
            sb.AppendLine($"• {s.SahaAdi} doluluk %{s.DolulukYuzdesi}. Boş slot sayısı: {s.BosSlot}.");
            if (s.DolulukYuzdesi < 40)
                sb.AppendLine($"  → Düşük doluluk: öğleden önce veya hafta içi için indirim/kampanya düşünülebilir.");
        }

        if (o.EnBosSaatler.Count > 0)
            sb.AppendLine("Düşük talep saatleri: " + string.Join(", ", o.EnBosSaatler));
        if (o.KritikStokUrunleri.Count > 0)
            sb.AppendLine("Stok uyarısı: " + string.Join(", ", o.KritikStokUrunleri));
        else
            sb.AppendLine("Kritik stok ürünü yok.");

        return sb.ToString();
    }

    private static List<string> OneriCikar(string metin)
    {
        return metin.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.StartsWith("-") || x.StartsWith("•") || x.StartsWith("*") || x.Contains('→'))
            .Select(x => x.TrimStart('-', '•', '*', ' ').Trim())
            .Where(x => x.Length > 8)
            .Take(8)
            .ToList();
    }
}
