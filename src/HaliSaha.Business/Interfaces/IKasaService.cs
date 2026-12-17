using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.Business.Interfaces;

public interface IKasaService
{
    Task<List<Odeme>> ListeleAsync(DateTime? baslangic = null, DateTime? bitis = null);
    Task<Odeme> RezervasyonOdemesiAlAsync(int rezervasyonId, decimal tutar, OdemeTipi tip, int? kullaniciId, string? aciklama = null);
    Task<Odeme> ManuelHareketKaydetAsync(decimal tutar, OdemeTipi tip, string aciklama, int? kullaniciId, bool kasaCikisi = false);
    Task<KasaOzeti> GunlukOzetAsync(DateTime tarih);
}

public class KasaOzeti
{
    public DateTime Tarih { get; set; }
    public decimal ToplamTahsilat { get; set; }
    public decimal Nakit { get; set; }
    public decimal Kart { get; set; }
    public decimal Havale { get; set; }
    public int IslemAdedi { get; set; }
    public decimal RezervasyonGeliri { get; set; }
    public decimal UrunSatisGeliri { get; set; }
}
