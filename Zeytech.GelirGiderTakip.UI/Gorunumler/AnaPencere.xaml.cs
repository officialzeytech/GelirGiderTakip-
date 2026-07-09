using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media;
using System.Windows.Threading;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MaterialDesignThemes.Wpf;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System.IO;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class AnaPencere : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly Zeytech.GelirGiderTakip.UI.Servisler.DovizServisi _dovizServisi;
    private readonly DispatcherTimer _yenilemeTimer;
    private List<Servisler.DetayliKurBilgisi> _sonKurlar = new();
    public AnaPencere(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;

        // Servisleri ServiceProvider üzerinden al (Merkezi yapılandırma)
        var app = (App)Application.Current;
        _dbContext = app.ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        _dovizServisi = app.ServiceProvider!.GetRequiredService<Zeytech.GelirGiderTakip.UI.Servisler.DovizServisi>();

        // Kullanıcı adını ve profil resmini göster
        ProfilBilgileriniYukle();

        // Otomatik yenileme timer (30 saniye)
        _yenilemeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        _yenilemeTimer.Tick += async (s, e) => await KurlariYenileAsync();

        // İlk yükleme
        Loaded += async (s, e) => 
        {
            DashboardAyarlariniYukle();
            DashboardSiraYukle();
            await KurlariYenileAsync();
            OzetleriYukle();
            WidgetleriYukle(); // Akıllı Pano widget'larını başlat
            _yenilemeTimer.Start();
        };
        // Varsayılan tema (Açık - Varsayılan)
        // Kullanıcı tercihine göre başlatma yapılabilir.
    }

    private async Task KurlariYenileAsync()
    {
        if (_dovizServisi == null) return;

        try
        {
            var kurlar = await _dovizServisi.DetayliKurlariGetirAsync();
            _sonKurlar = kurlar;

            foreach (var kur in kurlar)
            {
                switch (kur.Kod)
                {
                    case "USD":
                        GuncellePiyasaKarti(
                            DolarSatisText, DolarAlisText, DolarDegisimText, 
                            DolarZamanText, DolarOkIcon, kur);
                        break;
                    case "EUR":
                        GuncellePiyasaKarti(
                            EuroSatisText, EuroAlisText, EuroDegisimText, 
                            EuroZamanText, EuroOkIcon, kur);
                        break;
                    case "XAU":
                        GuncellePiyasaKarti(
                            AltinSatisText, AltinAlisText, AltinDegisimText, 
                            AltinZamanText, AltinOkIcon, kur);
                        break;
                    case "XAG":
                        GuncellePiyasaKarti(
                            GumusSatisText, GumusAlisText, GumusDegisimText, 
                            GumusZamanText, GumusOkIcon, kur);
                        break;
                    case "BTC":
                        GuncellePiyasaKarti(
                            BitcoinSatisText, BitcoinAlisText, BitcoinDegisimText, 
                            BitcoinZamanText, BitcoinOkIcon, kur, isBitcoin: true);
                        break;
                }
            }

            // Kurları DB'ye kaydet (İşlem kaydedilirken TRY dönüşümü için)
            try
            {
                var kayitliKodlar = new[] { "USD", "EUR", "XAU", "XAG", "BTC" };
                var eskiKurlar = _dbContext.DovizKurlari
                    .Where(k => k.Tarih < DateTime.Now.AddDays(-7))
                    .ToList();
                if (eskiKurlar.Count > 0)
                    _dbContext.DovizKurlari.RemoveRange(eskiKurlar);

                foreach (var kur in kurlar.Where(k => kayitliKodlar.Contains(k.Kod)))
                {
                    var dbKod = FinansYardimcisi.DbKurKodu(kur.Kod);
                    var kurDeger = kur.Satis > 0 ? kur.Satis : kur.Alis;
                    var mevcut = _dbContext.DovizKurlari
                        .Where(k => k.ParaBirimiKodu == dbKod)
                        .OrderByDescending(k => k.Tarih)
                        .FirstOrDefault();

                    if (mevcut != null && mevcut.Tarih.Date == DateTime.Now.Date)
                    {
                        mevcut.Kur = kurDeger;
                        mevcut.Tarih = DateTime.Now;
                        mevcut.Kaynak = "API";
                    }
                    else
                    {
                        _dbContext.DovizKurlari.Add(new Zeytech.GelirGiderTakip.Cekirdek.Modeller.DovizKuru
                        {
                            ParaBirimiKodu = dbKod,
                            Kur = kurDeger,
                            Tarih = DateTime.Now,
                            Kaynak = "API"
                        });
                    }
                }
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception dbEx)
            {
                System.Diagnostics.Debug.WriteLine($"Kur DB kayıt hatası: {dbEx.Message}");
            }
        }
        catch (Exception ex)
        {
            // Sessizce logla, kullanıcıyı rahatsız etme
            System.Diagnostics.Debug.WriteLine($"Kur güncelleme hatası: {ex.Message}");
        }
    }

    private void GuncellePiyasaKarti(
        System.Windows.Controls.TextBlock satisText,
        System.Windows.Controls.TextBlock alisText,
        System.Windows.Controls.TextBlock degisimText,
        System.Windows.Controls.TextBlock zamanText,
        PackIcon okIcon,
        Servisler.DetayliKurBilgisi kur,
        bool isBitcoin = false)
    {
        // Fiyat formatı (Bitcoin için farklı)
        var format = isBitcoin ? "N0" : "N2";
        
        // Satış fiyatı
        satisText.Text = $"{kur.Satis.ToString(format)} {FinansYardimcisi.TrySembol}";
        
        // Alış ve Kapanış fiyatı (Yan yana)
        alisText.Text = $"Alış: {kur.Alis.ToString(format)} {FinansYardimcisi.TrySembol}  |  Kap: {kur.Kapanis.ToString(format)} {FinansYardimcisi.TrySembol}";
        
        // Değişim yüzdesi
        var degisim = kur.DegisimYuzdesi;
        var degisimStr = degisim >= 0 ? $"+{degisim:N2}%" : $"{degisim:N2}%";
        degisimText.Text = degisimStr;
        
        // Renk ve ok yönü
        if (degisim > 0)
        {
            okIcon.Kind = PackIconKind.TrendingUp;
            degisimText.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#4CAF50"));
            okIcon.Foreground = degisimText.Foreground;
        }
        else if (degisim < 0)
        {
            okIcon.Kind = PackIconKind.TrendingDown;
            degisimText.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F44336"));
            okIcon.Foreground = degisimText.Foreground;
        }
        else
        {
            okIcon.Kind = PackIconKind.TrendingNeutral;
            degisimText.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#9E9E9E"));
            okIcon.Foreground = degisimText.Foreground;
        }
        
        // Zaman
        zamanText.Text = kur.GuncellenmeZamani.ToString("HH:mm");
        
        // Animasyon (fiyat değişimi)
        AnimasyonGoster(satisText);
    }

    private void AnimasyonGoster(System.Windows.Controls.TextBlock element)
    {
        var storyboard = new Storyboard();
        
        // Opacity animasyonu
        var opacityAnimation = new DoubleAnimation
        {
            From = 0.5,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(300)
        };
        Storyboard.SetTarget(opacityAnimation, element);
        Storyboard.SetTargetProperty(opacityAnimation, new PropertyPath("Opacity"));
        storyboard.Children.Add(opacityAnimation);
        
        // Scale animasyonu
        var scaleTransform = new System.Windows.Media.ScaleTransform();
        element.RenderTransform = scaleTransform;
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        
        var scaleAnimation = new DoubleAnimation
        {
            From = 1.1,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(300)
        };
        Storyboard.SetTarget(scaleAnimation, scaleTransform);
        Storyboard.SetTargetProperty(scaleAnimation, new PropertyPath("ScaleX"));
        storyboard.Children.Add(scaleAnimation);
        
        var scaleAnimationY = new DoubleAnimation
        {
            From = 1.1,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(300)
        };
        Storyboard.SetTarget(scaleAnimationY, scaleTransform);
        Storyboard.SetTargetProperty(scaleAnimationY, new PropertyPath("ScaleY"));
        storyboard.Children.Add(scaleAnimationY);
        
        storyboard.Begin();
    }

    private async void YenilemeButonu_Click(object sender, RoutedEventArgs e)
    {
        // Buton animasyonu
        var button = sender as System.Windows.Controls.Button;
        if (button != null)
        {
            var rotateTransform = new System.Windows.Media.RotateTransform();
            button.RenderTransform = rotateTransform;
            button.RenderTransformOrigin = new Point(0.5, 0.5);
            
            var rotation = new DoubleAnimation
            {
                From = 0,
                To = 360,
                Duration = TimeSpan.FromMilliseconds(500)
            };
            rotateTransform.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, rotation);
        }
        
        await KurlariYenileAsync();
        OzetleriYukle();
    }



    public async void OzetleriYukle()
    {
        try
        {
            var tumIslemler = await _dbContext.Islemler
                .AsNoTracking()
                .Include(i => i.Kategori)
                .Where(i => i.OlusturanId == _kullaniciId)
                .ToListAsync();

            // Para birimlerini tek seferde hafızaya alarak N+1 sorgu problemini çözüyoruz
            var paraBirimleriDict = await _dbContext.ParaBirimleri
                .AsNoTracking()
                .ToDictionaryAsync(p => p.Id, p => p);

            var ozetIslemler = tumIslemler.Where(i => !FinansYardimcisi.KasaTransferiMi(i)).ToList();
            decimal toplamGiderTL = 0;
            decimal toplamGelirTL_ForNet = 0; // Sadece Net Bakiye hesabı için
            
            // 1. Gelirleri Para Birimine Göre Grupla ve Listele
            var gelirListesi = new List<string>();
            var gelirGruplari = ozetIslemler.Where(i => i.Tur == "Gelir").GroupBy(i => i.ParaBirimiId);
            
            if (!gelirGruplari.Any())
            {
                gelirListesi.Add($"0,00 {FinansYardimcisi.TrySembol}");
            }
            else
            {
                foreach (var grup in gelirGruplari)
                {
                    paraBirimleriDict.TryGetValue(grup.Key, out var pb);
                    var toplamTutar = grup.Sum(i => i.Tutar);
                    if (pb != null)
                    {
                        gelirListesi.Add($"{toplamTutar:N2} {pb.Sembol}");
                    }
                }
            }
            ToplamGelirListesi.ItemsSource = gelirListesi;

            // 2. Net Bakiye ve Gider Hesabı (Hepsi Güncel Kurdan TL)
            foreach (var islem in ozetIslemler)
            {
                paraBirimleriDict.TryGetValue(islem.ParaBirimiId, out var pb);
                var pbKod = pb?.Kod;
                var islemTutarTL = islem.Tutar * FinansYardimcisi.CanliKurCarpani(pbKod, _sonKurlar);

                if (islem.Tur == "Gelir")
                {
                    toplamGelirTL_ForNet += islemTutarTL;
                }
                else
                {
                    toplamGiderTL += islemTutarTL;
                }
            }

            var netBakiye = toplamGelirTL_ForNet - toplamGiderTL;
            await KasaBakiyeleriniYukleAsync(tumIslemler, paraBirimleriDict);

            ToplamGiderTextBlock.Text = $"{toplamGiderTL:N2} {FinansYardimcisi.TrySembol}";
            NetBakiyeTextBlock.Text = $"{netBakiye:N2} {FinansYardimcisi.TrySembol}";
            
            if (netBakiye < 0)
            {
                NetBakiyeTextBlock.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#EF4444"));
            }
            else
            {
                NetBakiyeTextBlock.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2196F3"));
            }
            
            DashboardVerileriniYukle();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata: {ex.Message}");
        }
    }


    private async Task KasaBakiyeleriniYukleAsync(List<Cekirdek.Modeller.Islem> islemler, Dictionary<int, Cekirdek.Modeller.ParaBirimi> paraBirimleriDict)
    {
        var kasalar = await _dbContext.Kasalar
            .AsNoTracking()
            .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
            .OrderBy(k => k.Id).ToListAsync();
        var kasaOzetleri = new List<KasaOzetModel>();

        foreach (var kasa in kasalar)
        {
            var kasaIslemleri = islemler.Where(i => i.KasaId == kasa.Id).ToList();
            var bakiyeler = new List<BakiyeModel>();
            var paraBirimleri = kasaIslemleri.Select(i => i.ParaBirimiId).Distinct().ToList();
            
            var textPrimary = Application.Current.TryFindResource("TextPrimary") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.Black;
            if (!paraBirimleri.Any())
            {
                bakiyeler.Add(new BakiyeModel 
                { 
                    Aciklama = "Bakiye", 
                    Deger = $"0,00 {FinansYardimcisi.TrySembol}",
                    Renk = textPrimary
                });
            }
            else
            {
                foreach (var pbId in paraBirimleri)
                {
                    var pbIslemleri = kasaIslemleri.Where(i => i.ParaBirimiId == pbId).ToList();
                    var gelir = pbIslemleri.Where(i => i.Tur == "Gelir").Sum(i => i.Tutar);
                    var gider = pbIslemleri.Where(i => i.Tur == "Gider").Sum(i => i.Tutar);
                    var net = gelir - gider;

                    paraBirimleriDict.TryGetValue(pbId, out var pb);
                    var sembol = pb?.Sembol ?? "";
                    var kod = pb?.Kod ?? "";
                    var aciklama = kod switch
                    {
                        "GRA" => "Altın Varlığı",
                        "XAG" => "Gümüş Varlığı",
                        "BTC" => "Bitcoin",
                        _ => "Bakiye"
                    };
                    
                    var bakiyeRenk = net < 0 
                        ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#EF4444")) 
                        : textPrimary;

                    bakiyeler.Add(new BakiyeModel 
                    { 
                        Aciklama = aciklama, 
                        Deger = $"{net:N2} {sembol}",
                        Renk = bakiyeRenk
                    });
                }
            }

            kasaOzetleri.Add(new KasaOzetModel 
            { 
                KasaId = kasa.Id,
                KasaAdi = kasa.Ad, 
                Bakiyeler = bakiyeler 
            });
        }

        KasalarItemsControl.ItemsSource = kasaOzetleri;
        DashboardVerileriniYukle();
    }

    private void KasaYonetimiButonu_Click(object sender, RoutedEventArgs e)
    {
        var kasaYonetimi = new KasaYonetimi(_kullaniciId);
        kasaYonetimi.ShowDialog();
        OzetleriYukle();
    }

    private void CikisButonu_Click(object sender, RoutedEventArgs e)
    {
        bool onay = UIYardimcisi.SoruSor("Çıkış yapmak istediğinize emin misiniz?", "Çıkış");

        if (onay)
        {
            _yenilemeTimer.Stop();
            var girisPenceresi = new GirisPenceresi();
            girisPenceresi.Show();
            this.Close();
        }
    }

    private void YeniIslemKart_Click(object sender, RoutedEventArgs e)
    {
        var islemFormu = new IslemFormu(_kullaniciId, OzetleriYukle);
        islemFormu.ShowDialog();
    }

    private void ExcelAktarimKart_Click(object sender, RoutedEventArgs e)
    {
        var excelAktarim = new ExcelAktarimPenceresi(_kullaniciId);
        excelAktarim.Owner = this;
        excelAktarim.ShowDialog();
    }

    private void YonetimPaneli_Click(object sender, RoutedEventArgs e)
    {
        var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
        if (kullanici?.Rol != "Admin" && kullanici?.Rol != "Yonetici")
        {
            ModernMesajKutusu.Show(this, "Bu alana giriş yetkiniz bulunmamaktadır.", "Yetki Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var sifreOnay = new SifreOnayPenceresi(_kullaniciId, "Yönetim Paneline Giriş");
        sifreOnay.Owner = this;
        if (sifreOnay.ShowDialog() == true)
        {
            AnaDashboardPaneli.Visibility = Visibility.Collapsed;
            FinansalKokpitPaneli.Visibility = Visibility.Collapsed;
            
            var yoneticiPaneli = new YoneticiPaneli(_kullaniciId);
            YonetimPaneliContainer.Content = yoneticiPaneli;
            YonetimPaneliContainer.Visibility = Visibility.Visible;
            
            AktifSayfayiGuncelle("YonetimPaneli");
            try { IcerikScrollViewer.ScrollToTop(); } catch { }
        }
    }



    /// <summary>Üst bardaki yenile butonu - tüm özet ve grafikleri tazeler.</summary>
    private void YenilemeSayfaButonu_Click(object sender, RoutedEventArgs e)
    {
        OzetleriYukle();
        ProfilBilgileriniYukle();
    }

    private void ProfilBilgileriniYukle()
    {
        try
        {
            var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
            if (kullanici != null)
            {
                string tamAd = string.IsNullOrWhiteSpace(kullanici.TamAd) ? (kullanici.KullaniciAdi ?? "Kullanıcı") : kullanici.TamAd;
                KullaniciAdiTextBlock.Text = tamAd.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Kullanıcı";
                HosgeldinizTextBlock.Text  = $"Hoş Geldiniz, {tamAd}!";

                if (kullanici.Rol == "Admin" || kullanici.Rol == "Yonetici")
                {
                    YonetimPaneliButon.Visibility = Visibility.Visible;
                }
                else
                {
                    YonetimPaneliButon.Visibility = Visibility.Collapsed;
                }

                // Profil resmi yükleme
                bool resimYuklendi = false;
                if (!string.IsNullOrEmpty(kullanici.ProfilResmiYolu) && File.Exists(kullanici.ProfilResmiYolu))
                {
                    try
                    {
                        ProfilResmiBrush.ImageSource = GorselYukle(kullanici.ProfilResmiYolu);
                        resimYuklendi = true;
                    }
                    catch (Exception ex)
                    {
                        Serilog.Log.Warning(ex, "Profil resmi yüklenirken hata oluştu.");
                    }
                }

                if (resimYuklendi)
                {
                    ProfilResmiEllipse.Visibility = Visibility.Visible;
                    VarsayilanProfilIcon.Visibility = Visibility.Collapsed;
                }
                else
                {
                    try
                    {
                        var uri = new Uri("pack://application:,,,/Assets/logo1.png");
                        ProfilResmiBrush.ImageSource = new System.Windows.Media.Imaging.BitmapImage(uri);
                        ProfilResmiEllipse.Visibility = Visibility.Visible;
                        VarsayilanProfilIcon.Visibility = Visibility.Collapsed;
                    }
                    catch
                    {
                        ProfilResmiEllipse.Visibility = Visibility.Collapsed;
                        VarsayilanProfilIcon.Visibility = Visibility.Visible;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Profil bilgileri yüklenirken hata oluştu.");
        }
    }

    private System.Windows.Media.Imaging.BitmapImage GorselYukle(string dosyaYolu)
    {
        var bitmap = new System.Windows.Media.Imaging.BitmapImage();
        using (var stream = new FileStream(dosyaYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            bitmap.BeginInit();
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
        }
        bitmap.Freeze();
        return bitmap;
    }

    public class DashboardHedefModel
    {
        public string Ad { get; set; } = "";
        public string GuncelTutarStr { get; set; } = "";
        public string HedefTutarStr { get; set; } = "";
        public double ProgressBarWidth { get; set; }
        public string YuzdeMetni { get; set; } = "";
        public string ProgressBrush { get; set; } = "";
    }

    public class DashboardButceModel
    {
        public string KategoriAdi { get; set; } = "";
        public decimal Harcanan { get; set; }
        public string HarcananStr { get; set; } = "";
        public decimal Limit { get; set; }
        public string LimitStr { get; set; } = "";
        public double Yuzde { get; set; }
        public string DurumRenk { get; set; } = "";
    }

    private void DashboardVerileriniYukle()
    {
        try
        {
            var now = DateTime.Now;
            var seciliAy = now.Month;
            var seciliYil = now.Year;

            // Pasta Grafik (Gider Kırılımı - Bu Ay)
            var aylikIslemler = _dbContext.Islemler
                .Include(i => i.Kategori)
                .Where(i => i.OlusturanId == _kullaniciId && i.Tur == "Gider" && i.IslemTarihi.Month == seciliAy && i.IslemTarihi.Year == seciliYil)
                .ToList();

            var giderKategorileri = aylikIslemler.GroupBy(i => i.Kategori?.Ad ?? "Diğer")
                .Select(g => new { Kategori = g.Key, Toplam = g.Sum(x => x.TutarTL) })
                .Where(x => x.Toplam > 0)
                .OrderByDescending(x => x.Toplam)
                .ToList();

            var pieSeries = new List<ISeries>();
            foreach (var item in giderKategorileri)
            {
                pieSeries.Add(new PieSeries<decimal>
                {
                    Values = new[] { item.Toplam },
                    Name = item.Kategori,
                    DataLabelsFormatter = point => $"{point.Coordinate.PrimaryValue:N2} ₺"
                });
            }
            AylikGiderPastaGrafik.Series = pieSeries;

            // Sütun Grafik (Nakit Akışı - Son 6 Ay)
            var altiAyOnce = now.AddMonths(-5);
            var altiAylikIslemler = _dbContext.Islemler
                .Where(i => i.OlusturanId == _kullaniciId && i.IslemTarihi >= new DateTime(altiAyOnce.Year, altiAyOnce.Month, 1))
                .ToList();

            var gelirler = new double[6];
            var giderler = new double[6];
            var aylar = new string[6];

            for (int i = 0; i < 6; i++)
            {
                var dt = altiAyOnce.AddMonths(i);
                aylar[i] = dt.ToString("MMM yyyy");
                
                gelirler[i] = (double)(altiAylikIslemler.Where(x => x.Tur == "Gelir" && x.IslemTarihi.Month == dt.Month && x.IslemTarihi.Year == dt.Year).Sum(x => x.TutarTL));
                giderler[i] = (double)(altiAylikIslemler.Where(x => x.Tur == "Gider" && x.IslemTarihi.Month == dt.Month && x.IslemTarihi.Year == dt.Year).Sum(x => x.TutarTL));
            }

            NakitAkisiSutunGrafik.Series = new ISeries[]
            {
                new ColumnSeries<double>
                {
                    Name = "Gelir",
                    Values = gelirler,
                    Fill = new SolidColorPaint(SKColor.Parse("#059669")),
                    Rx = 4, Ry = 4
                },
                new ColumnSeries<double>
                {
                    Name = "Gider",
                    Values = giderler,
                    Fill = new SolidColorPaint(SKColor.Parse("#DC2626")),
                    Rx = 4, Ry = 4
                }
            };

            var labelPaint  = new SolidColorPaint(SKColor.Parse("#1E293B"));  // Slate-900 koyu
            var linePaint   = new SolidColorPaint(SKColor.Parse("#CBD5E1"));  // Slate-300 ince çizgi

            NakitAkisiSutunGrafik.XAxes = new[]
            {
                new Axis
                {
                    Labels = aylar,
                    LabelsPaint = labelPaint,
                    SeparatorsPaint = linePaint,
                    TicksPaint = linePaint,
                    TextSize = 12
                }
            };
            NakitAkisiSutunGrafik.YAxes = new[]
            {
                new Axis
                {
                    LabelsPaint = labelPaint,
                    SeparatorsPaint = linePaint,
                    Labeler = v => $"₺{v:N0}",
                    TextSize = 11
                }
            };

            // Hedefleri Yükle
            var hedefler = _dbContext.Hedefler
                .Include(h => h.ParaBirimi)
                .Where(h => h.OlusturanId == _kullaniciId && h.Aktifmi)
                .ToList();

            var hedefModeller = new List<DashboardHedefModel>();
            foreach(var h in hedefler)
            {
                var currentBalance = _dbContext.Islemler
                    .Where(i => i.KasaId == h.KasaId)
                    .AsEnumerable()
                    .Sum(i => i.Tur == "Gelir" ? i.Tutar : -i.Tutar);

                var artis = currentBalance - h.BaslangicBakiye;
                if(artis < 0) artis = 0;
                
                var yuzde = h.HedefTutar > 0 ? (artis / h.HedefTutar) * 100 : 0;
                if(yuzde > 100) yuzde = 100;

                hedefModeller.Add(new DashboardHedefModel
                {
                    Ad = h.Ad,
                    GuncelTutarStr = $"{artis:N2} {h.ParaBirimi?.Sembol ?? "₺"}",
                    HedefTutarStr = $"{h.HedefTutar:N2} {h.ParaBirimi?.Sembol ?? "₺"}",
                    ProgressBarWidth = (double)yuzde * 3, // approx width scale
                    YuzdeMetni = $"%{yuzde:N0} Tamamlandı",
                    ProgressBrush = yuzde >= 100 ? "#10B981" : "#F59E0B"
                });
            }
            DashboardHedeflerListesi.ItemsSource = hedefModeller;

            // Bütçe Özeti Yükle
            var butceler = _dbContext.Butceler
                .Include(b => b.Kategori)
                .Where(b => b.OlusturanId == _kullaniciId)
                .ToList();

            var butceModeller = new List<DashboardButceModel>();
            foreach (var b in butceler)
            {
                decimal harcanan = aylikIslemler
                    .Where(i => i.KategoriId == b.KategoriId)
                    .Sum(i => i.TutarTL);

                double yuzde = b.AylikLimit > 0 ? (double)(harcanan * 100 / b.AylikLimit) : 0;
                if (yuzde > 100) yuzde = 100;

                string renk = "#4CAF50"; // Yeşil
                if (yuzde > 90) renk = "#F44336"; // Kırmızı
                else if (yuzde > 75) renk = "#FF9800"; // Turuncu

                butceModeller.Add(new DashboardButceModel
                {
                    KategoriAdi = b.Kategori?.Ad ?? "Bilinmiyor",
                    Harcanan = harcanan,
                    HarcananStr = $"{harcanan:N2} ₺",
                    Limit = b.AylikLimit,
                    LimitStr = $"{b.AylikLimit:N2} ₺",
                    Yuzde = yuzde,
                    DurumRenk = renk
                });
            }

            OzetButcelerItemsControl.ItemsSource = butceModeller.OrderByDescending(b => b.Yuzde).Take(4).ToList();
            BosButceMesajiTextBlock.Visibility = butceModeller.Any() ? Visibility.Collapsed : Visibility.Visible;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Dashboard verileri yüklenirken hata oluştu.");
        }
    }

    // ─── HESAP MAKİNESİ MANTIĞI ────────────────────────────────────────────────────────
    
    private string _calcMevcutSayi = "0";
    private string _calcOncekiSayi = "";
    private string _calcIslem = "";
    private bool _calcYeniSayiBasla = false;

    private void CalcRakam_Click(object sender, RoutedEventArgs e)
    {
        var btn = sender as System.Windows.Controls.Button;
        string rakam = btn?.Content.ToString() ?? "";

        if (CalcSonucText.Text == "0" || _calcYeniSayiBasla || CalcSonucText.Text == "Hata")
        {
            CalcSonucText.Text = rakam;
            _calcYeniSayiBasla = false;
        }
        else
        {
            CalcSonucText.Text += rakam;
        }
        _calcMevcutSayi = CalcSonucText.Text;
    }

    private void CalcIslem_Click(object sender, RoutedEventArgs e)
    {
        var btn = sender as System.Windows.Controls.Button;
        string islem = btn?.Content.ToString() ?? "";

        if (islem == "%")
        {
            if (double.TryParse(_calcMevcutSayi, out double sayi))
            {
                _calcMevcutSayi = (sayi / 100).ToString();
                CalcSonucText.Text = _calcMevcutSayi;
            }
            return;
        }

        if (!_calcYeniSayiBasla && !string.IsNullOrEmpty(_calcOncekiSayi))
        {
            CalcEsittir_Click(null, null);
        }

        _calcOncekiSayi = CalcSonucText.Text;
        _calcIslem = islem;
        _calcYeniSayiBasla = true;
        CalcIslemText.Text = $"{_calcOncekiSayi} {_calcIslem}";
    }

    private void CalcEsittir_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_calcOncekiSayi) || string.IsNullOrEmpty(_calcIslem))
            return;

        if (double.TryParse(_calcOncekiSayi, out double sayi1) && double.TryParse(_calcMevcutSayi, out double sayi2))
        {
            double sonuc = 0;
            switch (_calcIslem)
            {
                case "+": sonuc = sayi1 + sayi2; break;
                case "-": sonuc = sayi1 - sayi2; break;
                case "×": sonuc = sayi1 * sayi2; break;
                case "÷": 
                    if (sayi2 != 0) sonuc = sayi1 / sayi2; 
                    else { CalcSonucText.Text = "Hata"; return; }
                    break;
            }

            CalcSonucText.Text = sonuc.ToString();
            CalcIslemText.Text = "";
            _calcOncekiSayi = "";
            _calcMevcutSayi = sonuc.ToString();
            _calcYeniSayiBasla = true;
        }
    }

    private void CalcTemizle_Click(object sender, RoutedEventArgs e)
    {
        _calcMevcutSayi = "0";
        _calcOncekiSayi = "";
        _calcIslem = "";
        _calcYeniSayiBasla = false;
        CalcSonucText.Text = "0";
        CalcIslemText.Text = "";
    }

    private void CalcSil_Click(object sender, RoutedEventArgs e)
    {
        if (CalcSonucText.Text.Length > 1 && CalcSonucText.Text != "Hata")
        {
            CalcSonucText.Text = CalcSonucText.Text.Substring(0, CalcSonucText.Text.Length - 1);
        }
        else
        {
            CalcSonucText.Text = "0";
        }
        _calcMevcutSayi = CalcSonucText.Text;
    }

    private void CalcVirgul_Click(object sender, RoutedEventArgs e)
    {
        if (!CalcSonucText.Text.Contains(","))
        {
            CalcSonucText.Text += ",";
            _calcMevcutSayi = CalcSonucText.Text;
            _calcYeniSayiBasla = false;
        }
    }

    private void CalcKopyala_Click(object sender, RoutedEventArgs e)
    {
        if (CalcSonucText.Text != "Hata")
        {
            Clipboard.SetText(CalcSonucText.Text);
            
            var eskiTitle = this.Title;
            this.Title = "ZEYTECH Teknoloji - Pano'ya Kopyalandı âœ“";
            
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (s, args) => 
            { 
                this.Title = eskiTitle; 
                timer.Stop(); 
            };
            timer.Start();
        }
    }

    // ─── SİDEBAR NAVİGASYON WRAPPERS (Button.Click → RoutedEventArgs) ─────────
    private void IslemListesiKart_Click(object sender, RoutedEventArgs e)
    {
        var islemListesi = new IslemListesi(_kullaniciId);
        islemListesi.ShowDialog();
        OzetleriYukle();
    }

    private void ButcelerKart_Click(object sender, RoutedEventArgs e)
    {
        var butcePenceresi = new ButceYonetimi(_kullaniciId);
        butcePenceresi.Owner = this;
        butcePenceresi.ShowDialog();
        OzetleriYukle();
    }

    private void HedeflerKart_Click(object sender, RoutedEventArgs e)
    {
        var hedefPenceresi = new HedefYonetimi(_kullaniciId);
        hedefPenceresi.Owner = this;
        hedefPenceresi.ShowDialog();
        OzetleriYukle();
    }

    private void RaporlarKart_Click(object sender, RoutedEventArgs e)
    {
        var raporlarPenceresi = new RaporlarPenceresi(_kullaniciId);
        raporlarPenceresi.ShowDialog();
    }

    private void AyarlarKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new AyarlarPenceresi(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
        OzetleriYukle();
        ProfilBilgileriniYukle();
    }

    // ─── YENİ SIDEBAR HANDLER'LARI ─────────────────────────────────────────
    private void DashboardButonu_Click(object sender, RoutedEventArgs e)
    {
        OzetleriYukle();
        try
        {
            IcerikScrollViewer.ScrollToTop();
        }
        catch { }
        
        FinansalKokpitPaneli.Visibility = Visibility.Collapsed;
        YonetimPaneliContainer.Visibility = Visibility.Collapsed;
        AnaDashboardPaneli.Visibility = Visibility.Visible;
        
        AktifSayfayiGuncelle("GenelBakis");
        var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
        string tamAd = kullanici != null && !string.IsNullOrWhiteSpace(kullanici.TamAd) ? kullanici.TamAd : "Kullanıcı";
        HosgeldinizTextBlock.Text = $"Hoş Geldiniz, {tamAd}!";
    }

    private void AkilliPanoButonu_Click(object sender, RoutedEventArgs e)
    {
        WidgetleriYukle(); 
        try
        {
            IcerikScrollViewer.ScrollToTop();
        }
        catch { }
        
        AnaDashboardPaneli.Visibility = Visibility.Collapsed;
        YonetimPaneliContainer.Visibility = Visibility.Collapsed;
        FinansalKokpitPaneli.Visibility = Visibility.Visible;
        
        AktifSayfayiGuncelle("AkilliPano");
    }

    private void AktifSayfayiGuncelle(string sayfa)
    {
        GenelBakisSidebarButonu.Background = System.Windows.Media.Brushes.Transparent;
        AkilliPanoSidebarButonu.Background = System.Windows.Media.Brushes.Transparent;
        YonetimPaneliButon.Background = System.Windows.Media.Brushes.Transparent;

        var hoverBrush = Application.Current.TryFindResource("SidebarHover") as System.Windows.Media.Brush 
            ?? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 41, 59));

        switch (sayfa)
        {
            case "GenelBakis":
                GenelBakisSidebarButonu.Background = hoverBrush;
                SayfaBasligiTextBlock.Text = "Genel Bakış";
                break;
            case "AkilliPano":
                AkilliPanoSidebarButonu.Background = hoverBrush;
                SayfaBasligiTextBlock.Text = "Akıllı Pano";
                break;
            case "YonetimPaneli":
                YonetimPaneliButon.Background = hoverBrush;
                SayfaBasligiTextBlock.Text = "Yönetim Paneli";
                break;
        }
    }

    public void Yonlendir(string hedef)
    {
        try
        {
            switch (hedef)
            {
                case "Islemler":
                    IslemListesiKart_Click(null, new RoutedEventArgs());
                    break;
                case "Butce":
                    ButcelerKart_Click(null, new RoutedEventArgs());
                    break;
                case "Hedefler":
                    HedeflerKart_Click(null, new RoutedEventArgs());
                    break;
                case "Abonelikler":
                    AbonelikYonetimiKart_Click(null, new RoutedEventArgs());
                    break;

                case "Kasalar":
                    KasaYonetimiButonu_Click(null, new RoutedEventArgs());
                    break;
                case "FinansalDurum":
                    FinansalDurumKart_Click(null, new RoutedEventArgs());
                    break;
                case "GelismisAnaliz":
                    GelismisAnalizlerKart_Click(null, new RoutedEventArgs());
                    break;
                case "NakitAkisi":
                    FinansalDurumKart_Click(null, new RoutedEventArgs());
                    break;
                case "HarcamaDagilimi":
                    GelismisAnalizlerKart_Click(null, new RoutedEventArgs());
                    break;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, $"Yonlendir hatası. Hedef: {hedef}");
        }
    }

    private void AboneliklerKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new AbonelikYonetimi(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
        OzetleriYukle();
    }

    private void ButcelerPenceresiKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new ButceYonetimi(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
        OzetleriYukle();
    }

    private void HedeflerPenceresiKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new HedefYonetimi(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
        OzetleriYukle();
    }

    private void AbonelikYonetimiKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new AbonelikYonetimi(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
        OzetleriYukle();
    }



    private void GelismisAnalizlerKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new GelismisAnalizler(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
    }

    private void FinansalDurumKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new FinansalDurumPenceresi(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
    }

    private void AkilliEkleKart_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new AkilliIslemEklePenceresi(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
        OzetleriYukle();
    }


    // â”€â”€â”€ KLAVYE ENTEGRASYONU â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if ((e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9) || (e.Key >= Key.D0 && e.Key <= Key.D9))
        {
            string rakam = "";
            if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9) rakam = (e.Key - Key.NumPad0).ToString();
            else rakam = (e.Key - Key.D0).ToString();
            
            SimulateCalcButton(rakam, true);
            e.Handled = true;
        }
        else if (e.Key == Key.Add || e.Key == Key.OemPlus) { SimulateCalcButton("+", false); e.Handled = true; }
        else if (e.Key == Key.Subtract || e.Key == Key.OemMinus) { SimulateCalcButton("-", false); e.Handled = true; }
        else if (e.Key == Key.Multiply) { SimulateCalcButton("×", false); e.Handled = true; }
        else if (e.Key == Key.Divide) { SimulateCalcButton("÷", false); e.Handled = true; }
        else if (e.Key == Key.Enter) { CalcEsittir_Click(null, null); e.Handled = true; }
        else if (e.Key == Key.Escape) { CalcTemizle_Click(null, null); e.Handled = true; }
        else if (e.Key == Key.Back) { CalcSil_Click(null, null); e.Handled = true; }
        else if (e.Key == Key.Decimal || e.Key == Key.OemComma || e.Key == Key.OemPeriod) { CalcVirgul_Click(null, null); e.Handled = true; }
    }

    private void SimulateCalcButton(string val, bool isNumber)
    {
        var btn = new System.Windows.Controls.Button { Content = val };
        if (isNumber)
        {
            CalcRakam_Click(btn, null);
        }
        else
        {
            CalcIslem_Click(btn, null);
        }
    }

    // ─── DASHBOARD ÖZELLEŞTİRME ───────────────────────────────────────────────

    private void DashboardOzelleştir_Click(object sender, RoutedEventArgs e)
    {
        DashboardAyarPaneli.Visibility = DashboardAyarPaneli.Visibility == Visibility.Visible 
            ? Visibility.Collapsed 
            : Visibility.Visible;
    }

    private void KartGorunurlukDegisti(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        
        GelirKarti.Visibility = ChkKartGelir.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        GiderKarti.Visibility = ChkKartGider.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        BakiyeKarti.Visibility = ChkKartBakiye.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        
        KasaBolumu.Visibility = ChkKartKasa.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        HizliIslemlerBolumu.Visibility = ChkKartHizliIslem.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ButceTakipSection.Visibility = ChkKartButceTakip.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        GrafikBolumu.Visibility = ChkKartGrafik.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PiyasaBolumu.Visibility = ChkKartPiyasa.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        HesapMakinesiBorder.Visibility = ChkKartHesapMakinesi.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        if (ChkKartKasa.IsChecked != true && ChkKartHesapMakinesi.IsChecked != true)
            KasaVeHesapGrid.Visibility = Visibility.Collapsed;
        else
            KasaVeHesapGrid.Visibility = Visibility.Visible;
        
        DashboardAyarlariniKaydet();
    }

    private string DashboardCfgPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
        "Zeytech.GelirGiderTakip", $"dashboard_{_kullaniciId}.cfg");

    private void DashboardAyarlariniKaydet()
    {
        try
        {
            var config = $"{ChkKartGelir.IsChecked},{ChkKartGider.IsChecked},{ChkKartBakiye.IsChecked},{ChkKartKasa.IsChecked},{ChkKartHizliIslem.IsChecked},{ChkKartGrafik.IsChecked},{ChkKartPiyasa.IsChecked},{ChkKartHesapMakinesi.IsChecked},{ChkKartButceTakip.IsChecked}";
            var directory = System.IO.Path.GetDirectoryName(DashboardCfgPath);
            if (!System.IO.Directory.Exists(directory)) System.IO.Directory.CreateDirectory(directory!);
            System.IO.File.WriteAllText(DashboardCfgPath, config);
        }
        catch { }
    }

    private void DashboardAyarlariniYukle()
    {
        try
        {
            if (System.IO.File.Exists(DashboardCfgPath))
            {
                var ayarlar = System.IO.File.ReadAllText(DashboardCfgPath).Split(',');
                if (ayarlar.Length >= 8)
                {
                    ChkKartGelir.IsChecked = bool.Parse(ayarlar[0]);
                    ChkKartGider.IsChecked = bool.Parse(ayarlar[1]);
                    ChkKartBakiye.IsChecked = bool.Parse(ayarlar[2]);
                    ChkKartKasa.IsChecked = bool.Parse(ayarlar[3]);
                    ChkKartHizliIslem.IsChecked = bool.Parse(ayarlar[4]);
                    ChkKartGrafik.IsChecked = bool.Parse(ayarlar[5]);
                    ChkKartPiyasa.IsChecked = bool.Parse(ayarlar[6]);
                    ChkKartHesapMakinesi.IsChecked = bool.Parse(ayarlar[7]);
                }
                if (ayarlar.Length >= 9)
                {
                    ChkKartButceTakip.IsChecked = bool.Parse(ayarlar[8]);
                }
            }
        }
        catch { }
    }


    private void YeniIslemKart_MouseDown(object sender, MouseButtonEventArgs e) => YeniIslemKart_Click(sender, new RoutedEventArgs());
    private void ExcelAktarimKart_MouseDown(object sender, MouseButtonEventArgs e) => ExcelAktarimKart_Click(sender, new RoutedEventArgs());
    private void IslemListesiKart_MouseDown(object sender, MouseButtonEventArgs e) => IslemListesiKart_Click(sender, new RoutedEventArgs());
    private void RaporlarKart_MouseDown(object sender, MouseButtonEventArgs e) => RaporlarKart_Click(sender, new RoutedEventArgs());
    private void AyarlarKart_MouseDown(object sender, MouseButtonEventArgs e) => AyarlarKart_Click(sender, new RoutedEventArgs());
    private void FinansalDurumKart_MouseDown(object sender, MouseButtonEventArgs e) => FinansalDurumKart_Click(sender, new RoutedEventArgs());
    private void AkilliEkleKart_MouseDown(object sender, MouseButtonEventArgs e) => AkilliEkleKart_Click(sender, new RoutedEventArgs());
    private void ButcelerKart_MouseDown(object sender, MouseButtonEventArgs e) => ButcelerKart_Click(sender, new RoutedEventArgs());
    private void AboneliklerKart_MouseDown(object sender, MouseButtonEventArgs e) => AboneliklerKart_Click(sender, new RoutedEventArgs());
    private void HedeflerKart_MouseDown(object sender, MouseButtonEventArgs e) => HedeflerKart_Click(sender, new RoutedEventArgs());






    private void WidgetAyarlarButonu_Click(object sender, RoutedEventArgs e)
    {
        var ayarPenceresi = new WidgetAyarlariPenceresi(_kullaniciId);
        ayarPenceresi.Owner = this;
        ayarPenceresi.ShowDialog();
        WidgetleriYukle();
    }

    public void WidgetleriYukle()
    {
        try
        {
            WidgetContainer.Children.Clear();

            var seciliWidgetlarStr = Zeytech.GelirGiderTakip.UI.Yardimcilar.KullaniciAyarlariYardimcisi.AyarOku(
                _kullaniciId, "SeciliWidgetlar", 
                "AylikNakitAkisi:Wide,HarcamaDagilimi:Normal,Hedefler:Normal,Abonelikler:Normal,SonIslemler:Wide,ButceDurum:Normal,KasaDurumlari:Normal,Piyasa:Normal,HizliIslemler:Normal,Analiz:Normal,HesapMakinesi:Normal,ExcelPdfAktarim:Normal");
            var seciliList = seciliWidgetlarStr.Split(',', StringSplitOptions.RemoveEmptyEntries);

            if (seciliList.Length == 0)
            {
                BosPanelMesaji.Visibility = Visibility.Visible;
                return;
            }

            BosPanelMesaji.Visibility = Visibility.Collapsed;

            foreach (var token in seciliList)
            {
                var parts = token.Split(':');
                var widgetKodu = parts[0];
                var boyut = parts.Length > 1 ? parts[1] : "Normal";

                UserControl widgetUc = null;
                switch (widgetKodu)
                {
                    case "AylikNakitAkisi":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.AylikNakitAkisiWidget(_kullaniciId);
                        break;
                    case "HarcamaDagilimi":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.HarcamaDagilimiWidget(_kullaniciId);
                        break;
                    case "Hedefler":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.HedeflerWidget(_kullaniciId);
                        break;
                    case "Abonelikler":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.AboneliklerWidget(_kullaniciId);
                        break;

                    case "SonIslemler":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.SonIslemlerWidget(_kullaniciId);
                        break;
                    case "KasaDurumlari":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.KasaDurumlariWidget(_kullaniciId);
                        break;
                    case "ButceDurum":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.ButceDurumWidget(_kullaniciId);
                        break;
                    case "Piyasa":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.PiyasaWidget(_kullaniciId);
                        break;
                    case "HizliIslemler":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.HizliIslemlerWidget(_kullaniciId);
                        break;
                    case "Analiz":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.AnalizWidget(_kullaniciId);
                        break;
                    case "HesapMakinesi":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.HesapMakinesiWidget(_kullaniciId);
                        break;
                    case "ExcelPdfAktarim":
                        widgetUc = new Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar.ExcelPdfAktarimWidget(_kullaniciId);
                        break;
                }

                if (widgetUc != null)
                {
                    widgetUc.Margin = new Thickness(10);
                    
                    // Standart Boyut
                    widgetUc.Width = 350;
                    widgetUc.Height = 330;

                    // Sürükle-bırak olayları
                    widgetUc.Tag = widgetKodu;
                    widgetUc.AllowDrop = true;
                    widgetUc.PreviewMouseLeftButtonDown += WidgetUc_PreviewMouseLeftButtonDown;
                    widgetUc.MouseMove += WidgetUc_MouseMove;
                    widgetUc.DragOver += WidgetUc_DragOver;
                    widgetUc.Drop += WidgetUc_Drop;

                    WidgetContainer.Children.Add(widgetUc);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Widgetlar yüklenirken bir hata oluştu:\n" + ex.Message + "\n\n" + ex.StackTrace, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void KasaKarti_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is int kasaId)
        {
            var kasaYonetimi = new KasaYonetimi(_kullaniciId, kasaId);
            kasaYonetimi.ShowDialog();
            OzetleriYukle();
        }
    }

    private void PiyasaKarti_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is string kurKodu)
        {
            var kurBilgisi = _sonKurlar.FirstOrDefault(k => k.Kod == kurKodu);
            if (kurBilgisi != null)
            {
                var detayPencere = new PiyasaDetayPenceresi(kurBilgisi);
                detayPencere.Owner = this;
                detayPencere.ShowDialog();
            }
        }
    }

    // --- DASHBOARD SIRALAMA ---
    public class SectionOrderItem
    {
        public string Name { get; set; } = "";
        public string DisplayName { get; set; } = "";
    }

    private readonly List<SectionOrderItem> _allSections = new()
    {
        new SectionOrderItem { Name = "OzetKartlarSection", DisplayName = "Özet Gelir/Gider/Bakiye Kartları" },
        new SectionOrderItem { Name = "KasaSection", DisplayName = "Kasalarım ve Hesap Makinesi" },
        new SectionOrderItem { Name = "HizliIslemlerBolumu", DisplayName = "Hızlı İşlemler Menüsü" },
        new SectionOrderItem { Name = "GrafikBolumu", DisplayName = "30 Günlük Finansal Grafik" },
        new SectionOrderItem { Name = "PiyasaBolumu", DisplayName = "Canlı Döviz Kurları" },
        new SectionOrderItem { Name = "ButceTakipSection", DisplayName = "Bütçe Takibi" },
        new SectionOrderItem { Name = "HedeflerBolumu", DisplayName = "Tasarruf Hedefleri" }
    };

    private string DashboardOrderCfgPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
        "Zeytech.GelirGiderTakip", $"dashboard_order_{_kullaniciId}.cfg");

    private void DashboardSiraYukle()
    {
        try
        {
            List<string> order = new();
            if (System.IO.File.Exists(DashboardOrderCfgPath))
            {
                var lines = System.IO.File.ReadAllLines(DashboardOrderCfgPath);
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    if (!string.IsNullOrEmpty(trimmed) && _allSections.Any(s => s.Name == trimmed))
                    {
                        order.Add(trimmed);
                    }
                }
            }

            // Eksik veya bozuksa varsayılana tamamla
            foreach (var sec in _allSections)
            {
                if (!order.Contains(sec.Name))
                {
                    order.Add(sec.Name);
                }
            }

            // ListBox'ı doldur
            var sortedList = order.Select(name => _allSections.First(s => s.Name == name)).ToList();
            LstSectionOrder.ItemsSource = null;
            LstSectionOrder.ItemsSource = sortedList;

            DashboardSiraUygula(order);
        }
        catch { }
    }

    private void DashboardSiraUygula(List<string> order)
    {
        try
        {
            SortableSectionsContainer.Children.Clear();
            foreach (var name in order)
            {
                try 
                {
                    if (name == "OzetKartlarSection") SortableSectionsContainer.Children.Add(OzetKartlarSection);
                    else if (name == "KasaSection") SortableSectionsContainer.Children.Add(KasaSection);
                    else if (name == "HizliIslemlerBolumu") SortableSectionsContainer.Children.Add(HizliIslemlerBolumu);
                    else if (name == "GrafikBolumu") SortableSectionsContainer.Children.Add(GrafikBolumu);
                    else if (name == "PiyasaBolumu") SortableSectionsContainer.Children.Add(PiyasaBolumu);
                    else if (name == "ButceTakipSection") SortableSectionsContainer.Children.Add(ButceTakipSection);
                    else if (name == "HedeflerBolumu") SortableSectionsContainer.Children.Add(HedeflerBolumu);
                }
                catch { }
            }
        }
        catch { }
    }

    private void DashboardSiraKaydet()
    {
        try
        {
            var items = LstSectionOrder.ItemsSource as List<SectionOrderItem>;
            if (items != null)
            {
                var names = items.Select(i => i.Name).ToList();
                var directory = System.IO.Path.GetDirectoryName(DashboardOrderCfgPath);
                if (!System.IO.Directory.Exists(directory)) System.IO.Directory.CreateDirectory(directory!);
                System.IO.File.WriteAllLines(DashboardOrderCfgPath, names);
                DashboardSiraUygula(names);
            }
        }
        catch { }
    }

    private void BtnYukariTasi_Click(object sender, RoutedEventArgs e)
    {
        var selectedIndex = LstSectionOrder.SelectedIndex;
        if (selectedIndex > 0)
        {
            var items = LstSectionOrder.ItemsSource as List<SectionOrderItem>;
            if (items != null)
            {
                var list = items.ToList();
                var temp = list[selectedIndex];
                list[selectedIndex] = list[selectedIndex - 1];
                list[selectedIndex - 1] = temp;

                LstSectionOrder.ItemsSource = list;
                LstSectionOrder.SelectedIndex = selectedIndex - 1;
                DashboardSiraKaydet();
            }
        }
    }

    private void BtnAsagiTasi_Click(object sender, RoutedEventArgs e)
    {
        var selectedIndex = LstSectionOrder.SelectedIndex;
        var items = LstSectionOrder.ItemsSource as List<SectionOrderItem>;
        if (items != null && selectedIndex >= 0 && selectedIndex < items.Count - 1)
        {
            var list = items.ToList();
            var temp = list[selectedIndex];
            list[selectedIndex] = list[selectedIndex + 1];
            list[selectedIndex + 1] = temp;

            LstSectionOrder.ItemsSource = list;
            LstSectionOrder.SelectedIndex = selectedIndex + 1;
            DashboardSiraKaydet();
        }
    }


    private void BtnVarsayilanSira_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (System.IO.File.Exists(DashboardOrderCfgPath))
            {
                System.IO.File.Delete(DashboardOrderCfgPath);
            }
            DashboardSiraYukle();
        }
        catch { }
    }

    private Point _widgetDragStartPoint;

    private void WidgetUc_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var originalSource = e.OriginalSource as DependencyObject;
        if (FindVisualParent<Button>(originalSource) != null ||
            FindVisualParent<ComboBox>(originalSource) != null ||
            FindVisualParent<TextBox>(originalSource) != null ||
            FindVisualParent<DataGrid>(originalSource) != null ||
            (originalSource != null && (originalSource.GetType().Name.Contains("Chart") ||
                                        originalSource.GetType().Name.Contains("Plot") ||
                                        originalSource.GetType().Name.Contains("Series"))))
        {
            return;
        }

        _widgetDragStartPoint = e.GetPosition(null);
    }

    private void WidgetUc_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && sender is UIElement dragSource)
        {
            var position = e.GetPosition(null);
            if (Math.Abs(position.X - _widgetDragStartPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(position.Y - _widgetDragStartPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                DragDrop.DoDragDrop(dragSource, dragSource, DragDropEffects.Move);
            }
        }
    }

    private void WidgetUc_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(sender.GetType()))
        {
            e.Effects = DragDropEffects.Move;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void WidgetUc_Drop(object sender, DragEventArgs e)
    {
        var sourceWidget = e.Data.GetData(e.Data.GetFormats()[0]) as UserControl;
        var targetWidget = sender as UserControl;

        if (sourceWidget != null && targetWidget != null && sourceWidget != targetWidget)
        {
            string sourceKod = sourceWidget.Tag as string;
            string targetKod = targetWidget.Tag as string;

            if (!string.IsNullOrEmpty(sourceKod) && !string.IsNullOrEmpty(targetKod))
            {
                ReorderWidgetsInConfig(sourceKod, targetKod);
            }
        }
    }

    private void ReorderWidgetsInConfig(string sourceKod, string targetKod)
    {
        try
        {
            var seciliWidgetlarStr = Zeytech.GelirGiderTakip.UI.Yardimcilar.KullaniciAyarlariYardimcisi.AyarOku(
                _kullaniciId, "SeciliWidgetlar", 
                "AylikNakitAkisi:Wide,HarcamaDagilimi:Normal,Hedefler:Normal,Abonelikler:Normal,SonIslemler:Wide,ButceDurum:Normal,KasaDurumlari:Normal,Piyasa:Normal,HizliIslemler:Normal,Analiz:Normal,HesapMakinesi:Normal,ExcelPdfAktarim:Normal");
            
            var list = seciliWidgetlarStr.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
            
            int sourceIdx = list.FindIndex(x => x.StartsWith(sourceKod + ":") || x == sourceKod);
            int targetIdx = list.FindIndex(x => x.StartsWith(targetKod + ":") || x == targetKod);

            if (sourceIdx >= 0 && targetIdx >= 0 && sourceIdx != targetIdx)
            {
                string sourceItem = list[sourceIdx];
                list.RemoveAt(sourceIdx);
                list.Insert(targetIdx, sourceItem);

                var newConfig = string.Join(",", list);
                Zeytech.GelirGiderTakip.UI.Yardimcilar.KullaniciAyarlariYardimcisi.AyarYaz(_kullaniciId, "SeciliWidgetlar", newConfig);
                
                WidgetleriYukle();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Widget sırası değiştirilirken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static T? FindVisualParent<T>(DependencyObject? child) where T : DependencyObject
    {
        if (child == null) return null;
        var parentObject = VisualTreeHelper.GetParent(child);
        if (parentObject == null) return null;
        var parent = parentObject as T;
        if (parent != null) return parent;
        return FindVisualParent<T>(parentObject);
    }
}

public class KasaOzetModel
{
    public int KasaId { get; set; }
    public string KasaAdi { get; set; } = "";
    public List<BakiyeModel> Bakiyeler { get; set; } = new();
}

public class BakiyeModel
{
    public string Aciklama { get; set; } = "";
    public string Deger { get; set; } = "";
    public System.Windows.Media.Brush Renk { get; set; } = System.Windows.Media.Brushes.Black;
}

