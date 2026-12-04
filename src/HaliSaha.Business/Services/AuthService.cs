using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class AuthService : IAuthService
{
    private readonly HaliSahaDbContext _db;

    public AuthService(HaliSahaDbContext db) => _db = db;

    public async Task<Kullanici?> GirisYapAsync(string kullaniciAdi, string sifre)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(sifre))
            return null;

        var hash = DbSeeder.HashPassword(sifre);
        return await _db.Kullanicilar
            .FirstOrDefaultAsync(x => x.Aktif && x.KullaniciAdi == kullaniciAdi && x.SifreHash == hash);
    }
}
