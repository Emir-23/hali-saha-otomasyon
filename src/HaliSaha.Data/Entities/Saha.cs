namespace HaliSaha.Data.Entities;

public class Saha : BaseEntity
{
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public decimal SaatlikUcret { get; set; }
    public TimeSpan AcilisSaati { get; set; } = new(9, 0, 0);
    public TimeSpan KapanisSaati { get; set; } = new(23, 0, 0);

    public ICollection<Rezervasyon> Rezervasyonlar { get; set; } = new List<Rezervasyon>();
}
