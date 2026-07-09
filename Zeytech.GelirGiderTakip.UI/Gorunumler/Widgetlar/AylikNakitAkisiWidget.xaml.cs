using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class AylikNakitAkisiWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public AylikNakitAkisiWidget()
    {
        InitializeComponent();
    }

    public AylikNakitAkisiWidget(int kullaniciId)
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

            AyText.Text = baslangic.ToString("MMMM yyyy");

            var islemler = _dbContext.Islemler
                .Where(i => i.OlusturanId == _kullaniciId && i.IslemTarihi >= baslangic && i.IslemTarihi <= bitis)
                .ToList();

            decimal gelir = islemler.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL);
            decimal gider = islemler.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL);
            decimal net = gelir - gider;

            ToplamGelirText.Text = $"₺{gelir:N2}";
            ToplamGiderText.Text = $"₺{gider:N2}";

            NetDurumText.Text = (net >= 0 ? "+" : "") + $"₺{net:N2}";
            NetDurumText.Foreground = net >= 0 
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34D399")) // Light Emerald
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F87171")); // Light Red

            double yuzde = gelir > 0 ? Math.Min(100, (double)(gider / gelir) * 100) : (gider > 0 ? 100 : 0);
            HarcamaOraniProgress.Value = yuzde;

            if (yuzde > 90) HarcamaOraniProgress.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626")); // Red-600
            else if (yuzde > 75) HarcamaOraniProgress.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D97706")); // Amber-600
            else HarcamaOraniProgress.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB")); // Blue-600

            if (gelir == 0 && gider > 0)
                HarcamaOraniText.Text = "Gelir yok, sadece harcama var.";
            else if (gelir == 0 && gider == 0)
                HarcamaOraniText.Text = "Henüz işlem yapılmadı.";
            else
                HarcamaOraniText.Text = $"Gelirin %{yuzde:N0}'ı harcandı";
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "AylikNakitAkisiWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("NakitAkisi");
        }
    }
}
