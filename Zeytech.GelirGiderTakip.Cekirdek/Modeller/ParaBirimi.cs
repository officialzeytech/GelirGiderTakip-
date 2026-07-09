namespace Zeytech.GelirGiderTakip.Cekirdek.Modeller;

/// <summary>
/// Para birimi bilgilerini temsil eder
/// </summary>
public class ParaBirimi
{
    public int Id { get; set; }
    
    public string Kod { get; set; } = string.Empty; // TRY, USD, EUR
    
    public string Sembol { get; set; } = string.Empty; // â‚º, $, â‚¬
    
    public bool Aktifmi { get; set; } = true;
}

