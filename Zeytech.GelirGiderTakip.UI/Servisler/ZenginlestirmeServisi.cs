using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace Zeytech.GelirGiderTakip.UI.Servisler;

public class ZenginlestirmeSonucu
{
    public string TemizIsim { get; set; } = string.Empty;
    public string KategoriAd { get; set; } = "Diğer";
    public string IslemTuru { get; set; } = "Gider";
    public string LogoUrl { get; set; } = string.Empty;
}

public class ZenginlestirmeServisi
{
    // Marka Sözlüğü
    // Key: Anahtar kelime (verinin içinde aranacak)
    // Value: (Temiz İsim, Kategori, Domain, İşlem Türü)
    private readonly Dictionary<string, (string TemizIsim, string Kategori, string Domain, string Tur)> _markalar 
        = new(StringComparer.OrdinalIgnoreCase)
    {
        // Jenerik Anahtar Kelimeler (Sektör bazlı) - Temiz isim boş bırakılırsa orijinal metin korunur
        { "ECZANE", ("", "Sağlık", "", "Gider") },
        { "HASTANE", ("", "Sağlık", "", "Gider") },
        { "KLINIK", ("", "Sağlık", "", "Gider") },
        { "SAGLIK", ("", "Sağlık", "", "Gider") },
        { "KARGO", ("", "Kargo", "", "Gider") },
        { "PTT", ("", "Kargo", "ptt.gov.tr", "Gider") },
        { "TAKSI", ("", "Ulaşım", "", "Gider") },
        { "OTOBUS", ("", "Ulaşım", "", "Gider") },
        { "FIRIN", ("", "Yeme İçme", "", "Gider") },
        { "PASTANE", ("", "Yeme İçme", "", "Gider") },
        { "RESTORAN", ("", "Yeme İçme", "", "Gider") },
        { "LOKANTA", ("", "Yeme İçme", "", "Gider") },
        { "KAFE", ("", "Eğlence", "", "Gider") },
        { "CAFE", ("", "Eğlence", "", "Gider") },
        { "BERBER", ("", "Kişisel Bakım", "", "Gider") },
        { "KUAFOR", ("", "Kişisel Bakım", "", "Gider") },
        { "GIYIM", ("", "Alışveriş", "", "Gider") },
        { "TEKSTIL", ("", "Alışveriş", "", "Gider") },

        // Marketler
        { "MGROS", ("Migros", "Market", "migros.com.tr", "Gider") },
        { "MIGROS", ("Migros", "Market", "migros.com.tr", "Gider") },
        { "A101", ("A101", "Market", "a101.com.tr", "Gider") },
        { "BIM", ("BİM", "Market", "bim.com.tr", "Gider") },
        { "CARREFOUR", ("CarrefourSA", "Market", "carrefoursa.com", "Gider") },
        { "SOK MARKET", ("Şok Market", "Market", "sokmarket.com.tr", "Gider") },
        { "GETIR", ("Getir", "Market", "getir.com", "Gider") },
        
        // Akaryakıt
        { "SHELL", ("Shell", "Ulaşım", "shell.com.tr", "Gider") },
        { "OPET", ("Opet", "Ulaşım", "opet.com.tr", "Gider") },
        { "BP", ("BP", "Ulaşım", "bp.com", "Gider") },
        { "PETROL OFISI", ("Petrol Ofisi", "Ulaşım", "petrolofisi.com.tr", "Gider") },
        
        // Yeme İçme & Eğlence
        { "STARBUCKS", ("Starbucks", "Eğlence", "starbucks.com.tr", "Gider") },
        { "BURGER KING", ("Burger King", "Eğlence", "burgerking.com.tr", "Gider") },
        { "MCDONALDS", ("McDonald's", "Eğlence", "mcdonalds.com.tr", "Gider") },
        { "NETFLIX", ("Netflix", "Eğlence", "netflix.com", "Gider") },
        { "SPOTIFY", ("Spotify", "Eğlence", "spotify.com", "Gider") },
        { "YEMEKSEPETI", ("Yemeksepeti", "Yeme İçme", "yemeksepeti.com", "Gider") },
        { "TRENDYOL", ("Trendyol", "Alışveriş", "trendyol.com", "Gider") },
        { "HEPSIBURADA", ("Hepsiburada", "Alışveriş", "hepsiburada.com", "Gider") },
        { "AMAZON", ("Amazon", "Alışveriş", "amazon.com.tr", "Gider") },
        
        // Ulaşım
        { "UBER", ("Uber", "Ulaşım", "uber.com", "Gider") },
        { "MARTI", ("Martı", "Ulaşım", "marti.tech", "Gider") },
        { "THY", ("Türk Hava Yolları", "Ulaşım", "turkishairlines.com", "Gider") },
        { "PEGASUS", ("Pegasus", "Ulaşım", "flypgs.com", "Gider") },
        
        // Faturalar
        { "ENERJISA", ("EnerjiSA", "Faturalar", "enerjisa.com.tr", "Gider") },
        { "IGDAS", ("İGDAŞ", "Faturalar", "igdas.istanbul", "Gider") },
        { "ISKI", ("İSKİ", "Faturalar", "iski.istanbul", "Gider") },
        { "TURKCELL", ("Turkcell", "Faturalar", "turkcell.com.tr", "Gider") },
        { "VODAFONE", ("Vodafone", "Faturalar", "vodafone.com.tr", "Gider") },
        { "TURK TELEKOM", ("Türk Telekom", "Faturalar", "turktelekom.com.tr", "Gider") },
        
        // Gelirler
        { "MAAS", ("Maaş Ödemesi", "Maaş", "", "Gelir") },
        { "IADE", ("Para İadesi", "Ek Gelir", "", "Gelir") },
        { "KIRA", ("Kira Geliri", "Ek Gelir", "", "Gelir") },
    };

