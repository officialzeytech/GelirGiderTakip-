using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class KasaYonetimi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private List<KasaViewModel> _tumKasalar = new();

    public KasaYonetimi(int kullaniciId, int? seciliKasaId = null)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        KasalarListesiniYukle();

        if (seciliKasaId.HasValue)
        {
            var item = _tumKasalar.FirstOrDefault(k => k.Id == seciliKasaId.Value);
            if (item != null)
            {
                KasaDetaylariniGoster(item);
            }
        }
    }

    private void KasalarListesiniYukle()
    {
        try
        {
            var kasalar = _dbContext.Kasalar
                .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
                .OrderBy(k => k.Id)
                .ToList();

            var islemler = _dbContext.Islemler
                .Include(i => i.ParaBirimi)
                .Where(i => i.OlusturanId == _kullaniciId)
                .ToList();
            var viewModeller = new List<KasaViewModel>();
            var sonKurlar = _dbContext.DovizKurlari.ToList();

            foreach (var kasa in kasalar)
            {
                var islemSayisi = islemler.Count(i => i.KasaId == kasa.Id);
                var kasaIslemleri = islemler.Where(i => i.KasaId == kasa.Id).ToList();

                decimal kasaNetTL = 0;
                foreach (var islem in kasaIslemleri)
                {
                    var pbKod = islem.ParaBirimi?.Kod;
                    decimal kur = 1;
                    if (pbKod != null && pbKod != "TRY")
                    {
                        var dbKod = pbKod switch {
                            "USD" => "USD",
                            "EUR" => "EUR",
                            "XAU" => "GRA",
                            "GRA" => "GRA",
                            "XAG" => "XAG",
                            "BTC" => "BTC",
                            _ => pbKod
                        };
                        var kurKaydi = sonKurlar.Where(k => k.ParaBirimiKodu == dbKod).OrderByDescending(k => k.Tarih).FirstOrDefault();
                        if (kurKaydi != null) kur = kurKaydi.Kur;
                    }
                    decimal tutarTL = islem.Tutar * kur;
                    if (islem.Tur == "Gelir") kasaNetTL += tutarTL;
                    else kasaNetTL -= tutarTL;
                }

                string bakiyeStr = "";
                if (kasa.Turu == "Altın Hesabı" || kasa.Turu == "Döviz Hesabı" || kasa.Turu == "Kripto Cüzdan")
                {
                    string mainKod = "USD"; // Default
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
                        if (mostUsed != null)
                        {
                            mainKod = mostUsed.Kod;
                            sembol = mostUsed.Sembol;
                        }
                    }

                    decimal mainKur = 1;
                    if (mainKod != "TRY")
                    {
                        var dbKod = mainKod switch { "XAU" => "GRA", _ => mainKod };
                        var kurKaydi = sonKurlar.Where(k => k.ParaBirimiKodu == dbKod).OrderByDescending(k => k.Tarih).FirstOrDefault();
                        if (kurKaydi != null && kurKaydi.Kur > 0) mainKur = kurKaydi.Kur;
                    }

                    decimal mainValue = mainKur > 0 ? kasaNetTL / mainKur : 0;
                    bakiyeStr = $"{kasaNetTL:N2} ₺ | {mainValue:N2} {sembol}";
                }
                else
                {
                    bakiyeStr = $"{kasaNetTL:N2} ₺";
                }

                viewModeller.Add(new KasaViewModel
                {
                    Id = kasa.Id,
                    Ad = kasa.Ad,
                    Aciklama = string.IsNullOrEmpty(kasa.Aciklama) ? "-" : kasa.Aciklama,
                    Turu = kasa.Turu,
                    IslemSayisi = islemSayisi,
                    Bakiye = bakiyeStr,
                    OlusturmaTarihi = kasa.OlusturmaTarihi,
                    OrjinalKasa = kasa
                });
            }

            _tumKasalar = viewModeller;
            KasalarListesiniFiltrele();

            // Listeyi yenileyince seçili kasa detayını temizle
            KasaIslemleriDataGrid.ItemsSource = null;
            SeciliKasaBaslik.Text = "Kasa Detayları";
            SeciliKasaAltBaslik.Text = "Lütfen soldan bir kasa seçin.";
            KasaOzetKartlariPanel.Visibility = Visibility.Collapsed;

            // Toplamları da hesapla ve üst kartlarda göster
            ToplamlariHesaplaVeGoster();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Kasalar yüklenirken hata: {ex.Message}");
        }
    }

    private void KasalarListesiniFiltrele()
    {
        if (KasalarItemsControl == null) return;

        var aramaMetni = AramaTextBox?.Text?.Trim().ToLower() ?? "";
        var seciliTurItem = TurFiltreComboBox?.SelectedItem as ComboBoxItem;
        var seciliTur = seciliTurItem?.Content?.ToString() ?? "Tüm Türler";

        var filtrelenmis = _tumKasalar.AsEnumerable();

        if (!string.IsNullOrEmpty(aramaMetni))
        {
            filtrelenmis = filtrelenmis.Where(k => 
                (k.Ad != null && k.Ad.ToLower().Contains(aramaMetni)) || 
                (k.Aciklama != null && k.Aciklama.ToLower().Contains(aramaMetni))
            );
        }

        if (seciliTur != "Tüm Türler")
        {
            filtrelenmis = filtrelenmis.Where(k => k.Turu == seciliTur);
        }

        KasalarItemsControl.ItemsSource = filtrelenmis.ToList();
    }

    private void AramaTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        KasalarListesiniFiltrele();
    }

    private void TurFiltreComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        KasalarListesiniFiltrele();
    }

    private void YeniKasaEkleButonu_Click(object sender, RoutedEventArgs e)
    {
        var form = new KasaFormu(_kullaniciId);
        form.Owner = this;
        form.ShowDialog();

        if (form.IslemBasarili)
        {
            KasalarListesiniYukle();
        }
    }

    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is KasaViewModel model)
        {
            var form = new KasaFormu(_kullaniciId, model.Id);
            form.Owner = this;
            form.ShowDialog();

            if (form.IslemBasarili)
            {
                KasalarListesiniYukle();
            }
        }
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Kasa kasa)
        {
            // Şifre onayı al
            if (!SifreOnayPenceresi.SifreOnayiAl(this, _kullaniciId, "Kasa Silme"))
            {
                return;
            }

            bool onay = UIYardimcisi.SoruSor($"{kasa.Ad} silinecek. Emin misiniz?", "Onay");
            if (onay)
            {
                try
                {
                    kasa.Aktifmi = false;
                    _dbContext.SaveChanges();
                    KasalarListesiniYukle();
                    UIYardimcisi.BasariGoster("Kasa başarıyla silindi.");
                }
                catch (Exception ex)
                {
                    UIYardimcisi.HataGoster($"Silme hatası: {ex.Message}");
                }
            }
        }
    }

    private void KasaKart_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is Border border && border.DataContext is KasaViewModel seciliKasa)
        {
            KasaDetaylariniGoster(seciliKasa);
        }
    }

    private void KasaDetaylariniGoster(KasaViewModel seciliKasa)
    {
        if (seciliKasa != null)
        {
            SeciliKasaBaslik.Text = $"{seciliKasa.Ad} - İşlemler";
            SeciliKasaAltBaslik.Text = "Son 10 işlem listeleniyor.";

            try
            {
                var sonIslemler = _dbContext.Islemler
                    .Include(i => i.ParaBirimi)
                    .Where(i => i.KasaId == seciliKasa.Id)
                    .OrderByDescending(i => i.IslemTarihi)
                    .Take(10)
                    .ToList();

                KasaIslemleriDataGrid.ItemsSource = sonIslemler;

                var tumKasaIslemleri = _dbContext.Islemler
                    .Include(i => i.ParaBirimi)
                    .Where(i => i.KasaId == seciliKasa.Id)
                    .ToList();

                var sonKurlar = _dbContext.DovizKurlari.ToList();
                decimal toplamGelirTL = 0;
                decimal toplamGiderTL = 0;

                foreach (var islem in tumKasaIslemleri)
                {
                    var pbKod = islem.ParaBirimi?.Kod;
                    decimal kur = 1;
                    if (pbKod != null && pbKod != "TRY")
                    {
                        var dbKod = pbKod switch {
                            "USD" => "USD",
                            "EUR" => "EUR",
                            "XAU" => "GRA",
                            "GRA" => "GRA",
                            "XAG" => "XAG",
                            "BTC" => "BTC",
                            _ => pbKod
                        };
                        var kurKaydi = sonKurlar
                            .Where(k => k.ParaBirimiKodu == dbKod)
                            .OrderByDescending(k => k.Tarih)
                            .FirstOrDefault();
                        if (kurKaydi != null)
                        {
                            kur = kurKaydi.Kur;
                        }
                    }

                    var tutarTL = islem.Tutar * kur;
                    if (islem.Tur == "Gelir")
                    {
                        toplamGelirTL += tutarTL;
                    }
                    else
                    {
                        toplamGiderTL += tutarTL;
                    }
                }

                KasaToplamGelirText.Text = $"{toplamGelirTL:N2} ₺";
                KasaToplamGiderText.Text = $"{toplamGiderTL:N2} ₺";
                KasaNetBakiyeText.Text = $"{(toplamGelirTL - toplamGiderTL):N2} ₺";
                KasaOzetKartlariPanel.Visibility = Visibility.Visible;

                // Kredi kartı detay panelini göster/gizle ve doldur
                if (seciliKasa.Turu == "Kredi Kartı")
                {
                    var k = seciliKasa.OrjinalKasa;
                    TxtKartLimiti.Text = $"{k.Limit:N2} ₺";
                    TxtKullanilabilirLimit.Text = $"{k.KullanilabilirLimit:N2} ₺";
                    TxtNakitAvansLimiti.Text = $"{k.NakitAvansLimiti:N2} ₺";
                    TxtKullanilabilirNakitAvans.Text = $"{k.KullanilabilirNakitAvans:N2} ₺";

                    TxtSonrakiHesapKesim.Text = k.HesapKesimTarihi?.ToString("dd MMM yyyy") ?? "-";
                    TxtSonrakiSonOdeme.Text = k.SonOdemeTarihi?.ToString("dd MMM yyyy") ?? "-";

                    // Kazanılan ve Toplam Bankkart Lira bilgileri (Ziraat Bankası veya herhangi bir tutar varsa göster)
                    if (seciliKasa.Ad.Contains("Ziraat", StringComparison.OrdinalIgnoreCase) || 
                        k.KazanilanBankkartLira > 0 || k.ToplamBankkartLira > 0)
                    {
                        PnlKazanilanBankkartLira.Visibility = Visibility.Visible;
                        PnlToplamBankkartLira.Visibility = Visibility.Visible;
                        TxtKazanilanBankkartLira.Text = $"{k.KazanilanBankkartLira:N2} ₺";
                        TxtToplamBankkartLira.Text = $"{k.ToplamBankkartLira:N2} ₺";
                    }
                    else
                    {
                        PnlKazanilanBankkartLira.Visibility = Visibility.Collapsed;
                        PnlToplamBankkartLira.Visibility = Visibility.Collapsed;
                    }

                    KrediKartiDetayPanel.Visibility = Visibility.Visible;
                }
                else
                {
                    KrediKartiDetayPanel.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                UIYardimcisi.HataGoster($"İşlemler yüklenirken hata: {ex.Message}");
            }
        }
        else
        {
            KasaOzetKartlariPanel.Visibility = Visibility.Collapsed;
            KrediKartiDetayPanel.Visibility = Visibility.Collapsed;
        }
    }

    private void TransferYapButonu_Click(object sender, RoutedEventArgs e)
    {
        var transferPenceresi = new TransferPenceresi(_kullaniciId);
        transferPenceresi.Owner = this;
        transferPenceresi.ShowDialog();

        // Eğer transfer yapıldıysa listeleri güncelle
        if (transferPenceresi.IslemBasarili)
        {
            KasalarListesiniYukle();
        }
    }



    private void ToplamlariHesaplaVeGoster()
    {
        try
        {
            var kasalar = _dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();
            var islemler = _dbContext.Islemler.Include(i => i.ParaBirimi).Where(i => i.OlusturanId == _kullaniciId).ToList();
            var sonKurlar = _dbContext.DovizKurlari.ToList();

            decimal toplamNakitTL = 0;
            decimal toplamBankaTL = 0;
            decimal toplamKartBorcTL = 0;

            foreach (var kasa in kasalar)
            {
                var kasaIslemleri = islemler.Where(i => i.KasaId == kasa.Id).ToList();
                decimal kasaNetTL = 0;

                foreach (var islem in kasaIslemleri)
                {
                    var pbKod = islem.ParaBirimi?.Kod;
                    decimal kur = 1;
                    if (pbKod != null && pbKod != "TRY")
                    {
                        var dbKod = pbKod switch {
                            "USD" => "USD",
                            "EUR" => "EUR",
                            "XAU" => "GRA",
                            "GRA" => "GRA",
                            "XAG" => "XAG",
                            "BTC" => "BTC",
                            _ => pbKod
                        };
                        var kurKaydi = sonKurlar
                            .Where(k => k.ParaBirimiKodu == dbKod)
                            .OrderByDescending(k => k.Tarih)
                            .FirstOrDefault();
                        if (kurKaydi != null)
                        {
                            kur = kurKaydi.Kur;
                        }
                    }

                    decimal tutarTL = islem.Tutar * kur;
                    if (islem.Tur == "Gelir")
                        kasaNetTL += tutarTL;
                    else
                        kasaNetTL -= tutarTL;
                }

                if (kasa.Turu == "Kredi Kartı")
                {
                    toplamKartBorcTL += kasaNetTL;
                }
                else if (kasa.Turu == "Nakit / Cüzdan" || kasa.Turu == "Kumbara")
                {
                    toplamNakitTL += kasaNetTL;
                }
                else
                {
                    toplamBankaTL += kasaNetTL;
                }
            }

            decimal netVarlikTL = toplamNakitTL + toplamBankaTL + toplamKartBorcTL;

            ToplamNetVarlikText.Text = $"{netVarlikTL:N2} ₺";
            NakitToplamText.Text = $"{toplamNakitTL:N2} ₺";
            BankaToplamText.Text = $"{toplamBankaTL:N2} ₺";
            KrediKartiToplamText.Text = $"{toplamKartBorcTL:N2} ₺";
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Kasa toplamları hesaplanırken hata oluştu.");
        }
    }

    private void KapatButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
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

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            this.DragMove();
    }
}

public class KasaViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string Turu { get; set; } = "";
    public int IslemSayisi { get; set; }
    public string Bakiye { get; set; } = "";
    public DateTime OlusturmaTarihi { get; set; }
    public Kasa OrjinalKasa { get; set; } = null!;
}
