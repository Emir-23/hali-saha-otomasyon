using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.Business.Interfaces;

public interface ISatisService
{
    Task<List<Satis>> ListeleAsync(DateTime? baslangic = null, DateTime? bitis = null);
    Task<Satis> SatisYapAsync(int? musteriId, int? rezervasyonId, int? kullaniciId,
        List<(int UrunId, int Adet)> kalemler, OdemeTipi odemeTipi);
}
