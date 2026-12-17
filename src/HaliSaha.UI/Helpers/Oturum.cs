using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.UI.Helpers;

public static class Oturum
{
    public static Kullanici? AktifKullanici { get; private set; }
    public static Musteri? AktifMusteri { get; private set; }

    public static bool GirisYapildi => AktifKullanici is not null || AktifMusteri is not null;
    public static bool AdminMi => AktifKullanici?.Rol == KullaniciRol.Admin;
    public static bool MusteriMi => AktifMusteri is not null;

    public static void Baslat(Kullanici kullanici)
    {
        AktifMusteri = null;
        AktifKullanici = kullanici;
    }

    public static void BaslatMusteri(Musteri musteri)
    {
        AktifKullanici = null;
        AktifMusteri = musteri;
    }

    public static void Bitir()
    {
        AktifKullanici = null;
        AktifMusteri = null;
    }
}
