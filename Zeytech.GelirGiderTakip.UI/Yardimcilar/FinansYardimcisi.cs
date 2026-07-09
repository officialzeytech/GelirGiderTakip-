using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.UI.Servisler;

namespace Zeytech.GelirGiderTakip.UI.Yardimcilar;

public static class FinansYardimcisi
{
    public const string TrySembol = "₺";

    /// <summary>API'ye gönderilecek kur kodu (DB kodu → API kodu)</summary>
    public static string ApiKurKodu(string? paraBirimiKodu) =>
        paraBirimiKodu switch
        {
            "GRA" => "XAU",   // Altın
            "XAG" => "XAG",   // Gümüş
            "BTC" => "BTC",   // Bitcoin
            _ => paraBirimiKodu ?? "TRY"
        };

    /// <summary>API'den gelen kod → DB'de saklanan kod</summary>
    public static string DbKurKodu(string apiKod) =>
        apiKod switch
        {
            "XAU" => "GRA",   // Altın → GRA
            _ => apiKod
        };

    public static bool KasaTransferiMi(Islem islem) =>
        islem.Kategori?.Ad == "Kasa Transferi" || islem.Kategori?.Tur == "Transfer";

    public static decimal CanliKurCarpani(string? paraBirimiKodu, IReadOnlyList<DetayliKurBilgisi> canliKurlar)
    {
        if (string.IsNullOrEmpty(paraBirimiKodu) || paraBirimiKodu == "TRY")
            return 1m;

        var apiKod = ApiKurKodu(paraBirimiKodu);
        var canliKur = canliKurlar.FirstOrDefault(k => k.Kod == apiKod);
        return canliKur != null && canliKur.Satis > 0 ? canliKur.Satis : 1m;
    }
}
