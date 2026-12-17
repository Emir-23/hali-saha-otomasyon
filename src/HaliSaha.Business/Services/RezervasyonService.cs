using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Pricing;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class RezervasyonService : IRezervasyonService
{
    private readonly HaliSahaDbContext _db;

    public RezervasyonService(HaliSahaDbContext db) => _db = db;

    public Task<List<Rezervasyon>> ListeleAsync(DateTime? tarih = null, int? sahaId = null)
    {
        var q = _db.Rezervasyonlar
            .Include(x => x.Saha)
            .Include(x => x.Musteri)
            .AsQueryable();

        if (tarih.HasValue)
            q = q.Where(x => x.Tarih.Date == tarih.Value.Date);
        if (sahaId.HasValue)
            q = q.Where(x => x.SahaId == sahaId.Value);

        return q.OrderBy(x => x.Tarih).ThenBy(x => x.BaslangicSaati).ToListAsync();
    }

    public Task<List<Rezervasyon>> MusteriyeGoreListeleAsync(int musteriId) =>
        _db.Rezervasyonlar
            .Include(x => x.Saha)
            .Include(x => x.Musteri)
            .Include(x => x.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Detaylar).ThenInclude(d => d.Urun)
            .Where(x => x.MusteriId == musteriId)
            .OrderByDescending(x => x.Tarih)
            .ThenByDescending(x => x.BaslangicSaati)
            .ToListAsync();

    public Task<Rezervasyon?> GetirAsync(int id) =>
        _db.Rezervasyonlar
            .Include(x => x.Saha)
            .Include(x => x.Musteri)
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Rezervasyon> OlusturAsync(Rezervasyon rezervasyon, bool yogunSaatFiyati = false)
    {
        if (rezervasyon.BitisSaati <= rezervasyon.BaslangicSaati)
            throw new BusinessException("Bitiş saati başlangıçtan sonra olmalıdır.");

        var saha = await _db.Sahalar.FirstOrDefaultAsync(x => x.Id == rezervasyon.SahaId && x.Aktif)
            ?? throw new BusinessException("Saha bulunamadı.");

        if (rezervasyon.BaslangicSaati < saha.AcilisSaati || rezervasyon.BitisSaati > saha.KapanisSaati)
            throw new BusinessException($"Saha çalışma saatleri: {saha.AcilisSaati:hh\\:mm} - {saha.KapanisSaati:hh\\:mm}");

        if (await CakismaVarMiAsync(rezervasyon.SahaId, rezervasyon.Tarih, rezervasyon.BaslangicSaati, rezervasyon.BitisSaati))
            throw new BusinessException("Seçilen saatte bu saha için çakışan rezervasyon var.");

        IFiyatlandirmaStratejisi strateji = yogunSaatFiyati
            ? new YogunSaatFiyatlandirma()
            : new StandartFiyatlandirma();

        rezervasyon.Tutar = strateji.Hesapla(saha, rezervasyon.Tarih, rezervasyon.BaslangicSaati, rezervasyon.BitisSaati);
        rezervasyon.Durum = RezervasyonDurumu.Onaylandi;

        _db.Rezervasyonlar.Add(rezervasyon);
        await _db.SaveChangesAsync();
        return rezervasyon;
    }

    public async Task DurumGuncelleAsync(int id, RezervasyonDurumu durum)
    {
        var r = await GetirAsync(id) ?? throw new BusinessException("Rezervasyon bulunamadı.");
        r.Durum = durum;
        await _db.SaveChangesAsync();
    }

    public async Task<bool> CakismaVarMiAsync(int sahaId, DateTime tarih, TimeSpan baslangic, TimeSpan bitis, int? haricId = null)
    {
        var aktifDurumlar = new[] { RezervasyonDurumu.Beklemede, RezervasyonDurumu.Onaylandi, RezervasyonDurumu.Tamamlandi };

        return await _db.Rezervasyonlar.AnyAsync(x =>
            x.SahaId == sahaId &&
            x.Tarih.Date == tarih.Date &&
            aktifDurumlar.Contains(x.Durum) &&
            (!haricId.HasValue || x.Id != haricId.Value) &&
            baslangic < x.BitisSaati &&
            bitis > x.BaslangicSaati);
    }
}
