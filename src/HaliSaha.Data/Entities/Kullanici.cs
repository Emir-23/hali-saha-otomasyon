using HaliSaha.Data.Enums;

namespace HaliSaha.Data.Entities;

public class Kullanici : BaseEntity
{
    public string KullaniciAdi { get; set; } = string.Empty;
    public string SifreHash { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public KullaniciRol Rol { get; set; } = KullaniciRol.Gorevli;
}
