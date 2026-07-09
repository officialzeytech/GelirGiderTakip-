using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class SonIslemlerWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public SonIslemlerWidget()
    {
        InitializeComponent();
    }

    public SonIslemlerWidget(int kullaniciId)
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
            var islemlerListesi = _dbContext.Islemler
                .Include(i => i.Kategori)
                .Include(i => i.ParaBirimi)
                .Include(i => i.Kasa)
                .Where(i => i.OlusturanId == _kullaniciId)
                .OrderByDescending(i => i.IslemTarihi)
                .Take(6)
                .ToList();

            IslemSayisiText.Text = $"Son {islemlerListesi.Count} hareket";

            var islemler = islemlerListesi.Select(i => {
                    bool gelirMi = i.Tur == "Gelir";
                    SolidColorBrush arkaPlanRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString(i.Kategori?.RenkKodu ?? (gelirMi ? "#10B981" : "#EF4444")));
                    SolidColorBrush tutarRenk = gelirMi 
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981")) 
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));

                    return new
                    {
                        KategoriAdi = i.Kategori?.Ad ?? "Bilinmiyor",
                        TarihStr = i.IslemTarihi.ToString("dd MMM yyyy, HH:mm"),
                        TutarStr = $"{(gelirMi ? "+" : "-")}{i.Tutar:N2} {i.ParaBirimi?.Sembol ?? "₺"}",
                        HesapAdi = i.Kasa?.Ad ?? "Kasa Bilinmiyor",
                        TutarRenk = tutarRenk,
                        ArkaPlanRenk = arkaPlanRenk,
                        Ikon = gelirMi ? "ArrowDownRight" : "ArrowUpRight"
                    };
                })
                .ToList();

            if (islemler.Any())
            {
                IslemlerItemsControl.ItemsSource = islemler;
                IslemlerItemsControl.Visibility = Visibility.Visible;
                BosListeMesaji.Visibility = Visibility.Collapsed;
            }
            else
            {
                IslemlerItemsControl.Visibility = Visibility.Collapsed;
                BosListeMesaji.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "SonIslemlerWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("Islemler");
        }
    }
}
