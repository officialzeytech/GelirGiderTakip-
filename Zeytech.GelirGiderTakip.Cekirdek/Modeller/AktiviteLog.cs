using System;

namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

public class AktiviteLog
{
    public int Id { get; set; }
    
    public int KullaniciId { get; set; }
    
    public Kullanici Kullanici { get; set; } = null!;
    
    public string IslemTipi { get; set; } = string.Empty;
    
    public string Detay { get; set; } = string.Empty;
    
    public DateTime Tarih { get; set; } = DateTime.Now;
}
