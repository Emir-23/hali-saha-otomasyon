using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IMusteriService
{
    Task<List<Musteri>> ListeleAsync(string? arama = null);
    Task<Musteri?> GetirAsync(int id);
    Task<Musteri?> TelefonlaGetirAsync(string telefon);
    Task<Musteri?> GirisYapAsync(string telefon, string sifre);
    Task<Musteri> KayitOlAsync(string adSoyad, string telefon, string sifre, string? takimAdi = null);
    Task<Musteri> EkleAsync(Musteri musteri);
    Task GuncelleAsync(Musteri musteri);
    Task PasifYapAsync(int id);
}
