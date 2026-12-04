using System.Security.Cryptography;
using System.Text;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(HaliSahaDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (!await db.Kullanicilar.AnyAsync())
        {
            db.Kullanicilar.AddRange(
                new Kullanici
                {
                    KullaniciAdi = "admin",
                    AdSoyad = "Sistem Yöneticisi",
                    Rol = KullaniciRol.Admin,
                    SifreHash = HashPassword("admin123")
                },
                new Kullanici
                {
                    KullaniciAdi = "gorevli",
                    AdSoyad = "Saha Görevlisi",
                    Rol = KullaniciRol.Gorevli,
                    SifreHash = HashPassword("gorevli123")
                });
        }

        if (!await db.Sahalar.AnyAsync())
        {
            db.Sahalar.AddRange(
                new Saha { Ad = "Saha 1", Aciklama = "Kapalı halı saha", SaatlikUcret = 500 },
                new Saha { Ad = "Saha 2", Aciklama = "Açık alan", SaatlikUcret = 400 },
                new Saha { Ad = "Saha 3", Aciklama = "VIP saha", SaatlikUcret = 650 });
        }

        if (!await db.Urunler.AnyAsync())
        {
            db.Urunler.AddRange(
                new Urun { Ad = "Su 0.5L", Kategori = "İçecek", BirimFiyat = 15, StokAdedi = 100 },
                new Urun { Ad = "Kola 330ml", Kategori = "İçecek", BirimFiyat = 35, StokAdedi = 50 },
                new Urun { Ad = "Enerji İçeceği", Kategori = "İçecek", BirimFiyat = 55, StokAdedi = 30 },
                new Urun { Ad = "Top Kiralama", Kategori = "Kiralama", BirimFiyat = 50, StokAdedi = 20 },
                new Urun { Ad = "Yelek Kiralama", Kategori = "Kiralama", BirimFiyat = 30, StokAdedi = 40 },
                new Urun { Ad = "Çorap", Kategori = "Ekipman", BirimFiyat = 80, StokAdedi = 25 });
        }

        if (!await db.Musteriler.AnyAsync())
        {
            db.Musteriler.AddRange(
                new Musteri { AdSoyad = "Ahmet Yılmaz", Telefon = "05321112233", Email = "ahmet@mail.com" },
                new Musteri { AdSoyad = "Mehmet Demir", Telefon = "05324445566" },
                new Musteri { AdSoyad = "Can Öz", Telefon = "05327778899", Notlar = "Salı akşamları düzenli" });
        }

        await db.SaveChangesAsync();

        if (!await db.Rezervasyonlar.AnyAsync())
        {
            var saha1 = await db.Sahalar.FirstAsync(x => x.Ad == "Saha 1");
            var saha2 = await db.Sahalar.FirstAsync(x => x.Ad == "Saha 2");
            var musteri1 = await db.Musteriler.FirstAsync();
            var musteri2 = await db.Musteriler.Skip(1).FirstAsync();
            var bugun = DateTime.Today;

            db.Rezervasyonlar.AddRange(
                new Rezervasyon
                {
                    SahaId = saha1.Id,
                    MusteriId = musteri1.Id,
                    Tarih = bugun,
                    BaslangicSaati = new TimeSpan(18, 0, 0),
                    BitisSaati = new TimeSpan(19, 0, 0),
                    Durum = RezervasyonDurumu.Onaylandi,
                    Tutar = saha1.SaatlikUcret
                },
                new Rezervasyon
                {
                    SahaId = saha1.Id,
                    MusteriId = musteri2.Id,
                    Tarih = bugun,
                    BaslangicSaati = new TimeSpan(20, 0, 0),
                    BitisSaati = new TimeSpan(21, 0, 0),
                    Durum = RezervasyonDurumu.Onaylandi,
                    Tutar = saha1.SaatlikUcret
                },
                new Rezervasyon
                {
                    SahaId = saha2.Id,
                    MusteriId = musteri1.Id,
                    Tarih = bugun.AddDays(1),
                    BaslangicSaati = new TimeSpan(19, 0, 0),
                    BitisSaati = new TimeSpan(20, 0, 0),
                    Durum = RezervasyonDurumu.Onaylandi,
                    Tutar = saha2.SaatlikUcret
                });

            await db.SaveChangesAsync();
        }
    }

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }
}
