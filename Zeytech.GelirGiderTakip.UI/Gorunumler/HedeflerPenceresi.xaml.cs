using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public class HedefGosterimModeli
{
    public int HedefId { get; set; }
    public string Ad { get; set; } = "";
    public decimal HedefTutar { get; set; }
    public decimal BirikenTutar { get; set; }
    public DateTime SonTarih { get; set; }
    public string ParaBirimiSembol { get; set; } = "₺";
    
    public double Yuzde => HedefTutar > 0 ? Math.Min(100, (double)(BirikenTutar / HedefTutar) * 100) : 0;
    
    public string BirikenTutarStr => $"{BirikenTutar:N2} {ParaBirimiSembol}";
    public string HedefTutarStr => $"{HedefTutar:N2} {ParaBirimiSembol}";
    public string YuzdeStr => $"%{Yuzde:N0}";
    
    public SolidColorBrush DurumRenk 
    {
        get 
        {
            if (Yuzde >= 100) return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50")); // Green
            if (Yuzde >= 50) return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2196F3"));  // Blue
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800")); // Orange
        }
    }

    public string KalanSureStr
    {
        get
        {
            if (Yuzde >= 100) return "Hedefe Ulaşıldı! 🎉";
            var fark = SonTarih.Date - DateTime.Now.Date;
            if (fark.TotalDays < 0) return "Süre Doldu!";
            if (fark.TotalDays == 0) return "Son Gün!";
            
            if (fark.TotalDays > 30)
            {
                int ay = (int)(fark.TotalDays / 30);
                return $"Kalan Süre: ~{ay} Ay";
            }
            return $"Kalan Süre: {fark.Days} Gün";
        }
    }
}

public partial class HedeflerPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;

    public HedeflerPenceresi(int kullaniciId)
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
            var hedefler = _dbContext.Hedefler
                .Include(h => h.Kasa)
                .Include(h => h.ParaBirimi)
                .Where(h => h.Aktifmi && h.OlusturanId == _kullaniciId)
                .ToList();

            var gosterimListesi = new List<HedefGosterimModeli>();

            foreach (var hedef in hedefler)
            {
                // Kasanın o anki bakiyesini hesapla (Aynı para biriminde olan işlemleri)
                var gelirler = _dbContext.Islemler
                    .Where(i => i.Tur == "Gelir" && i.KasaId == hedef.KasaId 
                             && i.ParaBirimiId == hedef.ParaBirimiId
                             && i.OlusturanId == _kullaniciId)
                    .Sum(i => i.Tutar);
                    
                var giderler = _dbContext.Islemler
                    .Where(i => i.Tur == "Gider" && i.KasaId == hedef.KasaId 
                             && i.ParaBirimiId == hedef.ParaBirimiId
                             && i.OlusturanId == _kullaniciId)
                    .Sum(i => i.Tutar);

                decimal bakiye = gelirler - giderler;
                if (bakiye < 0) bakiye = 0; // Negatif bakiyeyi 0 göster

                gosterimListesi.Add(new HedefGosterimModeli
                {
                    HedefId = hedef.Id,
                    Ad = hedef.Ad,
                    HedefTutar = hedef.HedefTutar,
                    BirikenTutar = bakiye,
                    SonTarih = hedef.SonTarih,
                    ParaBirimiSembol = hedef.ParaBirimi?.Sembol ?? "₺"
                });
            }

            HedeflerItemsControl.ItemsSource = gosterimListesi.OrderByDescending(h => h.Yuzde).ToList();
            
            BosListeMesajiTextBlock.Visibility = hedefler.Count == 0 
                ? Visibility.Visible 
                : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata: {ex.Message}");
        }
    }

    private void GeriButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void YeniHedefButonu_Click(object sender, RoutedEventArgs e)
    {
        var form = new HedefFormu(_kullaniciId, VerileriYukle);
        form.ShowDialog();
    }

    private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left && e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
        {
            try { this.DragMove(); } catch { }
        }
    }

    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int hedefId)
        {
            var hedef = _dbContext.Hedefler.Find(hedefId);
            if (hedef != null)
            {
                var form = new HedefFormu(_kullaniciId, VerileriYukle, hedef);
                form.ShowDialog();
            }
        }
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int hedefId)
        {
            var hedef = _dbContext.Hedefler.Find(hedefId);
            if (hedef != null)
            {
                bool onay = UIYardimcisi.SoruSor(
                    $"'{hedef.Ad}' hedefini silmek istediğinize emin misiniz?", 
                    "Hedef Sil");
                    
                if (onay)
                {
                    try
                    {
                        _dbContext.Hedefler.Remove(hedef);
                        _dbContext.SaveChanges();
                        AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Hedef Silme", $"'{hedef.Ad}' hedefi silindi.");
                        UIYardimcisi.BasariGoster("Hedef başarıyla silindi.");
                        VerileriYukle();
                    }
                    catch (Exception ex)
                    {
                        UIYardimcisi.HataGoster($"Silinirken hata: {ex.Message}");
                    }
                }
            }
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
