using HaliSaha.Data.Enums;

namespace HaliSaha.Data.Entities;

public class Rezervasyon : BaseEntity
{
    public int SahaId { get; set; }
    public Saha Saha { get; set; } = null!;

    public int MusteriId { get; set; }
    public Musteri Musteri { get; set; } = null!;

    public DateTime Tarih { get; set; }
    public TimeSpan BaslangicSaati { get; set; }
    public TimeSpan BitisSaati { get; set; }
    public RezervasyonDurumu Durum { get; set; } = RezervasyonDurumu.Onaylandi;
    public decimal Tutar { get; set; }
    public string? Notlar { get; set; }

    public int? OlusturanKullaniciId { get; set; }
    public Kullanici? OlusturanKullanici { get; set; }

    public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();
    public ICollection<Satis> Satislar { get; set; } = new List<Satis>();

    public DateTime BaslangicDateTime => Tarih.Date + BaslangicSaati;
    public DateTime BitisDateTime => Tarih.Date + BitisSaati;
}
