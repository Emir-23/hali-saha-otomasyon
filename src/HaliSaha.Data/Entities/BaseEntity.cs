namespace HaliSaha.Data.Entities;

/// <summary>
/// Tüm entity'ler için ortak alanlar (kalıtım).
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public bool Aktif { get; set; } = true;
}