    private readonly string _cachePath;
    private readonly Dictionary<string, string> _logoCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly HttpClient _httpClient;
    private readonly object _cacheLock = new();

    public ZenginlestirmeServisi()
    {
        _httpClient = new HttpClient();
        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        }
        
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zeytech.GelirGiderTakip");
        Directory.CreateDirectory(folder);
        _cachePath = Path.Combine(folder, "logo_cache.json");

        YerelCacheYukle();
    }

    private void YerelCacheYukle()
    {
        lock (_cacheLock)
        {
            try
            {
                if (File.Exists(_cachePath))
                {
                    string json = File.ReadAllText(_cachePath);
                    var deserialized = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                    if (deserialized != null)
                    {
                        foreach (var kvp in deserialized)
                        {
                            _logoCache[kvp.Key] = kvp.Value;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Logo cache dosyası yüklenirken hata oluştu.");
            }
        }
    }

    private void YerelCacheKaydet()
    {
        lock (_cacheLock)
        {
            try
            {
                string json = JsonSerializer.Serialize(_logoCache, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_cachePath, json);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Logo cache dosyası kaydedilirken hata oluştu.");
            }
        }
    }

    private FinansDbBaglami GetDbContext()
    {
        return ((App)System.Windows.Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
    }

    public ZenginlestirmeSonucu Zenginlestir(string hamMetin)
    {
        if (string.IsNullOrWhiteSpace(hamMetin))
            return new ZenginlestirmeSonucu { TemizIsim = hamMetin };

        // 1. Metin Temizleme (Gürültü, konum ve banka kodlarının kaldırılması)
        string temizMetin = TemizleMerchantMetni(hamMetin);
        string baslikMetin = ToTitleCase(temizMetin);

        // Arama için Türkçe karakterleri normalize et
        string aramaMetni = NormalizeMetin(temizMetin);

        // 2. Makine Öğrenmesi (ML.NET) ile Akıllı Tahmin (Pro Özellik)
        var mlKategoriId = MakineOgrenmesiServisi.Instance.KategoriTahminEt(temizMetin);
        if (mlKategoriId.HasValue)
        {
            var db = GetDbContext();
            var mlKategori = db.Kategoriler.FirstOrDefault(k => k.Id == mlKategoriId.Value);
            if (mlKategori != null)
            {
                // ML başarılıysa, önce logoyu marka sözlüğünden veya domain'den bulmayı deneyelim
                string domainIcinKategori = mlKategori.Ad;
                string domain = "";
                
                // Sözlükte var mı diye hızlıca domain kontrolü
                foreach (var marka in _markalar)
                {
                    if (aramaMetni.Contains(NormalizeMetin(marka.Key)))
                    {
                        domain = marka.Value.Domain;
                        break;
                    }
                }

                return new ZenginlestirmeSonucu
                {
                    TemizIsim = baslikMetin,
                    KategoriAd = mlKategori.Ad,
                    IslemTuru = mlKategori.Tur,
                    LogoUrl = GetLogoUrl(domain, domainIcinKategori)
                };
            }
        }

        // 3. Marka Sözlüğüyle Statik Eşleştirme (ML başarısız olursa)
        foreach (var marka in _markalar)
        {
            string markaAramaAnahtari = NormalizeMetin(marka.Key);
            if (aramaMetni.Contains(markaAramaAnahtari))
            {
                string domain = marka.Value.Domain;
                string kategori = marka.Value.Kategori;
                string tur = marka.Value.Tur;

                // Temiz isim boşsa temizlenmiş metni baş harfleri büyük yap
                string temizIsim = string.IsNullOrWhiteSpace(marka.Value.TemizIsim)
                    ? baslikMetin
                    : marka.Value.TemizIsim;

                return new ZenginlestirmeSonucu
                {
                    TemizIsim = temizIsim,
                    KategoriAd = kategori,
                    IslemTuru = tur,
                    LogoUrl = GetLogoUrl(domain, kategori)
                };
            }
        }

        // 4. Eşleşme Yoksa: Sektör Bazlı Otomatik Sınıflandırma
        string otomatikKategori = AutoClassifyCategory(aramaMetni);

        return new ZenginlestirmeSonucu
        {
            TemizIsim = baslikMetin,
            KategoriAd = otomatikKategori,
            IslemTuru = "Gider", // Varsayılan gider
            LogoUrl = GetLogoUrl("", otomatikKategori)
        };
    }

    private string TemizleMerchantMetni(string hamMetin)
    {
        string clean = hamMetin.Trim();

        // Gateway ve aracı ödeme öneklerini kaldır (YMK*, PAY*, WP*, IYP*, vb.)
        clean = Regex.Replace(clean, @"^(YMK\*|PAY\*|WP\*|IYP\*|APL\*|GP\*|PAYPAL\s*\*|AMZN\*|AMAZON\*|IY ZICO\*|IYZICO\*|PAYU\*)\s*", "", RegexOptions.IgnoreCase);

        // İşlem numaraları, terminal kodları ve referans numaralarını kaldır (örn. TRN-1234, #12345, 12345678)
        clean = Regex.Replace(clean, @"\b(TRN|NO|ID|REF|KOD|PROV)[\s:-]*\d+\b", "", RegexOptions.IgnoreCase);
        clean = Regex.Replace(clean, @"\b\d{5,}\b", ""); // 5 hane ve üzeri sayısal kodları temizle
        clean = Regex.Replace(clean, @"#\d+", "");

        // İl, ilçe ve ülke isimlerini kaldır (Gürültü azaltmak için)
        string[] konumlar = new[] {
            "ISTANBUL", "ANKARA", "IZMIR", "BURSA", "ADANA", "ANTALYA", "KONYA", "GAZIANTEP", 
            "KADIKOY", "BESIKTAS", "SISLI", "USKUDAR", "BEYOGLU", "FATIH", "CEKMEKOY", "ATASEHIR",
            "MALTEPE", "PENDIK", "KARTAL", "SARIYER", "BAKIRKOY", "ZEYTINBURNU", "AVCILAR", "BEYLIKDUZU",
            "TURKIYE", "TURKEY", "TR", "GBR", "DEU", "USA"
        };
        foreach (var konum in konumlar)
        {
            clean = Regex.Replace(clean, @"\b" + konum + @"\b", "", RegexOptions.IgnoreCase);
        }

        // Ticari unvan ve şube gibi ek kelimeleri kaldır
        string[] gurultuler = new[] {
            "SUBESI", "SUBE", "MERKEZ", "ISYERI", "LIMIT", "HESAP", "KART", "TARIH", 
            "ISLEM", "POS", "SHP", "A.S.", "AS", "LTD", "STI", "SIRKETI", "TICARET", "TIC", "SANAYI", "SAN"
        };
        foreach (var gurultu in gurultuler)
        {
            clean = Regex.Replace(clean, @"\b" + gurultu + @"\b", "", RegexOptions.IgnoreCase);
        }

        // Fazla boşlukları ve kenardaki geçersiz karakterleri temizle
        clean = Regex.Replace(clean, @"\s+", " ");
        clean = Regex.Replace(clean, @"^[^\p{L}\p{N}]+|[^\p{L}\p{N}]+$", ""); 

        return clean.Trim();
    }

    private string NormalizeMetin(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        return text.ToUpperInvariant()
            .Replace("İ", "I")
            .Replace("ı", "I")
            .Replace("Ş", "S")
            .Replace("ş", "S")
            .Replace("Ç", "C")
            .Replace("ç", "C")
            .Replace("Ğ", "G")
            .Replace("ğ", "G")
            .Replace("Ö", "O")
            .Replace("ö", "O")
            .Replace("Ü", "U")
            .Replace("ü", "U");
    }

    private string ToTitleCase(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(text.ToLower());
    }

    private string AutoClassifyCategory(string aramaMetni)
    {
        // Banka Kesintileri ve Fatura Faizleri (En öncelikli)
        if (MatchesAny(aramaMetni, "FAIZ", "GECIKME", "KKDF", "BSMV", "HAVALE", "EFT", "ISLETIM", "UCRET", "VERGI", "KESINTI", "MASRAF", "KOMISYON"))
            return "Banka Kesintileri";

        // Sektör kelimelerine göre sınıflandır
        if (MatchesAny(aramaMetni, "KEBAP", "DONER", "PIDE", "BURGER", "PIZZA", "CAFE", "KAFE", "KAHVE", "COFFE", "RESTORAN", "RESTAURANT", "LOKANTA", "BAKLAVA", "PASTANE", "BOREK", "LAHMACUN", "GIDA", "YEMEK", "KOKOREC", "TOST", "KANTIN", "DONUT", "MUTFAK"))
            return "Yeme İçme";

        if (MatchesAny(aramaMetni, "ECZANE", "HASTANE", "KLINIK", "OPTIK", "TIP", "SAGLIK", "MEDIKAL", "DOKTOR", "DIS", "HEKIM", "ILAC", "POLIKLINIK"))
            return "Sağlık";

        if (MatchesAny(aramaMetni, "TAKSI", "UBER", "METRO", "OTOBUS", "YAKIT", "PETROL", "SHELL", "OPET", "BP", "AYGAZ", "BILET", "FLY", "FLYPGS", "THY", "KARGO", "PTT", "SURAT", "ARAS", "YURTICI", "MNG", "KARAYOL", "OTOPARK", "HGS", "OGS", "TRANSFER", "TURIZM"))
            return "Ulaşım";

        if (MatchesAny(aramaMetni, "AVM", "MAGAZA", "GIYIM", "TEKSTIL", "AYAKKABI", "BUTIK", "AKSESUAR", "SARRAF", "KUYUMCU", "SAAT", "MARKET", "MGROS", "MIGROS", "A101", "BIM", "SOK", "CARREFOUR", "GROSERI", "TEKEL", "MANAV", "KASAP", "HEPSIBURADA", "TRENDYOL", "N11", "AMAZON", "CICEKSEPETI", "KOCTAS", "IKEA", "BAUHAUS"))
            return "Alışveriş";

        if (MatchesAny(aramaMetni, "ENERJISA", "IGDAS", "ISKI", "TURKCELL", "VODAFONE", "TELEKOM", "FATURA", "ODEME", "ELEKTRIK", "SU", "DOGALGAZ", "INTERNET", "TVBU", "DIGITURK", "DSMART", "KABLO", "TELEFON"))
            return "Faturalar";

        if (MatchesAny(aramaMetni, "BERBER", "KUAFOR", "KISISEL", "BAKIM", "GUZELLIK", "SALONU", "PARFUM", "COSMETIC", "KOZMETIK"))
            return "Kişisel Bakım";

        if (MatchesAny(aramaMetni, "SINEMA", "TIYATRO", "OYUN", "NETFLIX", "SPOTIFY", "ABONELIK", "KONSER", "ETKINLIK", "MUZE", "KITAP", "KIRTASIYE", "BILETIX", "STEAM", "EPIC", "PLAYSTATION", "XBOX", "PUBG"))
            return "Eğlence";

        return "Diğer";
    }

    private bool MatchesAny(string text, params string[] keywords)
    {
        foreach (var kw in keywords)
        {
            if (text.Contains(kw)) return true;
        }
        return false;
    }

    private string GetLogoUrl(string domain, string kategori)
    {
        if (string.IsNullOrEmpty(domain))
        {
            // Eşleşme olmadığında kategoriye göre premium düz renkli Icons8 ikonları ata (Arayüzde boş kalmaması için)
            return kategori switch
            {
                "Sağlık" => "https://img.icons8.com/color/96/health-book.png",
                "Yeme İçme" => "https://img.icons8.com/color/96/restaurant.png",
                "Ulaşım" => "https://img.icons8.com/color/96/car.png",
                "Alışveriş" => "https://img.icons8.com/color/96/shopping-bag.png",
                "Market" => "https://img.icons8.com/color/96/ingredients.png",
                "Faturalar" => "https://img.icons8.com/color/96/bill.png",
                "Banka Kesintileri" => "https://img.icons8.com/color/96/bank.png",
                "Kargo" => "https://img.icons8.com/color/96/delivery-box.png",
                "Kişisel Bakım" => "https://img.icons8.com/color/96/barbershop.png",
                "Eğlence" => "https://img.icons8.com/color/96/controller.png",
                "Maaş" => "https://img.icons8.com/color/96/money-bag.png",
                "Ek Gelir" => "https://img.icons8.com/color/96/refund.png",
                _ => "https://img.icons8.com/color/96/help.png"
            };
        }

        // Önbellek kontrolü
        lock (_cacheLock)
        {
            if (_logoCache.TryGetValue(domain, out var cachedUrl))
            {
                return cachedUrl;
            }
        }

        // Önbellekte yoksa, geçici olarak anında çalışan Google Favicon'u dön (şekil bozukluğunu engellemek için)
        // Ve arka planda Clearbit kontrolünü başlat
        string defaultUrl = $"https://www.google.com/s2/favicons?domain={domain}&sz=64";
        
        lock (_cacheLock)
        {
            _logoCache[domain] = defaultUrl;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                // Clearbit URL'i kontrol et
                string clearbitUrl = $"https://logo.clearbit.com/{domain}";
                
                using var request = new HttpRequestMessage(HttpMethod.Head, clearbitUrl);
                using var response = await _httpClient.SendAsync(request);
                
                if (response.IsSuccessStatusCode)
                {
                    lock (_cacheLock)
                    {
                        _logoCache[domain] = clearbitUrl;
                    }
                    YerelCacheKaydet();
                }
                else
                {
                    // Clearbit başarısızsa, DuckDuckGo veya Google'ı kalıcı olarak kaydet
                    string ddgUrl = $"https://icons.duckduckgo.com/ip3/{domain}.ico";
                    lock (_cacheLock)
                    {
                        _logoCache[domain] = ddgUrl;
                    }
                    YerelCacheKaydet();
                }
            }
            catch
            {
                // Hata durumunda zaten varsayılan atanmış olarak kalır, cache'i kalıcı yapmayız ki sonra tekrar denensin
            }
        });

        return defaultUrl;
    }
}
