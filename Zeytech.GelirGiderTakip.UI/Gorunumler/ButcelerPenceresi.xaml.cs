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

public class ButceGosterimModeli
{
    public int ButceId { get; set; }
    public string KategoriAd { get; set; } = "";
    public decimal AylikLimit { get; set; }
    public decimal HarcananTutar { get; set; }
    
    public double Yuzde => AylikLimit > 0 ? Math.Min(100, (double)(HarcananTutar / AylikLimit) * 100) : 0;
    
    public string HarcananTutarStr => $"Harcanan: {HarcananTutar:N2} ₺";
    public string LimitStr => $"Limit: {AylikLimit:N2} ₺";
    public string YuzdeStr => $"% {Yuzde:N0}";
    public decimal KalanTutar => AylikLimit - HarcananTutar;
    public string KalanStr => KalanTutar >= 0 ? $"Kalan: {KalanTutar:N2} ₺" : $"Aşılan: {Math.Abs(KalanTutar):N2} ₺";
    
    public SolidColorBrush DurumRenk 
    {
        get 
        {
            if (Yuzde >= 100) return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F44336")); // Red
            if (Yuzde >= 80) return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800"));  // Orange
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50")); // Green
        }
    }
}

public partial class ButcelerPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;

    public ButcelerPenceresi(int kullaniciId)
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
            var bugun = DateTime.Now;
            var ayinIlkGunu = new DateTime(bugun.Year, bugun.Month, 1);
            var ayinSonGunu = ayinIlkGunu.AddMonths(1).AddDays(-1);

            var butceler = _dbContext.Butceler
                .Include(b => b.Kategori)
                .Where(b => b.OlusturanId == _kullaniciId)
                .ToList();

            var gosterimListesi = new List<ButceGosterimModeli>();

            foreach (var butce in butceler)
            {
                // Bu ayki harcamaları topla (TRY cinsinden)
                var harcanan = _dbContext.Islemler
                    .Where(i => i.Tur == "Gider" && 
                                i.KategoriId == butce.KategoriId && 
                                i.OlusturanId == _kullaniciId &&
                                i.IslemTarihi.Date >= ayinIlkGunu && 
                                i.IslemTarihi.Date <= ayinSonGunu)
                    .Sum(i => i.TutarTL);

                gosterimListesi.Add(new ButceGosterimModeli
                {
                    ButceId = butce.Id,
                    KategoriAd = butce.Kategori?.Ad ?? "Bilinmeyen",
                    AylikLimit = butce.AylikLimit,
                    HarcananTutar = harcanan
                });
            }

            ButcelerItemsControl.ItemsSource = gosterimListesi.OrderByDescending(b => b.Yuzde).ToList();
            
            BosListeMesajiTextBlock.Visibility = butceler.Count == 0 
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

    private void YeniButceButonu_Click(object sender, RoutedEventArgs e)
    {
        var form = new ButceFormu(_kullaniciId, VerileriYukle);
        form.ShowDialog();
    }

    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int butceId)
        {
            var butce = _dbContext.Butceler.Find(butceId);
            if (butce != null)
            {
                var form = new ButceFormu(_kullaniciId, VerileriYukle, butce);
                form.ShowDialog();
            }
        }
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int butceId)
        {
            var butce = _dbContext.Butceler.Include(b => b.Kategori).FirstOrDefault(b => b.Id == butceId);
            if (butce != null)
            {
                bool onay = UIYardimcisi.SoruSor(
                    $"'{butce.Kategori?.Ad}' kategorisine ait bütçeyi silmek istediğinize emin misiniz?", 
                    "Bütçe Sil");
                    
                if (onay)
                {
                    try
                    {
                        _dbContext.Butceler.Remove(butce);
                        _dbContext.SaveChanges();
                        AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Bütçe Silme", $"'{butce.Kategori?.Ad}' kategorisine ait bütçe silindi.");
                        UIYardimcisi.BasariGoster("Bütçe başarıyla silindi.");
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
}
