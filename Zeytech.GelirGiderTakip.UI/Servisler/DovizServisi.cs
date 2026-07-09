using System.Net.Http;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Serilog;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Servisler;

public class DovizServisi
{
    private readonly HttpClient _httpClient;
    
    // Eski/Yedek Endpoint'ler
    private const string ExchangeRateApiUrl = "https://open.er-api.com/v6/latest/USD"; 
    private const string CoinGeckoUrl = "https://api.coingecko.com/api/v3/simple/price?ids=bitcoin,ethereum,tether-gold&vs_currencies=try"; 
    private const string TruncgilUrl = "https://finans.truncgil.com/today.json";
    private const string BinanceBtcUrl = "https://api.binance.com/api/v3/ticker/price?symbol=BTCTRY";

    private Dictionary<string, DetayliKurBilgisi> _oncekiDegerler = new();

    public DovizServisi(HttpClient httpClient)
    {
        _httpClient = httpClient;
        
        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        }
    }

    public async Task<List<DetayliKurBilgisi>> DetayliKurlariGetirAsync()
    {
        var kurlar = new List<DetayliKurBilgisi>();
        
        // 1. DÖVİZ KURLARI (Yedekler - keyless)
        if (!await ExchangeRateApiEkle(kurlar))
        {
            await TruncgilKurlariEkle(kurlar);
        }

        // 2. ALTIN VE KRİPTO (Yedekler - keyless)
        await TruncgilEmtiaEkle(kurlar);
        if (!await CoinGeckoEkle(kurlar))
        {
            await BinanceEkle(kurlar);
        }

        // 3. Değişim ve Son İşlemler
        DegisimleriHesapla(kurlar);

        if (!kurlar.Any())
        {
            Log.Warning("Döviz ve emtia kurları alınamadı. İnternet bağlantısı veya servis hatası olabilir.");
            System.Windows.Application.Current.Dispatcher.Invoke(() => 
            {
                UIYardimcisi.UyariGoster("Döviz kurları alınamadı. İnternet bağlantınızı kontrol edin.");
            });
        }
        
        return kurlar;
    }

    // --- ESKİ / YEDEK METOTLAR ---

    private async Task<bool> ExchangeRateApiEkle(List<DetayliKurBilgisi> kurlar)
    {
        if (kurlar.Any(k => k.Kod == "USD")) return true; // Zaten varsa atla

        try
        {
            var json = await _httpClient.GetStringAsync(ExchangeRateApiUrl);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("rates", out var rates))
            {
                decimal usdTry = 0;
                if (rates.TryGetProperty("TRY", out var tryRate))
                {
                    usdTry = tryRate.GetDecimal();
                    kurlar.Add(new DetayliKurBilgisi
                    {
                        Kod = "USD", Ad = "Amerikan Doları", Sembol = "$",
                        Alis = usdTry * 0.998m, Satis = usdTry, GuncellenmeZamani = DateTime.Now, Renk = "#2E7D32"
                    });
                }

                if (rates.TryGetProperty("EUR", out var eurRate) && usdTry > 0)
                {
                    decimal eurUsd = 1 / eurRate.GetDecimal();
                    decimal eurTry = eurUsd * usdTry;

                    kurlar.Add(new DetayliKurBilgisi
                    {
                        Kod = "EUR", Ad = "Euro", Sembol = "€",
                        Alis = eurTry * 0.998m, Satis = eurTry, GuncellenmeZamani = DateTime.Now, Renk = "#1565C0"
                    });
                }
                return true;
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ExchangeRate API hatası.");
        }
        return false;
    }

    private async Task<bool> CoinGeckoEkle(List<DetayliKurBilgisi> kurlar)
    {
        if (kurlar.Any(k => k.Kod == "BTC")) return true;

        try
        {
            var json = await _httpClient.GetStringAsync(CoinGeckoUrl);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("bitcoin", out var btc) && btc.TryGetProperty("try", out var btcPrice))
            {
                decimal price = btcPrice.GetDecimal();
                kurlar.Add(new DetayliKurBilgisi { Kod = "BTC", Ad = "Bitcoin", Sembol = "₿", Alis = price, Satis = price, GuncellenmeZamani = DateTime.Now, Renk = "#FF9800" });
            }
            if (root.TryGetProperty("ethereum", out var eth) && eth.TryGetProperty("try", out var ethPrice))
            {
                decimal price = ethPrice.GetDecimal();
                kurlar.Add(new DetayliKurBilgisi { Kod = "ETH", Ad = "Ethereum", Sembol = "Ξ", Alis = price, Satis = price, GuncellenmeZamani = DateTime.Now, Renk = "#627EEA" });
            }
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "CoinGecko API hatası.");
        }
        return false;
    }

    private async Task TruncgilKurlariEkle(List<DetayliKurBilgisi> kurlar)
    {
        if (kurlar.Any(k => k.Kod == "USD")) return;

        try
        {
            var json = await _httpClient.GetStringAsync(TruncgilUrl);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!kurlar.Any(k => k.Kod == "USD") && (root.TryGetProperty("USD", out var usd) || root.TryGetProperty("ABD DOLARI", out usd)))
            {
                kurlar.Add(new DetayliKurBilgisi
                {
                    Kod = "USD", Ad = "Amerikan Doları", Sembol = "$", Alis = ParseTruncgilDecimal(usd, "Alış"),
                    Satis = ParseTruncgilDecimal(usd, "Satış"), GuncellenmeZamani = DateTime.Now, Renk = "#2E7D32"
                });
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Truncgil API döviz hatası.");
        }
    }

    private async Task TruncgilEmtiaEkle(List<DetayliKurBilgisi> kurlar)
    {
        if (kurlar.Any(k => k.Kod == "XAU")) return;

        try
        {
            var json = await _httpClient.GetStringAsync(TruncgilUrl);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("gram-altin", out var gold) || root.TryGetProperty("GRAM ALTIN", out gold))
            {
                kurlar.Add(new DetayliKurBilgisi
                {
                    Kod = "XAU", Ad = "Gram Altın", Sembol = "🥇", Alis = ParseTruncgilDecimal(gold, "Alış"),
                    Satis = ParseTruncgilDecimal(gold, "Satış"), GuncellenmeZamani = DateTime.Now, Renk = "#F9A825"
                });
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Truncgil API emtia hatası.");
        }
    }

    private async Task BinanceEkle(List<DetayliKurBilgisi> kurlar)
    {
        if (kurlar.Any(k => k.Kod == "BTC")) return;

        try
        {
            var json = await _httpClient.GetStringAsync(BinanceBtcUrl);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("price", out var priceProp))
            {
                var priceStr = priceProp.GetString()?.Split('.')[0];
                if (decimal.TryParse(priceStr, out decimal price))
                {
                    kurlar.Add(new DetayliKurBilgisi { Kod = "BTC", Ad = "Bitcoin", Sembol = "₿", Alis = price, Satis = price, GuncellenmeZamani = DateTime.Now, Renk = "#FF9800" });
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Binance API hatası.");
        }
    }

    private void DegisimleriHesapla(List<DetayliKurBilgisi> kurlar)
    {
        foreach (var kur in kurlar)
        {
            kur.Kapanis = kur.Satis;
            if (_oncekiDegerler.TryGetValue(kur.Kod, out var onceki))
            {
                if (onceki.Satis > 0)
                {
                    kur.DegisimYuzdesi = ((kur.Satis - onceki.Satis) / onceki.Satis) * 100;
                    kur.Kapanis = onceki.Satis;
                }
            }
            _oncekiDegerler[kur.Kod] = kur;
        }
    }

    private decimal ParseTruncgilDecimal(JsonElement element, string propName)
    {
        if (element.TryGetProperty(propName, out var prop))
        {
            var str = prop.GetString();
            if (string.IsNullOrEmpty(str)) return 0;

            str = str.Replace(".", "").Replace(",", ".");
            
            if (decimal.TryParse(str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal result))
                return result;
        }
        return 0;
    }
}

public class DetayliKurBilgisi
{
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Sembol { get; set; } = "";
    public decimal Alis { get; set; }
    public decimal Satis { get; set; }
    public decimal Kapanis { get; set; }
    public decimal DegisimYuzdesi { get; set; }
    public DateTime GuncellenmeZamani { get; set; }
    public string Renk { get; set; } = "#424242";
}
