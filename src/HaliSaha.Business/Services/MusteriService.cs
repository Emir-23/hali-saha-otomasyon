using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class MusteriService : IMusteriService
{
    private readonly HaliSahaDbContext _db;

    public MusteriService(HaliSahaDbContext db) => _db = db;

    public async Task<List<Musteri>> ListeleAsync(string? arama = null)
    {
        var q = _db.Musteriler.Where(x => x.Aktif);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            arama = arama.Trim();
            q = q.Where(x => x.AdSoyad.Contains(arama) || x.Telefon.Contains(arama));
        }

        return await q.OrderBy(x => x.AdSoyad).ToListAsync();
    }

    public Task<Musteri?> GetirAsync(int id) =>
        _db.Musteriler.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Musteri> EkleAsync(Musteri musteri)
    {
        Validate(musteri);
        _db.Musteriler.Add(musteri);
        await _db.SaveChangesAsync();
        return musteri;
    }

    public async Task GuncelleAsync(Musteri musteri)
    {
        Validate(musteri);
        _db.Musteriler.Update(musteri);
        await _db.SaveChangesAsync();
    }

    public async Task PasifYapAsync(int id)
    {
        var musteri = await GetirAsync(id) ?? throw new BusinessException("Müşteri bulunamadı.");
        musteri.Aktif = false;
        await _db.SaveChangesAsync();
    }

    private static void Validate(Musteri musteri)
    {
        if (string.IsNullOrWhiteSpace(musteri.AdSoyad))
            throw new BusinessException("Ad soyad zorunludur.");
        if (string.IsNullOrWhiteSpace(musteri.Telefon))
            throw new BusinessException("Telefon zorunludur.");
    }
}
