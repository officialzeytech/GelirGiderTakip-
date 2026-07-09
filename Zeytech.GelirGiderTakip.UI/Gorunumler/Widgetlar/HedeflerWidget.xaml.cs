using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class HedeflerWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public HedeflerWidget()
    {
        InitializeComponent();
    }

    public HedeflerWidget(int kullaniciId)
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
            var hedefler = _dbContext.Hedefler
                .Include(h => h.Kasa)
                .Include(h => h.ParaBirimi)
                .Where(h => h.Aktifmi && h.OlusturanId == _kullaniciId)
                .ToList();

            HedefSayisiText.Text = $"{hedefler.Count} aktif hedef";

            var gosterimListesi = hedefler.Select(hedef =>
            {
                var gelirlerList = _dbContext.Islemler
                    .Where(i => i.Tur == "Gelir" && i.KasaId == hedef.KasaId 
                             && i.ParaBirimiId == hedef.ParaBirimiId
                             && i.OlusturanId == _kullaniciId)
                    .Select(i => i.Tutar)
                    .ToList();
                decimal gelirler = gelirlerList.Sum();
                    
                var giderlerList = _dbContext.Islemler
                    .Where(i => i.Tur == "Gider" && i.KasaId == hedef.KasaId 
                             && i.ParaBirimiId == hedef.ParaBirimiId
                             && i.OlusturanId == _kullaniciId)
                    .Select(i => i.Tutar)
                    .ToList();
                decimal giderler = giderlerList.Sum();

                decimal bakiye = gelirler - giderler;
                if (bakiye < 0) bakiye = 0;

                double yuzde = hedef.HedefTutar > 0 ? Math.Min(100, (double)(bakiye / hedef.HedefTutar) * 100) : 0;
                
                SolidColorBrush renk;
                if (yuzde >= 100) renk = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#059669")); // Emerald-600
                else if (yuzde >= 50) renk = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB")); // Blue-600
                else renk = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D97706")); // Amber-600

                int kalanGun = (hedef.SonTarih.Date - DateTime.Today).Days;
                string kalanZamanMetni = kalanGun > 0 ? $"{kalanGun} gün kaldı" : (kalanGun == 0 ? "Bugün bitiyor" : "Süresi doldu");

                return new
                {
                    Ad = hedef.Ad,
                    Yuzde = yuzde,
                    DurumOzet = $"%{yuzde:N0}",
                    IlerlemeMetni = $"{bakiye:N0} / {hedef.HedefTutar:N0} {hedef.ParaBirimi?.Sembol ?? "₺"}",
                    KalanZamanMetni = kalanZamanMetni,
                    DurumRenk = renk
                };
            })
            .OrderByDescending(h => h.Yuzde)
            .Take(4)
            .ToList();

            if (gosterimListesi.Any())
            {
                HedeflerItemsControl.ItemsSource = gosterimListesi;
                HedeflerItemsControl.Visibility = Visibility.Visible;
                BosListeMesaji.Visibility = Visibility.Collapsed;
            }
            else
            {
                HedeflerItemsControl.Visibility = Visibility.Collapsed;
                BosListeMesaji.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "HedeflerWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("Hedefler");
        }
    }
}
