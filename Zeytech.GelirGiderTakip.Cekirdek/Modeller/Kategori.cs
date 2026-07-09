namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

/// <summary>
/// Gelir veya Gider kategorilerini temsil eder
/// </summary>
public class Kategori
{
    public int Id { get; set; }
    
    public string Ad { get; set; } = string.Empty;
    
    public string Tur { get; set; } = string.Empty; // "Gelir" veya "Gider"
    
   public string? RenkKodu { get; set; }
    
    public bool Aktifmi { get; set; } = true;
    
    public int OlusturanId { get; set; }
    
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    
    // Navigation property
    public Kullanici? Olusturan { get; set; }
}

