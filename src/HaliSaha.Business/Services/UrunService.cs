using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class UrunService : IUrunService
{
    private readonly HaliSahaDbContext _db;

    public UrunService(HaliSahaDbContext db) => _db = db;

    public Task<List<Urun>> ListeleAsync(bool sadeceAktif = true) =>
        _db.Urunler
            .Where(x => !sadeceAktif || x.Aktif)
            .OrderBy(x => x.Ad)
            .ToListAsync();

    public Task<Urun?> GetirAsync(int id) =>
        _db.Urunler.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Urun> EkleAsync(Urun urun)
    {
        Validate(urun);
        _db.Urunler.Add(urun);
        await _db.SaveChangesAsync();
        return urun;
    }

    public async Task GuncelleAsync(Urun urun)
    {
        Validate(urun);
        _db.Urunler.Update(urun);
        await _db.SaveChangesAsync();
    }

    public async Task PasifYapAsync(int id)
    {
        var urun = await GetirAsync(id) ?? throw new BusinessException("Ürün bulunamadı.");
        urun.Aktif = false;
        await _db.SaveChangesAsync();
    }

    public Task<List<Urun>> KritikStokListeleAsync() =>
        _db.Urunler
            .Where(x => x.Aktif && x.StokAdedi <= x.KritikStok)
            .OrderBy(x => x.StokAdedi)
            .ToListAsync();

    private static void Validate(Urun urun)
    {
        if (string.IsNullOrWhiteSpace(urun.Ad))
            throw new BusinessException("Ürün adı zorunludur.");
        if (urun.BirimFiyat < 0)
            throw new BusinessException("Birim fiyat negatif olamaz.");
        if (urun.StokAdedi < 0)
            throw new BusinessException("Stok negatif olamaz.");
    }
}
