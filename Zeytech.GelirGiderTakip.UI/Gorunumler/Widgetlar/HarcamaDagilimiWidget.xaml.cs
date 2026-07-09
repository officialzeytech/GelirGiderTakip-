using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class HarcamaDagilimiWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public HarcamaDagilimiWidget()
    {
        InitializeComponent();
    }

    public HarcamaDagilimiWidget(int kullaniciId)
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

            var giderler = _dbContext.Islemler
                .Include(i => i.Kategori)
                .Where(i => i.Tur == "Gider" && i.OlusturanId == _kullaniciId && i.IslemTarihi >= baslangic && i.IslemTarihi <= bitis)
                .ToList();

            decimal toplamGider = giderler.Sum(i => i.TutarTL);

            if (toplamGider == 0)
            {
                KategoriItemsControl.Visibility = Visibility.Collapsed;
                BosListeMesaji.Visibility = Visibility.Visible;
                return;
            }

            var gruplu = giderler
                .GroupBy(i => new { i.KategoriId, Ad = i.Kategori?.Ad ?? "Diğer", Renk = i.Kategori?.RenkKodu ?? "#94A3B8" })
                .Select(g => new
                {
                    KategoriAdi = g.Key.Ad,
                    Toplam = g.Sum(i => i.TutarTL),
                    RenkBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(g.Key.Renk))
                })
                .OrderByDescending(x => x.Toplam)
                .Take(4)
                .Select(x => new
                {
                    x.KategoriAdi,
                    TutarStr = $"₺{x.Toplam:N0}",
                    Yuzde = (double)(x.Toplam / toplamGider) * 100,
                    YuzdeStr = $"%{(x.Toplam / toplamGider) * 100:N1}",
                    x.RenkBrush
                })
                .ToList();

            KategoriItemsControl.ItemsSource = gruplu;
            KategoriItemsControl.Visibility = Visibility.Visible;
            BosListeMesaji.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "HarcamaDagilimiWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("HarcamaDagilimi");
        }
    }
}
