using System;
using System.ComponentModel.DataAnnotations;

namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

/// <summary>
/// Kasa/Hesap bilgilerini temsil eder
/// </summary>
public class Kasa
{
    public int Id { get; set; }
    
    public string Ad { get; set; } = string.Empty;
    
    public string? Aciklama { get; set; }
    
    public bool Aktifmi { get; set; } = true;
    
    [Required]
    public string Turu { get; set; } = "Vadesiz"; // "Vadesiz", "Kredi Kartı", "Kumbara"
    
    [Required]
    public int OlusturanId { get; set; }
    
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    
    public string? KartNumarasi { get; set; }
    public decimal Limit { get; set; }
    public decimal KullanilabilirLimit { get; set; }
    public decimal NakitAvansLimiti { get; set; }
    public decimal KullanilabilirNakitAvans { get; set; }
    public DateTime? HesapKesimTarihi { get; set; }
    public DateTime? SonOdemeTarihi { get; set; }
    public decimal KazanilanBankkartLira { get; set; }
    public decimal ToplamBankkartLira { get; set; }
    
    // Navigation property
    public Kullanici? Olusturan { get; set; }
}

