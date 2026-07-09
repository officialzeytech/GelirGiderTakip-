using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

[Table("Hedefler")]
public class Hedef
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Ad { get; set; } = "";

    public decimal HedefTutar { get; set; }

    [Required]
    public int ParaBirimiId { get; set; }

    [ForeignKey("ParaBirimiId")]
    public ParaBirimi ParaBirimi { get; set; } = null!;

    public DateTime SonTarih { get; set; }

    // Hangi kasada bu hedef için para biriktiriliyor?
    [Required]
    public int KasaId { get; set; }

    [ForeignKey("KasaId")]
    public Kasa Kasa { get; set; } = null!;

    public bool Aktifmi { get; set; } = true;

    [Required]
    public int OlusturanId { get; set; }

    [ForeignKey("OlusturanId")]
    public Kullanici Olusturan { get; set; } = null!;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    /// <summary>Hedef oluşturulduğundaki kasa bakiyesi snapshot'ı. İlerleme bunu baz alır.</summary>
    public decimal BaslangicBakiye { get; set; } = 0;

    public string? Emoji { get; set; }
    
    [MaxLength(500)]
    public string? GorselYolu { get; set; }
}
