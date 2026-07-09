using PuppeteerSharp;
using PuppeteerSharp.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.Raporlar.Servisler;

public class PdfRaporServisi
{
    private string? FindInstalledBrowser()
    {
        var paths = new[]
        {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\Application\chrome.exe"),
            @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
            @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\Application\msedge.exe")
        };

        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }
        return null;
    }

    public async Task IslemRaporuOlusturAsync(
        List<Islem> islemler,
        string dosyaYolu,
        string? logoYolu = null,
        string raporlayanKullanici = "Bilinmiyor",
        DateTime? baslangicTarihi = null,
        DateTime? bitisTarihi = null,
        string sablonAdi = "Modern Kurumsal")
    {
        string tempHtmlPath = Path.Combine(Path.GetTempPath(), $"Zeytech_Temp_Report_{Guid.NewGuid()}.html");
        
        try
        {
            // 1. HTML Raporunu Geçici Dosyaya Yaz
            var htmlServisi = new HtmlRaporServisi();
            htmlServisi.IslemRaporuOlustur(
                islemler,
                tempHtmlPath,
                logoYolu,
                raporlayanKullanici,
                baslangicTarihi,
                bitisTarihi,
                sablonAdi
            );

            // 2. Tarayıcı Yolunu Bul veya İndir
            string? browserPath = FindInstalledBrowser();
            
            if (string.IsNullOrEmpty(browserPath))
            {
                // Sistemde tarayıcı bulunamazsa geçici klasöre Chromium indir
                var browserFetcher = new BrowserFetcher();
                var installedBrowser = await browserFetcher.DownloadAsync();
                browserPath = installedBrowser.GetExecutablePath();
            }

            // 3. Tarayıcıyı Başlat ve HTML'i Yükle
            var launchOptions = new LaunchOptions
            {
                Headless = true,
                ExecutablePath = browserPath
            };

            using var browser = await Puppeteer.LaunchAsync(launchOptions);
            using var page = await browser.NewPageAsync();
            
            // HTML dosyasını tarayıcıda aç
            await page.GoToAsync("file:///" + tempHtmlPath.Replace('\\', '/'));

            // 4. PDF Çıktısı Al
            var pdfOptions = new PdfOptions
            {
                Format = PaperFormat.A4,
                PrintBackground = true,
                MarginOptions = new MarginOptions
                {
                    Top = "10mm",
                    Bottom = "10mm",
                    Left = "10mm",
                    Right = "10mm"
                }
            };

            await page.PdfAsync(dosyaYolu, pdfOptions);
        }
        finally
        {
            // Geçici dosyayı temizle
            try
            {
                if (File.Exists(tempHtmlPath))
                {
                    File.Delete(tempHtmlPath);
                }
            }
            catch
            {
                // Temizlik hatası kritik değil
            }
        }
    }
}
