using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

[Table("Abonelikler")]
public class Abonelik
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Ad { get; set; } = "";

    [MaxLength(50)]
    public string? Ikon { get; set; }

    public decimal Tutar { get; set; }

    [Required]
    public int ParaBirimiId { get; set; }

    [ForeignKey("ParaBirimiId")]
    public ParaBirimi ParaBirimi { get; set; } = null!;

    [Required]
    public int KategoriId { get; set; }

    [ForeignKey("KategoriId")]
    public Kategori Kategori { get; set; } = null!;

    [Required]
    public int KasaId { get; set; }

    [ForeignKey("KasaId")]
    public Kasa Kasa { get; set; } = null!;

    public DateTime SonrakiOdemeTarihi { get; set; }

    public int PeriyotGun { get; set; } = 30; // Varsayılan 30 gün (Aylık)

    public bool Aktifmi { get; set; } = true;

    [Required]
    public int OlusturanId { get; set; }

    [ForeignKey("OlusturanId")]
    public Kullanici Olusturan { get; set; } = null!;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}
