using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

/// <summary>
/// Gelir veya Gider işlemlerini temsil eder
/// </summary>
public class Islem
{
    public int Id { get; set; }
    
    public string Tur { get; set; } = string.Empty; // "Gelir" veya "Gider"
    
    public int KategoriId { get; set; }
    
    public int KasaId { get; set; }
    
    public int ParaBirimiId { get; set; }
    
    public decimal Tutar { get; set; }
    
    public decimal TutarTL { get; set; } // Otomatik hesaplanan TRY karşılığı
    
    public DateTime IslemTarihi { get; set; } = DateTime.Now;
    
    public string? Aciklama { get; set; }
    
    [Required]
    public int OlusturanId { get; set; }

    [ForeignKey("OlusturanId")]
    public Kullanici Olusturan { get; set; } = null!;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    
    public string? MarkaLogoUrl { get; set; }
    
    public string? TaksitGrubuId { get; set; }
    
    public string? TaksitBilgisi { get; set; } // Örn: "1/3", "2/6"
    
    public DateTime? GuncellemeTarihi { get; set; }
    
    public bool IsBankaKesintisi { get; set; } = false;
    
    // Navigation properties
    public Kategori? Kategori { get; set; }
    public Kasa? Kasa { get; set; }
    public ParaBirimi? ParaBirimi { get; set; }
}

