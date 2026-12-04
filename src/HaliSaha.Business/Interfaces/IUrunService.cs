using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IUrunService
{
    Task<List<Urun>> ListeleAsync(bool sadeceAktif = true);
    Task<Urun?> GetirAsync(int id);
    Task<Urun> EkleAsync(Urun urun);
    Task GuncelleAsync(Urun urun);
    Task PasifYapAsync(int id);
    Task<List<Urun>> KritikStokListeleAsync();
}
