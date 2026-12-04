namespace HaliSaha.Data.Entities;

public class SatisDetay : BaseEntity
{
    public int SatisId { get; set; }
    public Satis Satis { get; set; } = null!;

    public int UrunId { get; set; }
    public Urun Urun { get; set; } = null!;

    public int Adet { get; set; }
    public decimal BirimFiyat { get; set; }
    public decimal AraToplam => Adet * BirimFiyat;
}
