using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class KasaDurumlariWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public KasaDurumlariWidget()
    {
        InitializeComponent();
    }

    public KasaDurumlariWidget(int kullaniciId)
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
            var kasalar = _dbContext.Kasalar
                .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
                .ToList();

            KasaSayisiText.Text = $"{kasalar.Count} aktif hesap";

            decimal toplamNakit = 0;
            decimal toplamKrediKartiBorc = 0;
            decimal toplamVarlik = 0;

            var sonKurlar = _dbContext.DovizKurlari.ToList();
            var islemler = _dbContext.Islemler.Include(i => i.ParaBirimi).Where(i => i.OlusturanId == _kullaniciId).ToList();

            var listeGosterimi = kasalar.Select(kasa =>
            {
                var kasaIslemleri = islemler.Where(i => i.KasaId == kasa.Id).ToList();
                decimal bakiye = 0;
                foreach (var islem in kasaIslemleri)
                {
                    var pbKod = islem.ParaBirimi?.Kod;
                    decimal kur = 1;
                    if (pbKod != null && pbKod != "TRY")
                    {
                        var dbKod = pbKod switch { "USD" => "USD", "EUR" => "EUR", "XAU" => "GRA", "GRA" => "GRA", "XAG" => "XAG", "BTC" => "BTC", _ => pbKod };
                        var kurKaydi = sonKurlar.Where(k => k.ParaBirimiKodu == dbKod).OrderByDescending(k => k.Tarih).FirstOrDefault();
                        if (kurKaydi != null) kur = kurKaydi.Kur;
                    }
                    decimal tutarTL = islem.Tutar * kur;
                    if (islem.Tur == "Gelir") bakiye += tutarTL;
                    else bakiye -= tutarTL;
                }

                if (kasa.Turu == "Kredi Kartı")
                {
                    toplamKrediKartiBorc += Math.Abs(bakiye < 0 ? bakiye : 0); // Eksi bakiyeler borçtur
                }
                else
                {
                    toplamNakit += bakiye;
                }
                
                toplamVarlik += bakiye;

                string ikon = "Bank";
                string ikonRenk = "#3B82F6";
                string ikonArkaPlan = "#DBEAFE";

                if (kasa.Turu == "Kredi Kartı") { ikon = "CreditCardOutline"; ikonRenk = "#F59E0B"; ikonArkaPlan = "#FEF3C7"; }
                else if (kasa.Turu == "Nakit" || kasa.Turu == "Kasa") { ikon = "CashMultiple"; ikonRenk = "#10B981"; ikonArkaPlan = "#D1FAE5"; }
                else if (kasa.Turu == "Kumbara" || kasa.Turu == "Yatırım") { ikon = "PiggyBankOutline"; ikonRenk = "#8B5CF6"; ikonArkaPlan = "#EDE9FE"; }

                string bakiyeRenk = bakiye >= 0 ? "#10B981" : "#EF4444";
                if (kasa.Turu == "Kredi Kartı") bakiyeRenk = bakiye <= 0 ? "#EF4444" : "#10B981"; // Kredi kartında eksi normaldir (borç)

                string bakiyeGosterim = $"{bakiye:N2} ₺";
                if (kasa.Turu == "Altın Hesabı" || kasa.Turu == "Döviz Hesabı" || kasa.Turu == "Kripto Cüzdan")
                {
                    string mainKod = "USD";
                    string sembol = "$";
                    if (kasa.Turu == "Altın Hesabı") { mainKod = "GRA"; sembol = "gr"; }
                    else if (kasa.Turu == "Kripto Cüzdan") { mainKod = "BTC"; sembol = "₿"; }
                    else 
                    {
                        var mostUsed = kasaIslemleri.Where(i => i.ParaBirimi != null && i.ParaBirimi.Kod != "TRY")
                            .GroupBy(i => i.ParaBirimi)
                            .OrderByDescending(g => g.Count())
                            .Select(g => g.Key)
                            .FirstOrDefault();
                        if (mostUsed != null) { mainKod = mostUsed.Kod; sembol = mostUsed.Sembol; }
                    }

                    decimal mainKur = 1;
                    if (mainKod != "TRY")
                    {
                        var dbKod = mainKod switch { "XAU" => "GRA", _ => mainKod };
                        var kurKaydi = sonKurlar.Where(k => k.ParaBirimiKodu == dbKod).OrderByDescending(k => k.Tarih).FirstOrDefault();
                        if (kurKaydi != null && kurKaydi.Kur > 0) mainKur = kurKaydi.Kur;
                    }

                    decimal mainValue = mainKur > 0 ? bakiye / mainKur : 0;
                    bakiyeGosterim = $"{bakiye:N2} ₺ | {mainValue:N2} {sembol}";
                }

                return new
                {
                    Ad = kasa.Ad,
                    Tur = kasa.Turu ?? "Hesap",
                    BakiyeStr = bakiyeGosterim,
                    Ikon = ikon,
                    IkonRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ikonRenk)),
                    IkonArkaPlan = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ikonArkaPlan)),
                    BakiyeRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bakiyeRenk))
                };
            }).OrderByDescending(k => k.BakiyeStr).ToList();

            ToplamVarlikText.Text = $"₺{toplamVarlik:N0}";
            NakitVarlikText.Text = $"₺{toplamNakit:N0}";
            KrediBorcText.Text = $"₺{toplamKrediKartiBorc:N0}";

            if (listeGosterimi.Any())
            {
                KasalarItemsControl.ItemsSource = listeGosterimi;
                KasalarItemsControl.Visibility = Visibility.Visible;
                BosListeMesaji.Visibility = Visibility.Collapsed;
            }
            else
            {
                KasalarItemsControl.Visibility = Visibility.Collapsed;
                BosListeMesaji.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "KasaDurumlariWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("Kasalar");
        }
    }
}
