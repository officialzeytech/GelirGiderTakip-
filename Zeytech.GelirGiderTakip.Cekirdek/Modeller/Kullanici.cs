namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

/// <summary>
/// Kullanıcı bilgilerini temsil eder
/// </summary>
public class Kullanici
{
    public int Id { get; set; }
    
    public string KullaniciAdi { get; set; } = string.Empty;
    
    public string SifreHash { get; set; } = string.Empty;
    
    public string TamAd { get; set; } = string.Empty;
    
    public string Eposta { get; set; } = string.Empty;
    
    public string Rol { get; set; } = "Kullanici"; // Admin veya Kullanici
    
    public bool Aktifmi { get; set; } = true;
    
    public bool BeniHatirla { get; set; } = false;
    
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    
    public DateTime? SonGirisTarihi { get; set; }
    
    public string? ProfilResmiYolu { get; set; }
}

