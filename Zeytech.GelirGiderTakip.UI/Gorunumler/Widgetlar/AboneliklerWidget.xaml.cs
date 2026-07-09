using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class AboneliklerWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    // Platform logo renkleri
    private static readonly Dictionary<string, string> PlatformRenkleri = new(StringComparer.OrdinalIgnoreCase)
    {
        { "netflix", "#E50914" }, { "spotify", "#16A34A" }, { "youtube", "#FF0000" },
        { "amazon", "#D97706" }, { "apple", "#555555" }, { "disney", "#113CCF" },
        { "hbo", "#B72BF8" }, { "twitch", "#9146FF" }, { "github", "#24292E" },
        { "microsoft", "#00A4EF" }, { "google", "#4285F4" }, { "adobe", "#FF0000" },
        { "dropbox", "#0061FF" }, { "slack", "#4A154B" }, { "zoom", "#2D8CFF" },
        { "chatgpt", "#10A37F" }, { "openai", "#10A37F" }, { "exxen", "#D97706" },
        { "gain", "#EA580C" }, { "blutv", "#0052CC" }, { "tabii", "#EA580C" },
        { "turkcell", "#D97706" }, { "vodafone", "#E60000" }, { "türk telekom", "#0054A6" },
        { "icloud", "#3693F5" }, { "notion", "#000000" }, { "figma", "#F24E1E" },
        { "canva", "#00C4CC" }, { "steam", "#1B2838" }, { "playstation", "#003087" },
        { "xbox", "#107C10" }, { "nintendo", "#E60012" },
    };

    private static readonly string[] VarsayilanRenkler = { "#4F46E5", "#DB2777", "#0D9488", "#D97706", "#7C3AED", "#0891B2", "#E11D48" };

    public AboneliklerWidget()
    {
        InitializeComponent();
    }

    public AboneliklerWidget(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;

        if (Application.Current is App app && app.ServiceProvider != null)
        {
            _dbContext = app.ServiceProvider.GetRequiredService<FinansDbBaglami>();
            VerileriYukle();
        }
    }

    private string PlatformRengiGetir(string abonelikAdi)
    {
        foreach (var kvp in PlatformRenkleri)
        {
            if (abonelikAdi.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
                return kvp.Value;
        }
        // Varsayılan: ismin hash değerine göre renk seç
        int idx = Math.Abs(abonelikAdi.GetHashCode()) % VarsayilanRenkler.Length;
        return VarsayilanRenkler[idx];
    }

    private string LogoHarfGetir(string abonelikAdi)
    {
        if (string.IsNullOrWhiteSpace(abonelikAdi)) return "?";
        // İlk 2 harfi büyük olarak döndür
        return abonelikAdi.Length >= 2 
            ? abonelikAdi.Substring(0, 2).ToUpperInvariant() 
            : abonelikAdi.Substring(0, 1).ToUpperInvariant();
    }

    private string IkonGetir(string abonelikAdi)
    {
        var ad = abonelikAdi.ToLowerInvariant();
        if (ad.Contains("netflix")) return "Netflix";
        if (ad.Contains("spotify")) return "Spotify";
        if (ad.Contains("youtube")) return "Youtube";
        if (ad.Contains("amazon")) return "Amazon";
        if (ad.Contains("apple")) return "Apple";
        if (ad.Contains("github")) return "Github";
        if (ad.Contains("microsoft")) return "Microsoft";
        if (ad.Contains("google")) return "Google";
        if (ad.Contains("dropbox")) return "Dropbox";
        if (ad.Contains("slack")) return "Slack";
        if (ad.Contains("twitch")) return "Twitch";
        if (ad.Contains("steam")) return "Steam";
        if (ad.Contains("playstation")) return "SonyPlaystation";
        return ""; // Boş ise harf gösterilecek
    }

    public void VerileriYukle()
    {
        if (_dbContext == null) return;

        try
        {
            var bugun = DateTime.Today;
            var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
            var aySonu = ayBasi.AddMonths(1).AddDays(-1);

            var tumAbonelikler = _dbContext.Abonelikler
                .Include(a => a.ParaBirimi)
                .Where(a => a.Aktifmi && a.OlusturanId == _kullaniciId)
                .OrderBy(a => a.SonrakiOdemeTarihi)
                .ToList();

            AbonelikSayisiText.Text = $"{tumAbonelikler.Count} aktif abonelik";

            // Toplam aylık maliyet
            decimal toplamAylik = tumAbonelikler.Sum(a => a.Tutar);
            ToplamAylikText.Text = $"₺{toplamAylik:N0}/ay";

            // Bu ay ödenecek
            var buAyOdenecekler = tumAbonelikler
                .Where(a => a.SonrakiOdemeTarihi >= ayBasi && a.SonrakiOdemeTarihi <= aySonu)
                .ToList();
            decimal buAyToplam = buAyOdenecekler.Sum(a => a.Tutar);
            BuAyOdenecekText.Text = $"₺{buAyToplam:N0}";

            // Sonraki ödeme
            var sonrakiOdeme = tumAbonelikler
                .Where(a => a.SonrakiOdemeTarihi >= bugun)
                .OrderBy(a => a.SonrakiOdemeTarihi)
                .FirstOrDefault();
            SonrakiOdemeText.Text = sonrakiOdeme != null 
                ? sonrakiOdeme.SonrakiOdemeTarihi.ToString("dd MMM") 
                : "-";

            var yaklasanAbonelikler = tumAbonelikler
                .Where(a => a.SonrakiOdemeTarihi >= bugun)
                .Take(6)
                .Select(a =>
                {
                    int kalanGun = (a.SonrakiOdemeTarihi.Date - bugun).Days;
                    string tarihDurum;
                    string durumArkaPlan;
                    string durumYaziRenk;

                    if (kalanGun == 0) { tarihDurum = "BUGÜN"; durumArkaPlan = "#FEE2E2"; durumYaziRenk = "#DC2626"; }
                    else if (kalanGun <= 3) { tarihDurum = $"{kalanGun} GÜN"; durumArkaPlan = "#FEF3C7"; durumYaziRenk = "#D97706"; }
                    else if (kalanGun <= 7) { tarihDurum = $"{kalanGun} GÜN"; durumArkaPlan = "#DBEAFE"; durumYaziRenk = "#2563EB"; }
                    else { tarihDurum = $"{kalanGun} GÜN"; durumArkaPlan = "#F1F5F9"; durumYaziRenk = "#64748B"; }

                    var renk = PlatformRengiGetir(a.Ad);
                    var ikon = IkonGetir(a.Ad);

                    return new
                    {
                        Ad = a.Ad,
                        TutarStr = $"{a.Tutar:N2} {a.ParaBirimi?.Sembol ?? "₺"}",
                        TarihDurumStr = tarihDurum,
                        PeriyotStr = a.SonrakiOdemeTarihi.ToString("dd MMM yyyy"),
                        PeriyotKisaStr = "/ ay",
                        LogoHarf = string.IsNullOrEmpty(ikon) ? LogoHarfGetir(a.Ad) : "",
                        LogoIkon = ikon,
                        LogoIkonGoster = !string.IsNullOrEmpty(ikon) ? Visibility.Visible : Visibility.Collapsed,
                        LogoHarfGoster = string.IsNullOrEmpty(ikon) ? Visibility.Visible : Visibility.Collapsed,
                        LogoArkaPlan = new SolidColorBrush((Color)ColorConverter.ConvertFromString(renk)),
                        DurumArkaPlan = new SolidColorBrush((Color)ColorConverter.ConvertFromString(durumArkaPlan)),
                        DurumYaziRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString(durumYaziRenk)),
                    };
                })
                .ToList();

            if (yaklasanAbonelikler.Any())
            {
                AboneliklerItemsControl.ItemsSource = yaklasanAbonelikler;
                AboneliklerItemsControl.Visibility = Visibility.Visible;
                BosListeMesaji.Visibility = Visibility.Collapsed;
            }
            else
            {
                AboneliklerItemsControl.Visibility = Visibility.Collapsed;
                BosListeMesaji.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "AboneliklerWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("Abonelikler");
        }
    }
}
