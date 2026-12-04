namespace HaliSaha.Data.Entities;

public class Satis : BaseEntity
{
    public DateTime SatisTarihi { get; set; } = DateTime.Now;
    public decimal ToplamTutar { get; set; }

    public int? MusteriId { get; set; }
    public Musteri? Musteri { get; set; }

    public int? RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }

    public int? SatisiYapanKullaniciId { get; set; }
    public Kullanici? SatisiYapanKullanici { get; set; }

    public ICollection<SatisDetay> Detaylar { get; set; } = new List<SatisDetay>();
    public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();
}
