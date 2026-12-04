using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IAuthService
{
    Task<Kullanici?> GirisYapAsync(string kullaniciAdi, string sifre);
}
