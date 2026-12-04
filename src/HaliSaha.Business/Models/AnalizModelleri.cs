namespace HaliSaha.Business.Models;

public class SaatSlotu
{
    public TimeSpan Baslangic { get; set; }
    public TimeSpan Bitis { get; set; }
    public bool Dolu { get; set; }
    public string? MusteriAdi { get; set; }

    public override string ToString() =>
        $"{Baslangic:hh\\:mm}-{Bitis:hh\\:mm} {(Dolu ? $"DOLU ({MusteriAdi})" : "BOŞ")}";
}

public class SahaDolulukOzeti
{
    public int SahaId { get; set; }
    public string SahaAdi { get; set; } = string.Empty;
    public DateTime Tarih { get; set; }
    public int ToplamSlot { get; set; }
    public int DoluSlot { get; set; }
    public int BosSlot { get; set; }
    public double DolulukYuzdesi => ToplamSlot == 0 ? 0 : Math.Round(100.0 * DoluSlot / ToplamSlot, 1);
    public List<SaatSlotu> Slotlar { get; set; } = new();
    public List<string> BosSaatler { get; set; } = new();
}

public class DonemAnalizOzeti
{
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int ToplamRezervasyon { get; set; }
    public int IptalSayisi { get; set; }
    public decimal RezervasyonGeliri { get; set; }
    public decimal UrunSatisGeliri { get; set; }
    public decimal ToplamGelir => RezervasyonGeliri + UrunSatisGeliri;
    public List<SahaDolulukOzeti> SahaOzetleri { get; set; } = new();
    public List<string> EnBosSaatler { get; set; } = new();
    public List<string> EnDoluSaatler { get; set; } = new();
    public List<UrunSatisOzeti> CokSatanUrunler { get; set; } = new();
    public List<string> KritikStokUrunleri { get; set; } = new();
}

public class UrunSatisOzeti
{
    public string UrunAdi { get; set; } = string.Empty;
    public int Adet { get; set; }
    public decimal Ciro { get; set; }
}

public class AiAnalizSonucu
{
    public string Baslik { get; set; } = string.Empty;
    public string AnalizMetni { get; set; } = string.Empty;
    public List<string> Oneriler { get; set; } = new();
    public DonemAnalizOzeti? HamVeri { get; set; }
}
