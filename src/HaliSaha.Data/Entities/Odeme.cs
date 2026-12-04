using HaliSaha.Data.Enums;

namespace HaliSaha.Data.Entities;

public class Odeme : BaseEntity
{
    public DateTime OdemeTarihi { get; set; } = DateTime.Now;
    public decimal Tutar { get; set; }
    public OdemeTipi OdemeTipi { get; set; } = OdemeTipi.Nakit;
    public string? Aciklama { get; set; }

    public int? RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }

    public int? SatisId { get; set; }
    public Satis? Satis { get; set; }

    public int? AlanKullaniciId { get; set; }
    public Kullanici? AlanKullanici { get; set; }
}
