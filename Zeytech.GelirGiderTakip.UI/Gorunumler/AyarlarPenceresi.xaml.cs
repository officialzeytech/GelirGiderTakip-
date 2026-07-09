using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Microsoft.Extensions.DependencyInjection;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using System.IO;
using System.Linq;
using Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;
using System.Text.RegularExpressions;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using Serilog;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class AyarlarPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private string? _yeniProfilResmiYolu;
    private string? _yeniLogoYolu;

    public AyarlarPenceresi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!
                         .GetRequiredService<FinansDbBaglami>();
        VerileriYukle();
    }

    // â”€â”€â”€ YÜKLEME â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void VerileriYukle()
    {
        KategorileriYukle();
        KasalariYukle();
        ProfiliYukle();
        OtomatikYedekAyarlariniYukle();
        YedeklemeYollariniYukle();
    }

    private void ProfiliYukle()
    {
        var k = _dbContext.Kullanicilar.Find(_kullaniciId);
        if (k == null) return;

        KullaniciAdiTextBox.Text = k.KullaniciAdi;
        TamAdTextBox.Text        = k.TamAd;
        EpostaTextBox.Text       = k.Eposta;

        if (!string.IsNullOrEmpty(k.ProfilResmiYolu) && File.Exists(k.ProfilResmiYolu))
        {
            try
            {
                ProfilResmiBrush.ImageSource = GorselYukle(k.ProfilResmiYolu);
                VarsayilanIkon.Visibility    = Visibility.Collapsed;
            }
            catch (Exception ex) 
            { 
                Log.Warning(ex, "Profil resmi yüklenemedi."); 
                // Varsayılan logoyu göster
                try
                {
                    var uri = new Uri("pack://application:,,,/Assets/logo1.png");
                    ProfilResmiBrush.ImageSource = new System.Windows.Media.Imaging.BitmapImage(uri);
                    VarsayilanIkon.Visibility = Visibility.Collapsed;
                }
                catch { }
            }
        }
        else
        {
            // Varsayılan: logo1.png profil resmi olarak kullan
            try
            {
                var uri = new Uri("pack://application:,,,/Assets/logo1.png");
                ProfilResmiBrush.ImageSource = new System.Windows.Media.Imaging.BitmapImage(uri);
                VarsayilanIkon.Visibility = Visibility.Collapsed;
            }
            catch 
            {
                VarsayilanIkon.Visibility = Visibility.Visible;
            }
        }

        // Logoyu Yükle
        var logoKlasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zeytech.GelirGiderTakip", "RaporLogosu");
        if (Directory.Exists(logoKlasor))
        {
            var logoDosyasi = Directory.GetFiles(logoKlasor, $"logo_{_kullaniciId}.*").FirstOrDefault();
            if (logoDosyasi != null && File.Exists(logoDosyasi))
            {
                try
                {
                    RaporLogosuImage.Source = GorselYukle(logoDosyasi);
                    VarsayilanLogoIkon.Visibility = Visibility.Collapsed;
                }
                catch (Exception ex) 
                { 
                    Log.Warning(ex, "Rapor logosu yüklenemedi."); 
                }
            }
            else
            {
                // Varsayılan rapor logosu: logo1.png
                try
                {
                    var uri = new Uri("pack://application:,,,/Assets/logo1.png");
                    RaporLogosuImage.Source = new System.Windows.Media.Imaging.BitmapImage(uri);
                    VarsayilanLogoIkon.Visibility = Visibility.Collapsed;
                }
                catch { }
            }
        }
        else
        {
            // Varsayılan rapor logosu: logo1.png
            try
            {
                var uri = new Uri("pack://application:,,,/Assets/logo1.png");
                RaporLogosuImage.Source = new System.Windows.Media.Imaging.BitmapImage(uri);
                VarsayilanLogoIkon.Visibility = Visibility.Collapsed;
            }
            catch { }
        }
    }

    private void KategorileriYukle()
    {
        KategorilerStackPanel.Children.Clear();
        var adminId = _dbContext.Kullanicilar.Min(u => u.Id); // sistem kategorileri admin'e ait
        var list = _dbContext.Kategoriler
            .Where(k => k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
            .OrderBy(k => k.Tur).ThenBy(k => k.Ad).ToList();

        foreach (var kat in list)
            KategorilerStackPanel.Children.Add(KategoriKartiOlustur(kat));
    }

    private void KasalariYukle()
    {
        KasalarStackPanel.Children.Clear();
        var list = _dbContext.Kasalar
            .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
            .OrderBy(k => k.Ad).ToList();

        foreach (var kasa in list)
            KasalarStackPanel.Children.Add(KasaKartiOlustur(kasa));
    }

    // â”€â”€â”€ KARTLAR â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private Border KategoriKartiOlustur(Kategori kategori)
    {
        bool gelir = kategori.Tur == "Gelir";
        var border = new Border
        {
            Background      = new SolidColorBrush(gelir ? Color.FromRgb(240, 253, 244) : Color.FromRgb(255, 241, 242)),
            BorderBrush     = new SolidColorBrush(gelir ? Color.FromRgb(187, 247, 208) : Color.FromRgb(254, 205, 211)),
            BorderThickness = new Thickness(1),
            CornerRadius    = new CornerRadius(8),
            Padding         = new Thickness(12, 8, 8, 8),
            Margin          = new Thickness(0, 0, 0, 7)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text       = kategori.Ad,
            FontSize   = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(31, 41, 55))
        });
        sp.Children.Add(new TextBlock
        {
            Text       = kategori.Tur,
            FontSize   = 12,
            Foreground = gelir
                ? new SolidColorBrush(Color.FromRgb(5, 150, 105))
                : new SolidColorBrush(Color.FromRgb(220, 38, 38)),
            Margin     = new Thickness(0, 2, 0, 0)
        });

        Grid.SetColumn(sp, 0);
        grid.Children.Add(sp);

        var btn = new Button
        {
            Content = new PackIcon { Kind = PackIconKind.DeleteOutline, Width = 18, Height = 18,
                                     Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)) },
            Style   = (Style)FindResource("MaterialDesignIconButton"),
            Tag     = kategori,
            ToolTip = "Sil"
        };
        btn.Click += KategoriSil_Click;
        Grid.SetColumn(btn, 1);
        grid.Children.Add(btn);

        border.Child = grid;
        return border;
    }

    private Border KasaKartiOlustur(Kasa kasa)
    {
        var border = new Border
        {
            Background      = new SolidColorBrush(Color.FromRgb(239, 246, 255)),
            BorderBrush     = new SolidColorBrush(Color.FromRgb(191, 219, 254)),
            BorderThickness = new Thickness(1),
            CornerRadius    = new CornerRadius(8),
            Padding         = new Thickness(12, 8, 8, 8),
            Margin          = new Thickness(0, 0, 0, 7)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text       = kasa.Ad,
            FontSize   = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(31, 41, 55))
        });

        if (!string.IsNullOrEmpty(kasa.Aciklama))
        {
            sp.Children.Add(new TextBlock
            {
                Text       = kasa.Aciklama,
                FontSize   = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                Margin     = new Thickness(0, 2, 0, 0)
            });
        }

        Grid.SetColumn(sp, 0);
        grid.Children.Add(sp);

        var btn = new Button
        {
            Content = new PackIcon { Kind = PackIconKind.DeleteOutline, Width = 18, Height = 18,
                                     Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)) },
            Style   = (Style)FindResource("MaterialDesignIconButton"),
            Tag     = kasa,
            ToolTip = "Sil"
        };
        btn.Click += KasaSil_Click;
        Grid.SetColumn(btn, 1);
        grid.Children.Add(btn);

        border.Child = grid;
        return border;
    }

    // â”€â”€â”€ KATEGORİ İŞLEMLERİ â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void YeniKategoriEkle_Click(object sender, RoutedEventArgs e)
    {
        var ad = YeniKategoriTextBox.Text.Trim();
        if (string.IsNullOrEmpty(ad))
        {
            UIYardimcisi.UyariGoster("Lütfen kategori adı girin!");
            return;
        }

        var tur = (KategoriTuruComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Gider";

        // Aynı isim var mı?
        if (_dbContext.Kategoriler.Any(k => k.Ad == ad && k.Tur == tur))
        {
            UIYardimcisi.UyariGoster($"'{ad}' ({tur}) zaten mevcut!");
            return;
        }

        try
        {
            _dbContext.Kategoriler.Add(new Kategori
            {
                Ad = ad, Tur = tur, Aktifmi = true,
                OlusturanId = _kullaniciId, OlusturmaTarihi = DateTime.Now
            });
            _dbContext.SaveChanges();
            YeniKategoriTextBox.Clear();
            KategorileriYukle();
            UIYardimcisi.BasariGoster($"'{ad}' kategorisi eklendi ✓");
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Hata: {ex.Message}");
        }
    }

    private void KategoriSil_Click(object sender, RoutedEventArgs e)
    {
        var kategori = (sender as Button)?.Tag as Kategori;
        if (kategori == null) return;

        bool onay = UIYardimcisi.SoruSor($"'{kategori.Ad}' kategorisini silmek istiyor musunuz?", "Kategori Sil");

        if (onay)
        {
            try
            {
                kategori.Aktifmi = false;
                _dbContext.SaveChanges();
                KategorileriYukle();
                UIYardimcisi.BasariGoster("Kategori silindi ✓");
            }
            catch (Exception ex) { UIYardimcisi.HataGoster($"Hata: {ex.Message}"); }
        }
    }

    // â”€â”€â”€ KASA İŞLEMLERİ â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void YeniKasaEkle_Click(object sender, RoutedEventArgs e)
    {
        var ad = YeniKasaTextBox.Text.Trim();
        if (string.IsNullOrEmpty(ad))
        {
            UIYardimcisi.UyariGoster("Lütfen kasa adı girin!");
            return;
        }

        if (_dbContext.Kasalar.Any(k => k.Ad == ad && k.Aktifmi))
        {
            UIYardimcisi.UyariGoster($"'{ad}' kasası zaten mevcut!");
            return;
        }

        var turu = (YeniKasaTuruComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Vadesiz Banka Hesabı";

        try
        {
            _dbContext.Kasalar.Add(new Kasa
            {
                Ad = ad,
                Turu = turu,
                Aciklama = YeniKasaAciklamaTextBox.Text.Trim(),
                Aktifmi = true,
                OlusturanId = _kullaniciId,
                OlusturmaTarihi = DateTime.Now
            });
            _dbContext.SaveChanges();
            YeniKasaTextBox.Clear();
            YeniKasaAciklamaTextBox.Clear();
            YeniKasaTuruComboBox.SelectedIndex = 0;
            KasalariYukle();
            UIYardimcisi.BasariGoster($"'{ad}' kasası eklendi ✓");
        }
        catch (Exception ex) { UIYardimcisi.HataGoster($"Hata: {ex.Message}"); }
    }

    private void KasaSil_Click(object sender, RoutedEventArgs e)
    {
        var kasa = (sender as Button)?.Tag as Kasa;
        if (kasa == null) return;

        bool onay = UIYardimcisi.SoruSor($"'{kasa.Ad}' kasasını silmek istiyor musunuz?", "Kasa Sil");

        if (onay)
        {
            try
            {
                kasa.Aktifmi = false;
                _dbContext.SaveChanges();
                KasalariYukle();
                UIYardimcisi.BasariGoster("Kasa silindi ✓");
            }
            catch (Exception ex) { UIYardimcisi.HataGoster($"Hata: {ex.Message}"); }
        }
    }

    // â”€â”€â”€ PROFİL İŞLEMLERİ â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    // ——— PROFİL İŞLEMLERİ ————————————————————————————————————————————————————————

    private void ProfilResmiSec_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title  = "Profil Fotoğrafı Seç",
            Filter = "Resim Dosyaları|*.jpg;*.jpeg;*.png;*.bmp"
        };

        if (dialog.ShowDialog() == true)
        {
            _yeniProfilResmiYolu = dialog.FileName;
            try
            {
                ProfilResmiBrush.ImageSource = GorselYukle(_yeniProfilResmiYolu);
                VarsayilanIkon.Visibility    = Visibility.Collapsed;
            }
            catch (Exception ex) 
            { 
                Log.Error(ex, "Profil resmi yüklenemedi.");
                UIYardimcisi.HataGoster($"Resim yüklenemedi: {ex.Message}"); 
            }
        }
    }

    private void RaporLogoSec_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title  = "Rapor Logosu Seç",
            Filter = "Resim Dosyaları|*.jpg;*.jpeg;*.png;*.bmp"
        };

        if (dialog.ShowDialog() == true)
        {
            _yeniLogoYolu = dialog.FileName;
            try
            {
                RaporLogosuImage.Source = GorselYukle(_yeniLogoYolu);
                VarsayilanLogoIkon.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex) 
            { 
                Log.Error(ex, "Rapor logosu yüklenemedi.");
                UIYardimcisi.HataGoster($"Logo yüklenemedi: {ex.Message}"); 
            }
        }
    }

    private void ProfiliKaydet_Click(object sender, RoutedEventArgs e)
    {
        // Kullanıcı adı zorunlu kontrol
        if (string.IsNullOrWhiteSpace(KullaniciAdiTextBox.Text))
        {
            UIYardimcisi.UyariGoster("Kullanıcı adı boş bırakılamaz!");
            return;
        }

        var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
        if (kullanici == null) return;

        // Şifre değiştirme kontrolü
        if (!string.IsNullOrWhiteSpace(YeniSifreBox.Password))
        {
            if (!SifrelemeYardimcisi.SifreDogrula(EskiSifreBox.Password, kullanici.SifreHash) && EskiSifreBox.Password != kullanici.SifreHash)
            {
                UIYardimcisi.UyariGoster("Mevcut şifreniz yanlış! Şifre değiştirilmedi.");
                return;
            }
            
            var yeniSifre = YeniSifreBox.Password;
            if (yeniSifre.Length < 6)
            {
                UIYardimcisi.UyariGoster("Yeni şifre en az 6 karakter olmalıdır!");
                return;
            }
            if (!Regex.IsMatch(yeniSifre, @"[A-Za-z]") || !Regex.IsMatch(yeniSifre, @"[0-9]"))
            {
                UIYardimcisi.UyariGoster("Yeni şifre en az bir harf ve bir rakam içermelidir!");
                return;
            }
            kullanici.SifreHash = SifrelemeYardimcisi.HashSifre(yeniSifre);
        }

        // Bilgileri güncelle
        kullanici.KullaniciAdi = KullaniciAdiTextBox.Text.Trim();
        kullanici.TamAd        = TamAdTextBox.Text.Trim();
        kullanici.Eposta       = EpostaTextBox.Text.Trim();

        // Profil resmi kopyala
        if (!string.IsNullOrEmpty(_yeniProfilResmiYolu) && File.Exists(_yeniProfilResmiYolu))
        {
            try
            {
                var klasor = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Zeytech.GelirGiderTakip", "ProfilResimleri");
                Directory.CreateDirectory(klasor);

                var uzanti = Path.GetExtension(_yeniProfilResmiYolu);
                var hedef  = Path.Combine(klasor, $"profil_{_kullaniciId}{uzanti}");
                File.Copy(_yeniProfilResmiYolu, hedef, overwrite: true);
                kullanici.ProfilResmiYolu = hedef;
            }
            catch (Exception ex) { UIYardimcisi.HataGoster($"Resim kaydedilemedi: {ex.Message}"); }
        }

        // Rapor logosu kopyala
        if (!string.IsNullOrEmpty(_yeniLogoYolu) && File.Exists(_yeniLogoYolu))
        {
            try
            {
                var logoKlasor = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Zeytech.GelirGiderTakip", "RaporLogosu");
                Directory.CreateDirectory(logoKlasor);

                // Eski logoları temizle
                var eskiDosyalar = Directory.GetFiles(logoKlasor, $"logo_{_kullaniciId}.*");
                foreach (var eski in eskiDosyalar)
                {
                    try { File.Delete(eski); } catch (Exception ex) { Log.Warning(ex, "Eski logo silinemedi."); }
                }

                var uzanti = Path.GetExtension(_yeniLogoYolu);
                var hedef  = Path.Combine(logoKlasor, $"logo_{_kullaniciId}{uzanti}");
                File.Copy(_yeniLogoYolu, hedef, overwrite: true);
            }
            catch (Exception ex) { UIYardimcisi.HataGoster($"Logo kaydedilemedi: {ex.Message}"); }
        }

        try
        {
            _dbContext.SaveChanges();
            
            AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Profil Güncelleme", $"{kullanici.KullaniciAdi} kendi profilini güncelledi.");
            
            EskiSifreBox.Clear();
            YeniSifreBox.Clear();
            _yeniProfilResmiYolu = null;
            UIYardimcisi.BasariGoster("Profil başarıyla kaydedildi ✓");
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Kayıt hatası: {ex.Message}");
        }
    }



    // â”€â”€â”€ YEDEKLEME İŞLEMLERİ â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static void SaveCustomPath(string key, string path)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip");
            Directory.CreateDirectory(folder);
            var filePath = Path.Combine(folder, "custom_paths.cfg");

            var lines = File.Exists(filePath) ? File.ReadAllLines(filePath).ToList() : new System.Collections.Generic.List<string>();
            bool updated = false;

            for (int i = 0; i < lines.Count; i++)
            {
                var parts = lines[i].Split('=', 2);
                if (parts.Length == 2 && parts[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    lines[i] = $"{key}={path}";
                    updated = true;
                    break;
                }
            }

            if (!updated)
            {
                lines.Add($"{key}={path}");
            }

            File.WriteAllLines(filePath, lines);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Custom path kaydedilemedi.");
        }
    }

    private void OneDriveYedekle_Click(object sender, RoutedEventArgs e)
    {
        var yedeklemeServisi = new Zeytech.GelirGiderTakip.UI.Servisler.YedeklemeServisi();
        string sonuc = yedeklemeServisi.OneDriveYedekle();
        if (sonuc.Contains("Başarılı"))
        {
            UIYardimcisi.BasariGoster(sonuc);
        }
        else
        {
            bool sec = UIYardimcisi.SoruSor(
                $"{sonuc}\n\nOneDrive klasörünüzü manuel olarak seçmek ister misiniz?",
                "OneDrive Konumu Seç");
            if (sec)
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = "OneDrive Klasörünüzü Seçin"
                };
                if (dialog.ShowDialog() == true)
                {
                    SaveCustomPath("onedrive", dialog.FolderName);
                    sonuc = yedeklemeServisi.OneDriveYedekle();
                    if (sonuc.Contains("Başarılı"))
                    {
                        UIYardimcisi.BasariGoster(sonuc);
                    }
                    else
                    {
                        UIYardimcisi.HataGoster(sonuc, "Yedekleme Hatası");
                    }
                }
            }
        }
    }

    private void GoogleDriveYedekle_Click(object sender, RoutedEventArgs e)
    {
        var yedeklemeServisi = new Zeytech.GelirGiderTakip.UI.Servisler.YedeklemeServisi();
        string sonuc = yedeklemeServisi.GoogleDriveYedekle();

        if (sonuc.Contains("Başarılı") || sonuc.Contains("BaÅŸarÄ±lÄ±"))
        {
            UIYardimcisi.BasariGoster(sonuc);
            return;
        }

        bool sec = UIYardimcisi.SoruSor(
            $"{sonuc}\n\nGoogle Drive klasörünüzü manuel olarak seçmek ister misiniz?",
            "Google Drive Konumu Seç");
        if (!sec) return;

        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Google Drive Klasörünüzü Seçin"
        };

        if (dialog.ShowDialog() != true) return;

        SaveCustomPath("googledrive", dialog.FolderName);
        sonuc = yedeklemeServisi.GoogleDriveYedekle();
        if (sonuc.Contains("Başarılı") || sonuc.Contains("BaÅŸarÄ±lÄ±"))
        {
            UIYardimcisi.BasariGoster(sonuc);
        }
        else
        {
            UIYardimcisi.HataGoster(sonuc, "Yedekleme Hatası");
        }
    }


    private static readonly string CloudBackupCfgPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Zeytech.GelirGiderTakip", "cloud_backup.cfg");

    private bool _yedekAyarYukleniyor = false;

    private void OtomatikYedekAyarlariniYukle()
    {
        _yedekAyarYukleniyor = true;
        try
        {
            if (File.Exists(CloudBackupCfgPath))
            {
                var ayarlar = File.ReadAllLines(CloudBackupCfgPath);
                OtomatikOneDriveCheckBox.IsChecked = Array.Exists(ayarlar, a => a.Trim() == "onedrive");
                OtomatikGoogleCheckBox.IsChecked = Array.Exists(ayarlar, a => a.Trim() == "googledrive");
            }
        }
        catch (Exception ex) 
        { 
            Log.Warning(ex, "Yedek ayarları yüklenemedi."); 
        }
        finally { _yedekAyarYukleniyor = false; }
    }

    private void OtomatikYedekAyarDegisti(object sender, RoutedEventArgs e)
    {
        if (_yedekAyarYukleniyor) return;
        try
        {
            var satirlar = new System.Collections.Generic.List<string>();
            if (OtomatikOneDriveCheckBox.IsChecked == true) satirlar.Add("onedrive");
            if (OtomatikGoogleCheckBox.IsChecked == true) satirlar.Add("googledrive");
            var klasor = Path.GetDirectoryName(CloudBackupCfgPath)!;
            Directory.CreateDirectory(klasor);
            File.WriteAllLines(CloudBackupCfgPath, satirlar);
        }
        catch (Exception ex) 
        { 
            Log.Error(ex, "Yedek ayarları kaydedilemedi."); 
            UIYardimcisi.HataGoster("Ayarlar kaydedilemedi!"); 
        }
    }

    private void GeriButonu_Click(object sender, RoutedEventArgs e)
        => this.Close();

    private BitmapImage GorselYukle(string dosyaYolu)
    {
        var bitmap = new BitmapImage();
        using (var stream = new FileStream(dosyaYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
        }
        bitmap.Freeze();
        return bitmap;
    }


    private void YedektenYukle_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Geri Yüklenecek Veritabanı Yedeğini Seçin (.db)",
            Filter = "Veritabanı Dosyası (*.db)|*.db"
        };

        if (dialog.ShowDialog() != true) return;

        var secilenDosya = dialog.FileName;

        // Dosya geçerliliğini kontrol et (Basit sqlite kontrolü: Sqlite dosyaları "SQLite format 3" ile başlar)
        try
        {
            using (var fs = new FileStream(secilenDosya, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] header = new byte[15];
                fs.Read(header, 0, 15);
                string headerStr = System.Text.Encoding.UTF8.GetString(header);
                if (!headerStr.StartsWith("SQLite format 3"))
                {
                    UIYardimcisi.HataGoster("Seçilen dosya geçerli bir SQLite veritabanı dosyası değil!", "Geçersiz Yedek");
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Dosya okunurken hata oluştu: {ex.Message}", "Dosya Hatası");
            return;
        }

        bool onay = UIYardimcisi.SoruSor(
            "Yedek yüklendiğinde mevcut tüm verileriniz silinecek ve yedekteki veriler yazılacaktır.\n\n" +
            "İşlem tamamlandıktan sonra uygulama otomatik olarak yeniden başlatılacaktır.\n\n" +
            "Devam etmek istediğinize emin misiniz?", 
            "Verileri Geri Yükle");

        if (!onay) return;

        try
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip",
                "Finans.db"
            );

            // Klasör varlığını garanti et
            var directory = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Önce mevcut db'nin bir kopyasını güvenlik için yedekle (.bak olarak)
            if (File.Exists(dbPath))
            {
                var bakPath = dbPath + ".bak";
                File.Copy(dbPath, bakPath, true);
            }

            // Sqlite connection havuzunu temizle ki dosya kilidi kalksın
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

            // Dosyayı üzerine yaz
            File.Copy(secilenDosya, dbPath, overwrite: true);

            // Başarı mesajı göster ve yeniden başlat
            UIYardimcisi.BasariGoster("Veritabanı başarıyla geri yüklendi! Uygulama şimdi yeniden başlatılıyor... ✓");

            // Uygulamayı yeniden başlat
            var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
            if (!string.IsNullOrEmpty(exePath))
            {
                System.Diagnostics.Process.Start(exePath);
                Application.Current.Shutdown();
            }
            else
            {
                // Alternatif olarak sadece kapat, kullanıcı açsın
                Application.Current.Shutdown();
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Yedekten geri yükleme sırasında hata oluştu.");
            UIYardimcisi.HataGoster($"Geri yükleme başarısız oldu: {ex.Message}\n\nEğer kilit hatası alıyorsanız, lütfen uygulamayı kapatıp tekrar deneyin.", "Kritik Hata");
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            try { this.DragMove(); } catch { }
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

    private void YedeklemeYollariniYukle()
    {
        var odPath = GetCustomPath("onedrive");
        OneDriveYolTextBox.Text = string.IsNullOrEmpty(odPath) ? "Otomatik Algılanıyor (Varsayılan)" : odPath;

        var gdPath = GetCustomPath("googledrive");
        GoogleDriveYolTextBox.Text = string.IsNullOrEmpty(gdPath) ? "Otomatik Algılanıyor (Varsayılan)" : gdPath;
    }

    private void OneDriveYolSec_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "OneDrive Yedekleme Klasörünü Seçin"
        };
        if (dialog.ShowDialog() == true)
        {
            SaveCustomPath("onedrive", dialog.FolderName);
            YedeklemeYollariniYukle();
            UIYardimcisi.BasariGoster("OneDrive yedekleme yolu güncellendi ✓");
        }
    }

    private void OneDriveYolSifirla_Click(object sender, RoutedEventArgs e)
    {
        RemoveCustomPath("onedrive");
        YedeklemeYollariniYukle();
        UIYardimcisi.BasariGoster("OneDrive yedekleme yolu varsayılana sıfırlandı ✓");
    }

    private void GoogleDriveYolSec_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Google Drive Yedekleme Klasörünü Seçin"
        };
        if (dialog.ShowDialog() == true)
        {
            SaveCustomPath("googledrive", dialog.FolderName);
            YedeklemeYollariniYukle();
            UIYardimcisi.BasariGoster("Google Drive yedekleme yolu güncellendi ✓");
        }
    }

    private void GoogleDriveYolSifirla_Click(object sender, RoutedEventArgs e)
    {
        RemoveCustomPath("googledrive");
        YedeklemeYollariniYukle();
        UIYardimcisi.BasariGoster("Google Drive yedekleme yolu varsayılana sıfırlandı ✓");
    }

    private string? GetCustomPath(string key)
    {
        try
        {
            var filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip", "custom_paths.cfg");
            if (File.Exists(filePath))
            {
                var lines = File.ReadAllLines(filePath);
                foreach (var line in lines)
                {
                    var parts = line.Split('=', 2);
                    if (parts.Length == 2 && parts[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                    {
                        return parts[1].Trim();
                    }
                }
            }
        }
        catch { }
        return null;
    }

    private static void RemoveCustomPath(string key)
    {
        try
        {
            var filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip", "custom_paths.cfg");

            if (File.Exists(filePath))
            {
                var lines = File.ReadAllLines(filePath).ToList();
                var newLines = lines.Where(line => 
                {
                    var parts = line.Split('=', 2);
                    return parts.Length != 2 || !parts[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase);
                }).ToList();

                File.WriteAllLines(filePath, newLines);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Custom path silinemedi.");
        }
    }
}

