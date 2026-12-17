using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class KasaService : IKasaService
{
    private readonly HaliSahaDbContext _db;

    public KasaService(HaliSahaDbContext db) => _db = db;

    public Task<List<Odeme>> ListeleAsync(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var q = _db.Odemeler
            .Include(x => x.Rezervasyon)!.ThenInclude(r => r!.Musteri)
            .Include(x => x.Rezervasyon)!.ThenInclude(r => r!.Saha)
            .Include(x => x.Satis)
            .Include(x => x.AlanKullanici)
            .AsQueryable();

        if (baslangic.HasValue)
            q = q.Where(x => x.OdemeTarihi.Date >= baslangic.Value.Date);
        if (bitis.HasValue)
            q = q.Where(x => x.OdemeTarihi.Date <= bitis.Value.Date);

        return q.OrderByDescending(x => x.OdemeTarihi).ToListAsync();
    }

    public async Task<Odeme> RezervasyonOdemesiAlAsync(int rezervasyonId, decimal tutar, OdemeTipi tip, int? kullaniciId, string? aciklama = null)
    {
        if (tutar <= 0)
            throw new BusinessException("Ödeme tutarı 0'dan büyük olmalıdır.");

        var rezervasyon = await _db.Rezervasyonlar
            .Include(x => x.Odemeler)
            .FirstOrDefaultAsync(x => x.Id == rezervasyonId)
            ?? throw new BusinessException("Rezervasyon bulunamadı.");

        if (rezervasyon.Durum == RezervasyonDurumu.Iptal)
            throw new BusinessException("İptal rezervasyona ödeme alınamaz.");

        var onceki = rezervasyon.Odemeler.Sum(x => x.Tutar);
        if (onceki + tutar > rezervasyon.Tutar)
            throw new BusinessException($"Fazla ödeme. Kalan: {rezervasyon.Tutar - onceki:C2}");

        var odeme = new Odeme
        {
            RezervasyonId = rezervasyonId,
            Tutar = tutar,
            OdemeTipi = tip,
            AlanKullaniciId = kullaniciId,
            Aciklama = aciklama ?? "Rezervasyon tahsilatı",
            OdemeTarihi = DateTime.Now
        };

        _db.Odemeler.Add(odeme);
        await _db.SaveChangesAsync();
        return odeme;
    }

    public async Task<Odeme> ManuelHareketKaydetAsync(decimal tutar, OdemeTipi tip, string aciklama, int? kullaniciId, bool kasaCikisi = false)
    {
        if (tutar <= 0)
            throw new BusinessException("Tutar 0'dan büyük olmalıdır.");
        if (string.IsNullOrWhiteSpace(aciklama))
            throw new BusinessException("Açıklama zorunludur.");

        var odeme = new Odeme
        {
            Tutar = kasaCikisi ? -Math.Abs(tutar) : Math.Abs(tutar),
            OdemeTipi = tip,
            AlanKullaniciId = kullaniciId,
            Aciklama = kasaCikisi ? $"Kasa Çıkışı: {aciklama.Trim()}" : aciklama.Trim(),
            OdemeTarihi = DateTime.Now
        };
        _db.Odemeler.Add(odeme);
        await _db.SaveChangesAsync();
        return odeme;
    }

    public async Task<KasaOzeti> GunlukOzetAsync(DateTime tarih)
    {
        var odemeler = await _db.Odemeler
            .Where(x => x.OdemeTarihi.Date == tarih.Date && x.Aktif)
            .ToListAsync();

        var girisler = odemeler.Where(x => x.Tutar > 0).ToList();
        return new KasaOzeti
        {
            Tarih = tarih.Date,
            IslemAdedi = odemeler.Count,
            ToplamTahsilat = girisler.Sum(x => x.Tutar),
            Nakit = girisler.Where(x => x.OdemeTipi == OdemeTipi.Nakit).Sum(x => x.Tutar),
            Kart = girisler.Where(x => x.OdemeTipi == OdemeTipi.Kart).Sum(x => x.Tutar),
            Havale = girisler.Where(x => x.OdemeTipi == OdemeTipi.Havale).Sum(x => x.Tutar),
            RezervasyonGeliri = girisler.Where(x => x.RezervasyonId != null).Sum(x => x.Tutar),
            UrunSatisGeliri = girisler.Where(x => x.SatisId != null).Sum(x => x.Tutar)
        };
    }
}
