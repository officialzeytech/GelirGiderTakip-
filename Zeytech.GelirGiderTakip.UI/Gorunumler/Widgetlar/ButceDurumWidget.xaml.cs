using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class ButceDurumWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public ButceDurumWidget()
    {
        InitializeComponent();
    }

    public ButceDurumWidget(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;

        if (Application.Current is App app && app.ServiceProvider != null)
        {
            _dbContext = app.ServiceProvider.GetRequiredService<FinansDbBaglami>();
            VerileriYukle();
        }
    }

    public void VerileriYukle()
    {
        if (_dbContext == null) return;

        try
        {
            var baslangic = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var bitis = baslangic.AddMonths(1).AddDays(-1);

            var butceler = _dbContext.Butceler
                .Include(b => b.Kategori)
                .Where(b => b.Aktifmi && b.OlusturanId == _kullaniciId)
                .ToList();

            ButceSayisiText.Text = $"{butceler.Count} aktif bütçe";

            var gosterimListesi = butceler.Select(butce =>
            {
                var harcananList = _dbContext.Islemler
                    .Where(i => i.Tur == "Gider" 
                             && i.KategoriId == butce.KategoriId 
                             && i.OlusturanId == _kullaniciId
                             && i.IslemTarihi >= baslangic && i.IslemTarihi <= bitis)
                    .Select(i => i.TutarTL)
                    .ToList();
                decimal harcanan = harcananList.Sum();

                double yuzde = butce.AylikLimit > 0 ? Math.Min(100, (double)(harcanan / butce.AylikLimit) * 100) : 0;
                
                SolidColorBrush renk;
                if (yuzde >= 100) renk = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626")); // Red-600
                else if (yuzde >= 80) renk = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D97706")); // Amber-600
                else renk = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#059669")); // Emerald-600

                decimal kalan = butce.AylikLimit - harcanan;
                string kalanMetni = kalan >= 0 ? $"{kalan:N0} ₺ kaldı" : $"{Math.Abs(kalan):N0} ₺ aşıldı";

                return new
                {
                    KategoriAdi = butce.Kategori?.Ad ?? "Bilinmiyor",
                    Yuzde = yuzde,
                    DurumOzet = $"%{yuzde:N0}",
                    IlerlemeMetni = $"{harcanan:N0} / {butce.AylikLimit:N0} ₺",
                    KalanTutarMetni = kalanMetni,
                    DurumRenk = renk
                };
            })
            .OrderByDescending(b => b.Yuzde)
            .Take(4)
            .ToList();

            if (gosterimListesi.Any())
            {
                ButcelerItemsControl.ItemsSource = gosterimListesi;
                ButcelerItemsControl.Visibility = Visibility.Visible;
                BosListeMesaji.Visibility = Visibility.Collapsed;
            }
            else
            {
                ButcelerItemsControl.Visibility = Visibility.Collapsed;
                BosListeMesaji.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "ButceDurumWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("Butce");
        }
    }
}
