using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Pricing;

/// <summary>
/// Çok biçimlilik: farklı fiyatlandırma stratejileri aynı arayüz üzerinden çalışır.
/// </summary>
public interface IFiyatlandirmaStratejisi
{
    string Ad { get; }
    decimal Hesapla(Saha saha, DateTime tarih, TimeSpan baslangic, TimeSpan bitis);
}

public class StandartFiyatlandirma : IFiyatlandirmaStratejisi
{
    public string Ad => "Standart";

    public decimal Hesapla(Saha saha, DateTime tarih, TimeSpan baslangic, TimeSpan bitis)
    {
        var saat = (decimal)(bitis - baslangic).TotalHours;
        if (saat <= 0) throw new ArgumentException("Bitiş saati başlangıçtan sonra olmalıdır.");
        return Math.Round(saha.SaatlikUcret * saat, 2);
    }
}

/// <summary>
/// Hafta sonu ve akşam saatlerinde ek ücret.
/// </summary>
public class YogunSaatFiyatlandirma : IFiyatlandirmaStratejisi
{
    public string Ad => "Yoğun Saat";

    public decimal Hesapla(Saha saha, DateTime tarih, TimeSpan baslangic, TimeSpan bitis)
    {
        var saat = (decimal)(bitis - baslangic).TotalHours;
        if (saat <= 0) throw new ArgumentException("Bitiş saati başlangıçtan sonra olmalıdır.");

        var carpan = 1.0m;
        if (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            carpan += 0.15m;
        if (baslangic.Hours >= 18)
            carpan += 0.10m;

        return Math.Round(saha.SaatlikUcret * saat * carpan, 2);
    }
}
