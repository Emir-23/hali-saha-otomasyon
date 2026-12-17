using System.Text.RegularExpressions;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Seed;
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

    public async Task<Musteri?> TelefonlaGetirAsync(string telefon)
    {
        var norm = NormalizeTelefon(telefon);
        if (norm.Length < 10) return null;

        // Önce son rakamlara göre daralt, sonra normalize eşleştir
        var son = norm.Length >= 10 ? norm[^10..] : norm;
        var adaylar = await _db.Musteriler
            .Where(x => x.Aktif && x.Telefon.Contains(son))
            .ToListAsync();
        return adaylar.FirstOrDefault(x => NormalizeTelefon(x.Telefon) == norm);
    }

    public async Task<Musteri?> GirisYapAsync(string telefon, string sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre)) return null;
        var musteri = await TelefonlaGetirAsync(telefon);
        if (musteri is null || string.IsNullOrEmpty(musteri.SifreHash)) return null;
        return musteri.SifreHash == DbSeeder.HashPassword(sifre) ? musteri : null;
    }

    public async Task<Musteri> KayitOlAsync(string adSoyad, string telefon, string sifre, string? takimAdi = null)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
            throw new BusinessException("Ad soyad zorunludur.");
        if (string.IsNullOrWhiteSpace(telefon))
            throw new BusinessException("Telefon zorunludur.");
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 4)
            throw new BusinessException("Şifre en az 4 karakter olmalıdır.");

        var mevcut = await TelefonlaGetirAsync(telefon);
        if (mevcut is not null)
            throw new BusinessException("Bu telefon numarası ile zaten bir hesap var.");

        var musteri = new Musteri
        {
            AdSoyad = adSoyad.Trim(),
            Telefon = FormatTelefon(telefon),
            TakimAdi = string.IsNullOrWhiteSpace(takimAdi) ? null : takimAdi.Trim(),
            SifreHash = DbSeeder.HashPassword(sifre),
            SmsHatirlatma = true,
            BosSahaBildirim = true,
            Aktif = true
        };
        _db.Musteriler.Add(musteri);
        await _db.SaveChangesAsync();
        return musteri;
    }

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

    public static string NormalizeTelefon(string? telefon) =>
        Regex.Replace(telefon ?? "", @"\D", "");

    public static string FormatTelefon(string telefon)
    {
        var d = NormalizeTelefon(telefon);
        if (d.Length == 11 && d.StartsWith("0"))
            return $"{d[..4]} {d[4..7]} {d[7..9]} {d[9..]}";
        if (d.Length == 10)
            return $"0{d[..3]} {d[3..6]} {d[6..8]} {d[8..]}";
        return telefon.Trim();
    }

    private static void Validate(Musteri musteri)
    {
        if (string.IsNullOrWhiteSpace(musteri.AdSoyad))
            throw new BusinessException("Ad soyad zorunludur.");
        if (string.IsNullOrWhiteSpace(musteri.Telefon))
            throw new BusinessException("Telefon zorunludur.");
    }
}
