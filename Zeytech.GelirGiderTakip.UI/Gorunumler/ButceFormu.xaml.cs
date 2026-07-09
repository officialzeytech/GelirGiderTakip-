using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class ButceFormu : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly Action? _yenilemeCallback;
    private readonly Butce? _duzenlenecekButce;

    public ButceFormu(int kullaniciId, Action? yenilemeCallback = null, Butce? duzenlenecekButce = null)
    {
        InitializeComponent();
        
        _kullaniciId = kullaniciId;
        _yenilemeCallback = yenilemeCallback;
        _duzenlenecekButce = duzenlenecekButce;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        if (_duzenlenecekButce != null)
        {
            this.Title = "Bütçe Düzenle";
            BaslikTextBlock.Text = "Bütçe Düzenle";
        }
        
        VerileriYukle();
    }

    private void VerileriYukle()
    {
        try
        {
            var adminId = _dbContext.Kullanicilar.Any() ? _dbContext.Kullanicilar.Min(u => u.Id) : 1;
            var kategoriler = _dbContext.Kategoriler
                .Where(k => k.Tur == "Gider" && k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
                .ToList();
            KategoriComboBox.ItemsSource = kategoriler;

            if (_duzenlenecekButce != null)
            {
                KategoriComboBox.SelectedValue = _duzenlenecekButce.KategoriId;
                LimitTextBox.Text = _duzenlenecekButce.AylikLimit.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",");
                KategoriComboBox.IsEnabled = false; // Kategoriyi değiştirme, bütçeler kategoriye özeldir
            }
            else if (kategoriler.Any())
            {
                KategoriComboBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata: {ex.Message}");
        }
    }

    private void LimitTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        Regex regex = new Regex(@"^[0-9.,]+$");
        e.Handled = !regex.IsMatch(e.Text);
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        HataMesajiTextBlock.Visibility = Visibility.Collapsed;

        try
        {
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
                HataGoster("Lütfen bir kategori seçin veya yazın!");
                return;
            }

            if (string.IsNullOrWhiteSpace(LimitTextBox.Text) || 
                !UIYardimcisi.KulturBagimsizDecimalParse(LimitTextBox.Text, out decimal limit) || 
                limit <= 0)
            {
                HataGoster("Geçerli bir limit girin!");
                return;
            }

            if (_duzenlenecekButce == null)
            {
                // Aynı kategoriye ait başka bütçe var mı kontrolü
                bool varMi = _dbContext.Butceler.Any(b => b.KategoriId == kategoriId && b.Aktifmi);
                if (varMi)
                {
                    HataGoster("Bu kategori için zaten bir bütçe oluşturulmuş!");
                    return;
                }
            }



            var butce = _duzenlenecekButce ?? new Butce();
            
            butce.KategoriId = kategoriId;
            butce.AylikLimit = limit;
            
            if (_duzenlenecekButce == null)
            {
                butce.OlusturanId = _kullaniciId;
                butce.OlusturmaTarihi = DateTime.Now;
                _dbContext.Butceler.Add(butce);
            }
            else
            {
                var trackedEntity = _dbContext.ChangeTracker.Entries<Butce>().FirstOrDefault(e => e.Entity.Id == butce.Id);
                if (trackedEntity != null && trackedEntity.Entity != butce)
                {
                    trackedEntity.State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                }
                _dbContext.Butceler.Update(butce);
            }
            
            _dbContext.SaveChanges();
            
            string logTipi = _duzenlenecekButce == null ? "Bütçe Ekleme" : "Bütçe Güncelleme";
            string kategoriAdi = _dbContext.Kategoriler.Find(kategoriId)?.Ad ?? "Bilinmeyen Kategori";
            AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, logTipi, $"'{kategoriAdi}' kategorisi için bütçe (Limit: {limit:N2}) işlemi yapıldı.");
            
            UIYardimcisi.BasariGoster("Bütçe başarıyla kaydedildi!");
            
            _yenilemeCallback?.Invoke();
            this.DialogResult = true;
            this.Close();
        }
        catch (Exception ex)
        {
            HataGoster($"Kaydedilirken hata: {ex.Message}");
        }
    }

    private void HataGoster(string mesaj)
    {
        HataMesajiTextBlock.Text = mesaj;
        HataMesajiTextBlock.Visibility = Visibility.Visible;
    }

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        this.DialogResult = false;
        this.Close();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            this.Close();
        }
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}
