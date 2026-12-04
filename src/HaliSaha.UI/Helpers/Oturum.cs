using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.UI.Helpers;

public static class Oturum
{
    public static Kullanici? AktifKullanici { get; private set; }

    public static bool GirisYapildi => AktifKullanici is not null;
    public static bool AdminMi => AktifKullanici?.Rol == KullaniciRol.Admin;

    public static void Baslat(Kullanici kullanici) => AktifKullanici = kullanici;
    public static void Bitir() => AktifKullanici = null;
}
