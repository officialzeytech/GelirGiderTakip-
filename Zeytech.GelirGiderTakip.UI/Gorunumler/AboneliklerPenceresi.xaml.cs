using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class AboneliklerPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;

    public AboneliklerPenceresi(int kullaniciId)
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
            var abonelikler = _dbContext.Abonelikler
                .Include(a => a.ParaBirimi)
                .Include(a => a.Kasa)
                .Include(a => a.Kategori)
                .Where(a => a.OlusturanId == _kullaniciId)
                .OrderBy(a => a.SonrakiOdemeTarihi)
                .ToList();

            AboneliklerDataGrid.ItemsSource = abonelikler;
            
            BosListeMesajiTextBlock.Visibility = abonelikler.Count == 0 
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

    private void YeniAbonelikButonu_Click(object sender, RoutedEventArgs e)
    {
        var form = new AbonelikFormu(_kullaniciId, VerileriYukle);
        form.ShowDialog();
    }

    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Abonelik abonelik)
        {
            var form = new AbonelikFormu(_kullaniciId, VerileriYukle, abonelik);
            form.ShowDialog();
        }
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Abonelik abonelik)
        {
            bool onay = UIYardimcisi.SoruSor(
                $"'{abonelik.Ad}' isimli aboneliği silmek istediğinize emin misiniz?", 
                "Abonelik Sil");
                
            if (onay)
            {
                try
                {
                    _dbContext.Abonelikler.Remove(abonelik);
                    _dbContext.SaveChanges();
                    AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Abonelik Silme", $"'{abonelik.Ad}' aboneliği silindi.");
                    UIYardimcisi.BasariGoster("Abonelik başarıyla silindi.");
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
