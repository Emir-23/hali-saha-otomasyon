namespace HaliSaha.Data.Entities;

public class Musteri : BaseEntity
{
    private string _telefon = string.Empty;

    public string AdSoyad { get; set; } = string.Empty;

    public string Telefon
    {
        get => _telefon;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Telefon boş olamaz.");
            _telefon = value.Trim();
        }
    }

    public string? Email { get; set; }
    public string? TakimAdi { get; set; }
    public string? Notlar { get; set; }
    public string? SifreHash { get; set; }
    public bool SmsHatirlatma { get; set; } = true;
    public bool BosSahaBildirim { get; set; } = true;

    public ICollection<Rezervasyon> Rezervasyonlar { get; set; } = new List<Rezervasyon>();
    public ICollection<Satis> Satislar { get; set; } = new List<Satis>();
}
