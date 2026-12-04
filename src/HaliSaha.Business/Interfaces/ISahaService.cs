using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface ISahaService
{
    Task<List<Saha>> ListeleAsync(bool sadeceAktif = true);
    Task<Saha?> GetirAsync(int id);
    Task<Saha> EkleAsync(Saha saha);
    Task GuncelleAsync(Saha saha);
    Task PasifYapAsync(int id);
}
