using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using System.Linq;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class ButceYonetimi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;

    public ButceYonetimi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        VerileriYukle();
    }

    private void VerileriYukle()
    {
        try
        {
            var adminId = _dbContext.Kullanicilar.Any() ? _dbContext.Kullanicilar.Min(u => u.Id) : 1;
            var giderKategorileri = _dbContext.Kategoriler
                .Where(k => k.Tur == "Gider" && k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
                .ToList();
            KategoriComboBox.ItemsSource = giderKategorileri;
            if (giderKategorileri.Any()) KategoriComboBox.SelectedIndex = 0;

            ButceleriYukle();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Veriler yüklenirken hata: " + ex.Message);
        }
    }

    private void ButceleriYukle()
    {
        try
        {
            var butceler = _dbContext.Butceler
                .Where(b => b.Aktifmi && b.OlusturanId == _kullaniciId)
                .Select(b => new { b.Id, b.KategoriId, b.AylikLimit, KategoriAdi = b.Kategori.Ad })
                .ToList();

            var buAyBasi = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var buAySonu = buAyBasi.AddMonths(1).AddDays(-1);

            var islemler = _dbContext.Islemler
                .Where(i => i.OlusturanId == _kullaniciId &&
                            i.Tur == "Gider" &&
                            i.IslemTarihi >= buAyBasi &&
                            i.IslemTarihi <= buAySonu)
                .ToList();

            var viewModeller = new List<ButceViewModel>();

            foreach (var b in butceler)
            {
                var harcanan = islemler.Where(i => i.KategoriId == b.KategoriId).Sum(i => i.TutarTL);
                var yuzde = b.AylikLimit > 0 ? (double)(harcanan * 100 / b.AylikLimit) : 0;
                
                string renk = "#4CAF50"; // Yesil
                string durumMetni = "İyi Durumda";
                string uyariMesaji = "";
                Visibility uyariGoster = Visibility.Collapsed;

                if (yuzde >= 100)
                {
                    renk = "#F44336"; // Kırmızı
                    durumMetni = "Limit Aşıldı!";
                    uyariMesaji = "Dikkat: Bu kategori için aylık bütçe limitinizi aştınız!";
                    uyariGoster = Visibility.Visible;
                }
                else if (yuzde >= 80)
                {
                    renk = "#FF9800"; // Turuncu
                    durumMetni = "Kritik Seviye";
                    uyariMesaji = "Uyarı: Bütçe limitinizin %80'ine ulaştınız.";
                    uyariGoster = Visibility.Visible;
                }

                var realButce = _dbContext.Butceler.Find(b.Id);
                decimal kalan = b.AylikLimit - harcanan;
                viewModeller.Add(new ButceViewModel
                {
                    Id = b.Id,
                    OrjinalButce = realButce,
                    KategoriAdi = b.KategoriAdi,
                    LimitStr = $"{b.AylikLimit:N2} ₺",
                    HarcananStr = $"{harcanan:N2} ₺",
                    KalanStr = kalan >= 0 ? $"{kalan:N2} ₺" : $"-{Math.Abs(kalan):N2} ₺",
                    Yuzde = yuzde > 100 ? 100 : yuzde,
                    DurumRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString(renk)),
                    DurumMetni = durumMetni,
                    UyariMesaji = uyariMesaji,
                    UyariGoster = uyariGoster
                });
            }

            ButcelerItemsControl.ItemsSource = viewModeller;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Bütçeler yüklenirken hata: " + ex.Message);
        }
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        if (!UIYardimcisi.KulturBagimsizDecimalParse(LimitTextBox.Text, out decimal limit) || limit <= 0)
        {
            UIYardimcisi.UyariGoster("Lütfen geçerli bir limit girin.");
            return;
        }

        int kategoriId = 0;
        var seciliKat = KategoriComboBox.SelectedItem as Kategori;
        var typedText = KategoriComboBox.Text.Trim();

        if (seciliKat != null && seciliKat.Ad.Equals(typedText, StringComparison.OrdinalIgnoreCase))
        {
            kategoriId = seciliKat.Id;
        }
        else if (!string.IsNullOrWhiteSpace(typedText))
        {
            var adminId = _dbContext.Kullanicilar.Any() ? _dbContext.Kullanicilar.Min(u => u.Id) : 1;
            var mevcutKategori = _dbContext.Kategoriler
                .FirstOrDefault(k => k.Ad.ToLower() == typedText.ToLower() && 
                                    (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId));
            
            if (mevcutKategori != null)
            {
                kategoriId = mevcutKategori.Id;
            }
            else
            {
                var yeniKat = new Kategori
                {
                    Ad = typedText,
                    Tur = "Gider",
                    RenkKodu = "#EF4444",
                    Aktifmi = true,
                    OlusturmaTarihi = DateTime.Now,
                    OlusturanId = _kullaniciId
                };
                _dbContext.Kategoriler.Add(yeniKat);
                _dbContext.SaveChanges();
                kategoriId = yeniKat.Id;
            }
        }
        else
        {
            UIYardimcisi.UyariGoster("Lütfen bir kategori seçin veya yazın.");
            return;
        }

        var mevcutButce = _dbContext.Butceler.FirstOrDefault(b => b.KategoriId == kategoriId && b.Aktifmi && b.OlusturanId == _kullaniciId);

        if (mevcutButce != null)
        {
            mevcutButce.AylikLimit = limit;
        }
        else
        {
            _dbContext.Butceler.Add(new Butce
            {
                KategoriId = kategoriId,
                AylikLimit = limit,
                OlusturanId = _kullaniciId,
                OlusturmaTarihi = DateTime.Now,
                Aktifmi = true
            });
        }

        _dbContext.SaveChanges();
        UIYardimcisi.BasariGoster("Bütçe kaydedildi.");
        LimitTextBox.Clear();
        VerileriYukle();
    }

    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ButceViewModel vm && vm.OrjinalButce != null)
        {
            var form = new ButceFormu(_kullaniciId, () => {
                ButceleriYukle();
                VerileriYukle();
            }, vm.OrjinalButce);
            form.Owner = this;
            form.ShowDialog();
        }
    }

    private void IslemEkleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ButceViewModel vm && vm.OrjinalButce != null)
        {
            var form = new IslemFormu(_kullaniciId, () => {
                // İşlem ekledikten sonra bütçe ilerlemesini yenile
                ButceleriYukle();
                VerileriYukle();
            }, null, vm.OrjinalButce.KategoriId, true);
            
            form.Owner = this;
            form.ShowDialog();
        }
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ButceViewModel vm && vm.OrjinalButce != null)
        {
            // Şifre onayı al
            if (!SifreOnayPenceresi.SifreOnayiAl(this, _kullaniciId, "Bütçe Silme"))
            {
                return;
            }

            bool onay = UIYardimcisi.SoruSor($"{vm.KategoriAdi} bütçesini silmek istediğinize emin misiniz?", "Onay");
            if (onay)
            {
                try
                {
                    vm.OrjinalButce.Aktifmi = false;
                    _dbContext.SaveChanges();
                    ButceleriYukle();
                    UIYardimcisi.BasariGoster("Bütçe silindi.");
                }
                catch (Exception ex)
                {
                    UIYardimcisi.HataGoster($"Bütçe silinirken hata: {ex.Message}");
                }
            }
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            this.Close();
        }
    }

    private void Kapat_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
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

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            this.DragMove();
    }
}

public class ButceViewModel
{
    public int Id { get; set; }
    public Butce? OrjinalButce { get; set; }
    public string KategoriAdi { get; set; } = "";
    public string LimitStr { get; set; } = "";
    public string HarcananStr { get; set; } = "";
    public string KalanStr { get; set; } = "";
    public double Yuzde { get; set; }
    public SolidColorBrush DurumRenk { get; set; } = null!;
    public string DurumMetni { get; set; } = "";
    public string UyariMesaji { get; set; } = "";
    public Visibility UyariGoster { get; set; }
}
