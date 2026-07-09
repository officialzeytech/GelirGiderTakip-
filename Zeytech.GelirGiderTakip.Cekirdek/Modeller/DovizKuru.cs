namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

/// <summary>
/// Döviz kuru bilgilerini temsil eder
/// </summary>
public class DovizKuru
{
    public int Id { get; set; }
    
    public string ParaBirimiKodu { get; set; } = string.Empty;
    
    public decimal Kur { get; set; } // TRY'ye göre kur
    
    public DateTime Tarih { get; set; } = DateTime.Now;
    
    public string Kaynak { get; set; } = "TCMB"; // TCMB, Manuel
}

