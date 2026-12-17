using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.Business.Interfaces;

public interface IRezervasyonService
{
    Task<List<Rezervasyon>> ListeleAsync(DateTime? tarih = null, int? sahaId = null);
    Task<List<Rezervasyon>> MusteriyeGoreListeleAsync(int musteriId);
    Task<Rezervasyon?> GetirAsync(int id);
    Task<Rezervasyon> OlusturAsync(Rezervasyon rezervasyon, bool yogunSaatFiyati = false);
    Task DurumGuncelleAsync(int id, RezervasyonDurumu durum);
    Task<bool> CakismaVarMiAsync(int sahaId, DateTime tarih, TimeSpan baslangic, TimeSpan bitis, int? haricId = null);
}
