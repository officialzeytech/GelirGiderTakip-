using System.Windows;
using System.Windows.Input;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.UI.Servisler;
using Zeytech.GelirGiderTakip.Raporlar.Servisler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System.IO;
using System.Diagnostics;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class RaporlarPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly HtmlRaporServisi _htmlRaporServisi;
    private readonly ExcelRaporServisi _excelRaporServisi;
    private readonly WhatsappRaporServisi _whatsappRaporServisi;
    private readonly int _kullaniciId;

    public RaporlarPenceresi(int kullaniciId = 1)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        _htmlRaporServisi = new HtmlRaporServisi();
        _excelRaporServisi = new ExcelRaporServisi();
        _whatsappRaporServisi = new WhatsappRaporServisi();
    }

    private void BuAyButonu_Click(object sender, RoutedEventArgs e)
    {
        var bugun = DateTime.Now;
        BaslangicTarihiDatePicker.SelectedDate = new DateTime(bugun.Year, bugun.Month, 1);
        BitisTarihiDatePicker.SelectedDate = new DateTime(bugun.Year, bugun.Month, DateTime.DaysInMonth(bugun.Year, bugun.Month));
    }

    private void GecenAyButonu_Click(object sender, RoutedEventArgs e)
    {
        var gecenAy = DateTime.Now.AddMonths(-1);
        BaslangicTarihiDatePicker.SelectedDate = new DateTime(gecenAy.Year, gecenAy.Month, 1);
        BitisTarihiDatePicker.SelectedDate = new DateTime(gecenAy.Year, gecenAy.Month, DateTime.DaysInMonth(gecenAy.Year, gecenAy.Month));
    }

    private void BuYilButonu_Click(object sender, RoutedEventArgs e)
    {
        var bugun = DateTime.Now;
        BaslangicTarihiDatePicker.SelectedDate = new DateTime(bugun.Year, 1, 1);
        BitisTarihiDatePicker.SelectedDate = new DateTime(bugun.Year, 12, 31);
    }

    private void TumuButonu_Click(object sender, RoutedEventArgs e)
    {
        BaslangicTarihiDatePicker.SelectedDate = null;
        BitisTarihiDatePicker.SelectedDate = null;
    }

    private async void HtmlRaporKart_Click(object sender, MouseButtonEventArgs e)
    {
        await HtmlRaporOlusturAsync();
    }

    private async void ExcelRaporKart_Click(object sender, MouseButtonEventArgs e)
    {
        await ExcelRaporOlusturAsync();
    }

    private async void WhatsappRaporKart_Click(object sender, MouseButtonEventArgs e)
    {
        await WhatsappRaporOlusturAsync();
    }

    private async Task HtmlRaporOlusturAsync()
    {
        try
        {
            YukleniyorMetni.Text = "Veriler Çekiliyor...\nLütfen Bekleyin";
            YukleniyorKatmani.Visibility = Visibility.Visible;

            // İşlemleri al
            var islemler = await IslemleriGetirAsync();
            YukleniyorKatmani.Visibility = Visibility.Collapsed;

            if (islemler.Count == 0)
            {
                UIYardimcisi.HataGoster("Seçilen tarih aralığında işlem bulunamadı!", "Uyarı");
                return;
            }

            // Dosya kaydet dialog'u
            var saveDialog = new SaveFileDialog
            {
                Filter = "HTML Dosyası (*.html)|*.html",
                FileName = $"{DateTime.Now:dd.MM.yyyy} gelir gider raporu.html",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (saveDialog.ShowDialog() == true)
            {
                YukleniyorMetni.Text = "HTML Raporu Hazırlanıyor...\nLütfen Bekleyin";
                YukleniyorKatmani.Visibility = Visibility.Visible;

                var dosyaAdi = saveDialog.FileName;
                var baslangic = BaslangicTarihiDatePicker.SelectedDate;
                var bitis = BitisTarihiDatePicker.SelectedDate;

                // --- Logo Mantığı ---
                string logoYolu = "";
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                
                // 1. Rapor Logosu
                var logoKlasor = Path.Combine(appData, "Zeytech.GelirGiderTakip", "RaporLogosu");
                if (Directory.Exists(logoKlasor))
                {
                    logoYolu = Directory.GetFiles(logoKlasor, $"logo_{_kullaniciId}.*").FirstOrDefault() ?? "";
                }

                // 2. Profil Resmi
                if (string.IsNullOrEmpty(logoYolu) || !File.Exists(logoYolu))
                {
                    var profilKlasor = Path.Combine(appData, "Zeytech.GelirGiderTakip", "ProfilResimleri");
                    if (Directory.Exists(profilKlasor))
                    {
                        logoYolu = Directory.GetFiles(profilKlasor, $"profil_{_kullaniciId}.*").FirstOrDefault() ?? "";
                    }
                }

                // 3. Uygulama Logosu Varsayılan
                if (string.IsNullOrEmpty(logoYolu) || !File.Exists(logoYolu))
                {
                    var appLogo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                    if (File.Exists(appLogo)) logoYolu = appLogo;
                }

                // Raporlayan Kullanıcı ---
                string raporlayanAdi = "Bilinmiyor";
                var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
                if (kullanici != null)
                {
                    raporlayanAdi = !string.IsNullOrWhiteSpace(kullanici.TamAd) ? kullanici.TamAd : (kullanici.KullaniciAdi ?? "Bilinmiyor");
                }

                // Raporu asenkron oluştur
                await Task.Run(() => 
                {
                    _htmlRaporServisi.IslemRaporuOlustur(
                        islemler,
                        dosyaAdi,
                        logoYolu,
                        raporlayanAdi,
                        baslangic,
                        bitis
                    );
                });

                YukleniyorKatmani.Visibility = Visibility.Collapsed;

                if (UIYardimcisi.SoruSor("Rapor başarıyla oluşturuldu. Şimdi açmak ister misiniz?", "Başarılı"))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo { FileName = dosyaAdi, UseShellExecute = true });
                    }
                    catch (Exception ex)
                    {
                        Serilog.Log.Error(ex, "HTML dosyası açılamadı");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            YukleniyorKatmani.Visibility = Visibility.Collapsed;
            Serilog.Log.Error(ex, "HTML raporu oluşturulurken hata oluştu");
            UIYardimcisi.HataGoster("Rapor oluşturulurken bir hata oluştu: " + ex.Message, "Hata");
        }
    }



    private async Task ExcelRaporOlusturAsync()
    {
        try
        {
            YukleniyorMetni.Text = "Veriler Çekiliyor...\nLütfen Bekleyin";
            YukleniyorKatmani.Visibility = Visibility.Visible;

            // İşlemleri al
            var islemler = await IslemleriGetirAsync();
            YukleniyorKatmani.Visibility = Visibility.Collapsed;

            if (islemler.Count == 0)
            {
                UIYardimcisi.HataGoster("Seçilen tarih aralığında işlem bulunamadı!", "Uyarı");
                return;
            }

            // Dosya kaydet dialog'u
            var saveDialog = new SaveFileDialog
            {
                Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
                FileName = $"{DateTime.Now:dd.MM.yyyy} gelir gider raporu.xlsx",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (saveDialog.ShowDialog() == true)
            {
                YukleniyorMetni.Text = "Excel Raporu Hazırlanıyor...\nLütfen Bekleyin";
                YukleniyorKatmani.Visibility = Visibility.Visible;

                var dosyaAdi = saveDialog.FileName;
                var baslangic = BaslangicTarihiDatePicker.SelectedDate;
                var bitis = BitisTarihiDatePicker.SelectedDate;

                // --- Raporlayan Kullanıcı ---
                string raporlayanAdi = "Bilinmiyor";
                var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
                if (kullanici != null)
                {
                    raporlayanAdi = !string.IsNullOrWhiteSpace(kullanici.TamAd) ? kullanici.TamAd : kullanici.KullaniciAdi;
                }

                // Raporu asenkron oluştur
                await Task.Run(() => 
                {
                    _excelRaporServisi.IslemRaporuOlustur(
                        islemler,
                        dosyaAdi,
                        raporlayanAdi,
                        baslangic,
                        bitis);
                });

                YukleniyorKatmani.Visibility = Visibility.Collapsed;

                bool onay = UIYardimcisi.SoruSor($"Excel raporu başarıyla oluşturuldu!\n\n{dosyaAdi}\n\nDosyayı açmak ister misiniz?", "Başarılı");

                if (onay)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = dosyaAdi,
                        UseShellExecute = true
                    });
                }
            }
        }
        catch (Exception ex)
        {
            YukleniyorKatmani.Visibility = Visibility.Collapsed;
            UIYardimcisi.HataGoster($"Excel oluşturulurken hata: {ex.Message}");
        }
    }

    private async Task WhatsappRaporOlusturAsync()
    {
        try
        {
            YukleniyorMetni.Text = "Veriler Çekiliyor...\nLütfen Bekleyin";
            YukleniyorKatmani.Visibility = Visibility.Visible;

            // İşlemleri al
            var islemler = await IslemleriGetirAsync();
            YukleniyorKatmani.Visibility = Visibility.Collapsed;

            if (islemler.Count == 0)
            {
                UIYardimcisi.HataGoster("Seçilen tarih aralığında işlem bulunamadı!", "Uyarı");
                return;
            }

            // Raporlayan Kullanıcı
            string raporlayanAdi = "Bilinmiyor";
            var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
            if (kullanici != null)
            {
                raporlayanAdi = !string.IsNullOrWhiteSpace(kullanici.TamAd) ? kullanici.TamAd : (kullanici.KullaniciAdi ?? "Bilinmiyor");
            }

            var baslangic = BaslangicTarihiDatePicker.SelectedDate;
            var bitis = BitisTarihiDatePicker.SelectedDate;

            // WhatsApp özet metnini oluştur
            string mesaj = _whatsappRaporServisi.IslemRaporuOlustur(islemler, raporlayanAdi, baslangic, bitis);

            string url = $"https://api.whatsapp.com/send?text={Uri.EscapeDataString(mesaj)}";
            
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            YukleniyorKatmani.Visibility = Visibility.Collapsed;
            UIYardimcisi.HataGoster($"WhatsApp raporu oluşturulurken hata: {ex.Message}");
        }
    }

    private async Task<List<Zeytech.GelirGiderTakip.Cekirdek.Modeller.Islem>> IslemleriGetirAsync()
    {
        var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
        bool isAdmin = kullanici?.Rol == "Admin" || kullanici?.Rol == "Yonetici";

        var query = _dbContext.Islemler
            .Include(i => i.Kategori)
            .Include(i => i.Kasa)
            .Include(i => i.ParaBirimi)
            .AsQueryable();

        if (!isAdmin)
        {
            query = query.Where(i => i.OlusturanId == _kullaniciId);
        }

        // Tarih filtresi uygula
        if (BaslangicTarihiDatePicker.SelectedDate.HasValue)
        {
            var baslangic = BaslangicTarihiDatePicker.SelectedDate.Value.Date;
            query = query.Where(i => i.IslemTarihi.Date >= baslangic);
        }

        if (BitisTarihiDatePicker.SelectedDate.HasValue)
        {
            var bitis = BitisTarihiDatePicker.SelectedDate.Value.Date;
            query = query.Where(i => i.IslemTarihi.Date <= bitis);
        }

        return await query.OrderByDescending(i => i.IslemTarihi).ToListAsync();
    }



    private void GeriButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                this.DragMove();
            }
            catch { }
        }
    }

    private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
            MaximizeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.Fullscreen;
        }
        else
        {
            WindowState = WindowState.Maximized;
            MaximizeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.FullscreenExit;
        }
    }
}

