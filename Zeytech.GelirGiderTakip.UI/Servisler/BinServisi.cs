using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Zeytech.GelirGiderTakip.UI.Servisler;

public class BinServisi
{
    private readonly HttpClient _httpClient;
    private List<BinVerisi>? _yerelBinListesi;

    public BinServisi(HttpClient httpClient)
    {
        _httpClient = httpClient;
        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        }
        _httpClient.DefaultRequestHeaders.Add("Accept-Version", "3");
        
        YerelListeyiYukle();
    }

    private void YerelListeyiYukle()
    {
        try
        {
            string dosyaYolu = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "Assets", "turk_bin_listesi.json");
            if (System.IO.File.Exists(dosyaYolu))
            {
                string json = System.IO.File.ReadAllText(dosyaYolu);
                _yerelBinListesi = JsonSerializer.Deserialize<List<BinVerisi>>(json);
            }
        }
        catch
        {
            // Dosya okuma hatası yutulur
        }
    }

    public async Task<BinSonucu?> SorgulaAsync(string binNumber)
    {
        if (string.IsNullOrWhiteSpace(binNumber) || binNumber.Length < 6)
            return null;

        string cleanBin = binNumber.Substring(0, Math.Min(binNumber.Length, 8)).Replace(" ", "");
        string ilkAlti = cleanBin.Substring(0, 6);

        // 1. Yerel listeden kontrol
        if (_yerelBinListesi != null)
        {
            var yerelSonuc = _yerelBinListesi.FirstOrDefault(b => b.Bin == ilkAlti);
            if (yerelSonuc != null)
            {
                return new BinSonucu
                {
                    BankaAdi = yerelSonuc.BankaAdi,
                    Sema = yerelSonuc.Sema,
                    Tur = yerelSonuc.Tur
                };
            }
        }

        // 2. Yerelde bulunamazsa API'den sorgula
        string url = $"https://lookup.binlist.net/{cleanBin}";

        try
        {
            var response = await _httpClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var result = new BinSonucu();
                
                if (root.TryGetProperty("scheme", out var schemeProp) && schemeProp.ValueKind != JsonValueKind.Null)
                    result.Sema = schemeProp.GetString() ?? "Bilinmiyor";

                if (root.TryGetProperty("type", out var typeProp) && typeProp.ValueKind != JsonValueKind.Null)
                    result.Tur = typeProp.GetString() == "debit" ? "Banka Kartı" : (typeProp.GetString() == "credit" ? "Kredi Kartı" : "Bilinmiyor");

                if (root.TryGetProperty("bank", out var bankProp) && bankProp.ValueKind == JsonValueKind.Object)
                {
                    if (bankProp.TryGetProperty("name", out var bankNameProp))
                        result.BankaAdi = bankNameProp.GetString() ?? "Bilinmeyen Banka";
                }

                return result;
            }
        }
        catch
        {
            // API sınırına takılmış olabilir veya ağ hatası
        }
        
        return null;
    }
}

public class BinVerisi
{
    public string Bin { get; set; } = string.Empty;
    public string BankaAdi { get; set; } = string.Empty;
    public string Sema { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
}

public class BinSonucu
{
    public string BankaAdi { get; set; } = "Bilinmeyen Banka";
    public string Sema { get; set; } = "Bilinmiyor"; // Visa, Mastercard vs.
    public string Tur { get; set; } = "Bilinmiyor"; // Debit, Credit
}

