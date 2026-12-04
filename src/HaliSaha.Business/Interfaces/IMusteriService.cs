using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IMusteriService
{
    Task<List<Musteri>> ListeleAsync(string? arama = null);
    Task<Musteri?> GetirAsync(int id);
    Task<Musteri> EkleAsync(Musteri musteri);
    Task GuncelleAsync(Musteri musteri);
    Task PasifYapAsync(int id);
}
