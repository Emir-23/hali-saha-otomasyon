using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class SatisService : ISatisService
{
    private readonly HaliSahaDbContext _db;

    public SatisService(HaliSahaDbContext db) => _db = db;

    public Task<List<Satis>> ListeleAsync(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var q = _db.Satislar
            .Include(x => x.Musteri)
            .Include(x => x.Detaylar).ThenInclude(d => d.Urun)
            .AsQueryable();

        if (baslangic.HasValue)
            q = q.Where(x => x.SatisTarihi >= baslangic.Value);
        if (bitis.HasValue)
            q = q.Where(x => x.SatisTarihi < bitis.Value.Date.AddDays(1));

        return q.OrderByDescending(x => x.SatisTarihi).ToListAsync();
    }

    public async Task<Satis> SatisYapAsync(int? musteriId, int? rezervasyonId, int? kullaniciId,
        List<(int UrunId, int Adet)> kalemler, OdemeTipi odemeTipi)
    {
        if (kalemler is null || kalemler.Count == 0)
            throw new BusinessException("En az bir ürün seçilmelidir.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var satis = new Satis
            {
                MusteriId = musteriId,
                RezervasyonId = rezervasyonId,
                SatisiYapanKullaniciId = kullaniciId,
                SatisTarihi = DateTime.Now
            };

            decimal toplam = 0;
            foreach (var (urunId, adet) in kalemler)
            {
                if (adet <= 0)
                    throw new BusinessException("Adet 0'dan büyük olmalıdır.");

                var urun = await _db.Urunler.FirstOrDefaultAsync(x => x.Id == urunId && x.Aktif)
                    ?? throw new BusinessException($"Ürün bulunamadı (Id={urunId}).");

                if (urun.StokAdedi < adet)
                    throw new BusinessException($"Yetersiz stok: {urun.Ad} (mevcut: {urun.StokAdedi}).");

                urun.StokAdedi -= adet;
                var detay = new SatisDetay
                {
                    UrunId = urun.Id,
                    Adet = adet,
                    BirimFiyat = urun.BirimFiyat
                };
                satis.Detaylar.Add(detay);
                toplam += detay.AraToplam;
            }

            satis.ToplamTutar = toplam;
            satis.Odemeler.Add(new Odeme
            {
                Tutar = toplam,
                OdemeTipi = odemeTipi,
                AlanKullaniciId = kullaniciId,
                Aciklama = "Ürün satışı"
            });

            _db.Satislar.Add(satis);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return satis;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
