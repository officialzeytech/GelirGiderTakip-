using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class GirisPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;

    public GirisPenceresi()
    {
        InitializeComponent();
        
        // DbContext'i al
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        // Giriş yaparken yazılmaya başlanırsa hata vurgularını kaldır
        KullaniciAdiTextBox.TextChanged += (s, e) =>
        {
            KullaniciAdiTextBox.ClearValue(BorderBrushProperty);
            KullaniciAdiTextBox.ClearValue(BorderThicknessProperty);
        };
        SifrePasswordBox.PasswordChanged += (s, e) =>
        {
            SifrePasswordBox.ClearValue(BorderBrushProperty);
            SifrePasswordBox.ClearValue(BorderThicknessProperty);
        };
        SifreTextBox.TextChanged += (s, e) =>
        {
            SifreTextBox.ClearValue(BorderBrushProperty);
            SifreTextBox.ClearValue(BorderThicknessProperty);
        };

        // BeniHatirla kontrolü
        BeniHatirlaKontrolEt();

        // Arkaplan resmini yükle
        YukleArkaplanResmi();
    }

    private void BeniHatirlaKontrolEt()
    {
        try
        {
            var dosyaYolu = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip",
                "beni_hatirla.cfg"
            );

            if (File.Exists(dosyaYolu))
            {
                var kullaniciAdi = File.ReadAllText(dosyaYolu).Trim();
                if (!string.IsNullOrEmpty(kullaniciAdi))
                {
                    KullaniciAdiTextBox.Text = kullaniciAdi;
                    BeniHatirlaCheckBox.IsChecked = true;
                    // Şifre alanına odaklan
                    SifrePasswordBox.Focus();
                }
            }
        }
        catch { }
    }

    private void BeniHatirlaKaydet(string kullaniciAdi, bool beniHatirla)
    {
        try
        {
            var klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zeytech.GelirGiderTakip");
            Directory.CreateDirectory(klasor);
            var dosyaYolu = Path.Combine(klasor, "beni_hatirla.cfg");

            if (beniHatirla)
            {
                File.WriteAllText(dosyaYolu, kullaniciAdi);
            }
            else
            {
                if (File.Exists(dosyaYolu))
                    File.Delete(dosyaYolu);
            }
        }
        catch { }
    }

    private void ShakeControl(FrameworkElement element)
    {
        var transform = new TranslateTransform();
        element.RenderTransform = transform;
        element.RenderTransformOrigin = new Point(0.5, 0.5);

        var animation = new DoubleAnimation
        {
            From = 0,
            To = 10,
            Duration = TimeSpan.FromMilliseconds(80),
            AutoReverse = true,
            RepeatBehavior = new RepeatBehavior(3)
        };

        transform.BeginAnimation(TranslateTransform.XProperty, animation);
    }

    private void GirisButonu_Click(object sender, RoutedEventArgs e)
    {
        GirisYap();
    }

    private void SifrePasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            GirisYap();
        }
    }

    private void GirisYap()
    {
        HataMesajiBorder.Visibility = Visibility.Collapsed;

        // Eski vurguları temizle
        KullaniciAdiTextBox.ClearValue(BorderBrushProperty);
        KullaniciAdiTextBox.ClearValue(BorderThicknessProperty);
        SifrePasswordBox.ClearValue(BorderBrushProperty);
        SifrePasswordBox.ClearValue(BorderThicknessProperty);
        SifreTextBox.ClearValue(BorderBrushProperty);
        SifreTextBox.ClearValue(BorderThicknessProperty);

        var kullaniciAdi = KullaniciAdiTextBox.Text.Trim();
        var sifre = SifrePasswordBox.Password;

        // Validasyon
        if (string.IsNullOrWhiteSpace(kullaniciAdi))
        {
            HataGoster("Lütfen kullanıcı adı girin.");
            KullaniciAdiTextBox.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
            KullaniciAdiTextBox.BorderThickness = new Thickness(1.5);
            ShakeControl(KullaniciAdiTextBox);
            return;
        }

        if (string.IsNullOrWhiteSpace(sifre))
        {
            HataGoster("Lütfen şifre girin.");
            var activeBox = SifrePasswordBox.Visibility == Visibility.Visible ? (Control)SifrePasswordBox : SifreTextBox;
            activeBox.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
            activeBox.BorderThickness = new Thickness(1.5);
            ShakeControl(activeBox);
            return;
        }

        try
        {
            // Kullanıcıyı bul
            var kullanici = _dbContext.Kullanicilar
                .FirstOrDefault(k => k.KullaniciAdi == kullaniciAdi && k.Aktifmi);

            if (kullanici != null)
            {
                if (!SifrelemeYardimcisi.SifreDogrula(sifre, kullanici.SifreHash))
                {
                    // Belki eski düz metin şifredir? Kontrol edelim.
                    if (kullanici.SifreHash == sifre)
                    {
                        // Evet, eski düz metin şifre. Bunu anında güvenli Hash ile değiştirelim. (Migration)
                        kullanici.SifreHash = SifrelemeYardimcisi.HashSifre(sifre);
                    }
                    else
                    {
                        kullanici = null; // Şifre hatalı
                    }
                }
            }

            if (kullanici == null)
            {
                HataGoster("Kullanıcı adı veya şifre hatalı!");
                
                KullaniciAdiTextBox.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
                KullaniciAdiTextBox.BorderThickness = new Thickness(1.5);
                ShakeControl(KullaniciAdiTextBox);

                var activeBox = SifrePasswordBox.Visibility == Visibility.Visible ? (Control)SifrePasswordBox : SifreTextBox;
                activeBox.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
                activeBox.BorderThickness = new Thickness(1.5);
                ShakeControl(activeBox);
                return;
            }

            // Son giriş tarihini güncelle
            kullanici.SonGirisTarihi = DateTime.Now;
            kullanici.BeniHatirla = BeniHatirlaCheckBox.IsChecked ?? false;
            _dbContext.SaveChanges();

            // Garantör Seeding: Kullanıcının hiç kasası veya kategorisi yoksa varsayılanları ekle
            VarsayilanVerileriSeedEt(kullanici.Id);

            // Beni Hatırla durumunu kaydet
            BeniHatirlaKaydet(kullanici.KullaniciAdi, BeniHatirlaCheckBox.IsChecked ?? false);

            // Ana pencereyi aç
            var anaPencere = new AnaPencere(kullanici.Id);
            
            // ML.NET Kategori modelini arka planda eğit
            _ = Zeytech.GelirGiderTakip.UI.Servisler.MakineOgrenmesiServisi.Instance.ModeliEgitAsync(_dbContext, kullanici.Id);

            anaPencere.Show();
            this.Close();
        }
        catch (Exception ex)
        {
            HataGoster($"Giriş sırasında hata oluştu: {ex.Message}");
        }
    }

    private void HataGoster(string mesaj)
    {
        HataMesajiTextBlock.Text = mesaj;
        HataMesajiBorder.Visibility = Visibility.Visible;
    }

    private void KapatButonu_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void SimgeDurumuButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = WindowState.Minimized;
    }

    private void Pencere_Sube_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            var element = e.OriginalSource as DependencyObject;
            while (element != null)
            {
                if (element is Button || element is TextBox || element is PasswordBox || element is CheckBox)
                    return;
                element = VisualTreeHelper.GetParent(element);
            }
            this.DragMove();
        }
    }

    private void SifreyiGosterCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        var goster = SifreyiGosterCheckBox.IsChecked ?? false;
        
        if (goster)
        {
            // PasswordBox'tan TextBox'a geç
            SifreTextBox.Text = SifrePasswordBox.Password;
            SifrePasswordBox.Visibility = Visibility.Collapsed;
            SifreTextBox.Visibility = Visibility.Visible;
            SifreTextBox.Focus();
        }
        else
        {
            // TextBox'tan PasswordBox'a geç
            SifrePasswordBox.Password = SifreTextBox.Text;
            SifreTextBox.Visibility = Visibility.Collapsed;
            SifrePasswordBox.Visibility = Visibility.Visible;
            SifrePasswordBox.Focus();
        }
    }

    private void SifrePasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        // PasswordBox değiştiğinde TextBox'ı senkronize et
        if (SifrePasswordBox.Visibility == Visibility.Visible)
        {
            SifreTextBox.Text = SifrePasswordBox.Password;
        }
        
        // Şifre ipucunu gizle/göster
        if (SifreHintTextBlock != null)
        {
            SifreHintTextBlock.Visibility = string.IsNullOrEmpty(SifrePasswordBox.Password) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void SifreTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // TextBox değiştiğinde PasswordBox'ı senkronize et
        if (SifreTextBox.Visibility == Visibility.Visible)
        {
            SifrePasswordBox.Password = SifreTextBox.Text;
        }

        // Şifre ipucunu gizle/göster
        if (SifreHintTextBlock != null)
        {
            SifreHintTextBlock.Visibility = string.IsNullOrEmpty(SifreTextBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void SifreTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            GirisYap();
        }
    }

    private void HesapOlustur_Click(object sender, RoutedEventArgs e)
    {
        var kayitPenceresi = new KayitPenceresi();
        kayitPenceresi.ShowDialog();
        
        // Kayıt başarılıysa kullanıcı adını doldur
        if (!string.IsNullOrEmpty(kayitPenceresi.YeniKullaniciAdi))
        {
            KullaniciAdiTextBox.Text = kayitPenceresi.YeniKullaniciAdi;
            SifrePasswordBox.Focus();
        }
    }

    private void YukleArkaplanResmi()
    {
        try
        {
            string brainPath = @"C:\Users\MÜKERREM\.gemini\antigravity\brain\00079395-b059-4600-a337-4b6288e6d6ee\media__1781696157736.png";
            string baseAssetsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            string localPath = Path.Combine(baseAssetsDir, "login_bg.png");
            string sourceAssetsDir = @"f:\proğramlama denemelerim\Excel uygulama denemesi\Zeytech.GelirGiderTakip.UI\Assets";
            string sourcePath = Path.Combine(sourceAssetsDir, "login_bg.png");

            if (File.Exists(brainPath))
            {
                // Çıktı klasörünü oluştur
                Directory.CreateDirectory(baseAssetsDir);
                File.Copy(brainPath, localPath, true);

                // Proje kaynak klasörüne kopyala (kalıcı olması için)
                if (Directory.Exists(sourceAssetsDir))
                {
                    File.Copy(brainPath, sourcePath, true);
                }
            }

            string imageToLoad = null;
            if (File.Exists(localPath)) imageToLoad = localPath;
            else if (File.Exists(sourcePath)) imageToLoad = sourcePath;
            else if (File.Exists(brainPath)) imageToLoad = brainPath;

            if (imageToLoad != null)
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(imageToLoad);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                ArkaplanImage.Source = bitmap;
            }
        }
        catch (Exception)
        {
            // Arayüz yüklenmesini engellememesi için sessizce yut
        }
    }

    private void VarsayilanVerileriSeedEt(int kullaniciId)
    {
        try
        {
            // Kasa Kontrolü (Aktif hiç kasası yoksa Nakit Cüzdan ekle)
            if (!_dbContext.Kasalar.Any(k => k.OlusturanId == kullaniciId && k.Aktifmi))
            {
                var varsayilanKasa = new Kasa
                {
                    Ad = "Nakit Cüzdan",
                    Turu = "Nakit / Cüzdan",
                    OlusturanId = kullaniciId,
                    OlusturmaTarihi = DateTime.Now,
                    Aktifmi = true
                };
                _dbContext.Kasalar.Add(varsayilanKasa);
                _dbContext.SaveChanges();
            }

            // Kategori Kontrolü (Aktif hiç kategorisi yoksa standart kategorileri ekle)
            if (!_dbContext.Kategoriler.Any(k => k.OlusturanId == kullaniciId && k.Aktifmi))
            {
                var varsayilanKategoriler = new[]
                {
                    ("Maaş", "Gelir", "#4CAF50"),
                    ("Ek Gelir", "Gelir", "#8BC34A"),
                    ("Market", "Gider", "#FF9800"),
                    ("Kira", "Gider", "#F44336"),
                    ("Faturalar", "Gider", "#E91E63"),
                    ("Ulaşım", "Gider", "#9C27B0"),
                    ("Eğlence", "Gider", "#3F51B5"),
                    ("Sağlık", "Gider", "#00BCD4"),
                    ("Yatırım", "Gelir", "#009688"),
                    ("Eğitim", "Gider", "#795548"),
                    ("Yemek", "Gider", "#FF5722"),
                };

                foreach (var (ad, tur, renk) in varsayilanKategoriler)
                {
                    _dbContext.Kategoriler.Add(new Kategori
                    {
                        Ad = ad,
                        Tur = tur,
                        RenkKodu = renk,
                        Aktifmi = true,
                        OlusturanId = kullaniciId,
                        OlusturmaTarihi = DateTime.Now
                    });
                }
                _dbContext.SaveChanges();
            }
        }
        catch (Exception ex)
        {
            // Hata durumunda uygulamanın açılmasını engellememek için sadece Serilog'a yaz
            Serilog.Log.Error(ex, "Varsayılan kullanıcı verileri seed edilirken hata.");
        }
    }

    private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
    {
        if (this.WindowState == WindowState.Maximized)
        {
            this.WindowState = WindowState.Normal;
            MaximizeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.Fullscreen;
        }
        else
        {
            this.WindowState = WindowState.Maximized;
            MaximizeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.FullscreenExit;
        }
    }
}

