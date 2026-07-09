using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

[Table("Butceler")]
public class Butce
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int KategoriId { get; set; }

    [ForeignKey("KategoriId")]
    public Kategori Kategori { get; set; } = null!;

    [Required]
    public decimal AylikLimit { get; set; }

    public bool Aktifmi { get; set; } = true;

    [Required]
    public int OlusturanId { get; set; }

    [ForeignKey("OlusturanId")]
    public Kullanici Olusturan { get; set; } = null!;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}
