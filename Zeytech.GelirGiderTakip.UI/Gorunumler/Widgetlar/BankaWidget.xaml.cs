using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class BankaWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public BankaWidget()
    {
        InitializeComponent();
    }

    public BankaWidget(int kullaniciId)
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
            var kesintilerListesi = _dbContext.Islemler
                .Include(i => i.Kasa)
                .Include(i => i.ParaBirimi)
                .Where(i => i.OlusturanId == _kullaniciId && i.IsBankaKesintisi)
                .OrderByDescending(i => i.IslemTarihi)
                .ToList();

            KesintiSayisiText.Text = $"{kesintilerListesi.Count} banka kesintisi";

            decimal toplam = kesintilerListesi.Sum(i => i.TutarTL);
            ToplamKesintiText.Text = $"{toplam:N0} ₺";

            decimal buAy = kesintilerListesi
                .Where(i => i.IslemTarihi.Month == DateTime.Now.Month && i.IslemTarihi.Year == DateTime.Now.Year)
                .Sum(i => i.TutarTL);
            BuAyKesintiText.Text = $"{buAy:N0} ₺";

            ToplamAdetText.Text = $"{kesintilerListesi.Count} adet";

            var gosterim = kesintilerListesi
                .Take(6)
                .Select(i => new
                {
                    Aciklama = string.IsNullOrWhiteSpace(i.Aciklama) ? (i.Kategori?.Ad ?? "Banka Kesintisi") : i.Aciklama,
                    TarihStr = i.IslemTarihi.ToString("dd MMM yyyy"),
                    KasaAdi = i.Kasa?.Ad ?? "Hesap Bilinmiyor",
                    TutarStr = $"-{i.Tutar:N2} {i.ParaBirimi?.Sembol ?? "₺"}"
                })
                .ToList();

            if (gosterim.Any())
            {
                KesintilerItemsControl.ItemsSource = gosterim;
                KesintilerItemsControl.Visibility = Visibility.Visible;
                BosListeMesaji.Visibility = Visibility.Collapsed;
            }
            else
            {
                KesintilerItemsControl.Visibility = Visibility.Collapsed;
                BosListeMesaji.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "BankaWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("BankaKesintileri"); // Yonlendir method can be modified to handle this
        }
    }
}
