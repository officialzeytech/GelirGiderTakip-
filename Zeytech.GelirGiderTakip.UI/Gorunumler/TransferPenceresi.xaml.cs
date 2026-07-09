using System.Windows;
using System.Windows.Input;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using System.Linq;
using System;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class TransferPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    public bool IslemBasarili { get; private set; } = false;

    public TransferPenceresi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        IslemTarihiPicker.SelectedDate = DateTime.Now;
        VerileriYukle();
    }

    private void VerileriYukle()
    {
        try
        {
            // Sadece kullanıcının kasaları
            var kasalar = _dbContext.Kasalar
                .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
                .OrderBy(k => k.Ad)
                .ToList();

            GonderenKasaComboBox.ItemsSource = kasalar;
            AliciKasaComboBox.ItemsSource = kasalar;

            // Tüm aktif para birimleri
            var paraBirimleri = _dbContext.ParaBirimleri
                .Where(p => p.Aktifmi)
                .OrderBy(p => p.Kod)
                .ToList();

            ParaBirimiComboBox.ItemsSource = paraBirimleri;
            // TRY varsayılan
            var tryPB = paraBirimleri.FirstOrDefault(p => p.Kod == "TRY");
            if (tryPB != null)
                ParaBirimiComboBox.SelectedItem = tryPB;
            else if (paraBirimleri.Any())
                ParaBirimiComboBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata oluştu: {ex.Message}");
        }
    }

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void TransferButonu_Click(object sender, RoutedEventArgs e)
    {
        if (GonderenKasaComboBox.SelectedValue == null)
        {
            UIYardimcisi.UyariGoster("Lütfen gönderen kasayı seçiniz.");
            return;
        }

        if (AliciKasaComboBox.SelectedValue == null)
        {
            UIYardimcisi.UyariGoster("Lütfen alıcı kasayı seçiniz.");
            return;
        }

        if (ParaBirimiComboBox.SelectedItem is not ParaBirimi secilenParaBirimi)
        {
            UIYardimcisi.UyariGoster("Lütfen para birimini seçiniz.");
            return;
        }

        int gonderenKasaId = (int)GonderenKasaComboBox.SelectedValue;
        int aliciKasaId = (int)AliciKasaComboBox.SelectedValue;

        if (gonderenKasaId == aliciKasaId)
        {
            UIYardimcisi.UyariGoster("Gönderen ve alıcı kasa aynı olamaz.");
            return;
        }

        if (!UIYardimcisi.KulturBagimsizDecimalParse(TutarTextBox.Text, out decimal tutar) || tutar <= 0)
        {
            UIYardimcisi.UyariGoster("Lütfen geçerli bir transfer tutarı giriniz (Sıfırdan büyük olmalı).");
            return;
        }

        // Bakiye Kontrolü (Seçilen para biriminde)
        try
        {
            var islemler = _dbContext.Islemler
                .Where(i => i.KasaId == gonderenKasaId && i.ParaBirimiId == secilenParaBirimi.Id)
                .ToList();
            
            decimal mevcutGelir = islemler.Where(i => i.Tur == "Gelir").Sum(i => i.Tutar);
            decimal mevcutGider = islemler.Where(i => i.Tur == "Gider").Sum(i => i.Tutar);
            decimal guncelBakiye = mevcutGelir - mevcutGider;
            
            if (tutar > guncelBakiye)
            {
                var sembol = secilenParaBirimi.Sembol ?? secilenParaBirimi.Kod;
                string gonderenKasaAd = (GonderenKasaComboBox.SelectedItem as Kasa)?.Ad ?? "Gönderen kasa";
                bool onay = UIYardimcisi.SoruSor(
                    $"Gönderen kasanın ('{gonderenKasaAd}') {secilenParaBirimi.Kod} bakiyesi yetersiz " +
                    $"(Güncel Bakiye: {guncelBakiye:N4} {sembol}).\nYine de transfer işlemine devam etmek istiyor musunuz?", 
                    "Yetersiz Bakiye Uyarısı");
                if (!onay) return;
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Bakiye kontrolü sırasında hata: {ex.Message}");
            return;
        }



        DateTime tarih = IslemTarihiPicker.SelectedDate ?? DateTime.Now;
        string aciklama = string.IsNullOrWhiteSpace(AciklamaTextBox.Text) 
            ? $"Kasalar arası {secilenParaBirimi.Kod} transferi" 
            : AciklamaTextBox.Text.Trim();

        try
        {
            // Transfer Kategorisini Bul veya Oluştur
            var transferKategorisi = _dbContext.Kategoriler.FirstOrDefault(k => k.Ad == "Kasa Transferi" && k.Aktifmi);
            if (transferKategorisi == null)
            {
                transferKategorisi = new Kategori
                {
                    Ad = "Kasa Transferi",
                    Tur = "Transfer",
                    RenkKodu = "#9E9E9E",
                    Aktifmi = true,
                    OlusturanId = _kullaniciId,
                    OlusturmaTarihi = DateTime.Now
                };
                _dbContext.Kategoriler.Add(transferKategorisi);
                _dbContext.SaveChanges();
            }

            // TutarTL hesaplama (dövizli transferlerde kur kullan)
            decimal tutarTL = tutar;
            if (secilenParaBirimi.Kod != "TRY")
            {
                var sonKur = _dbContext.DovizKurlari
                    .Where(k => k.ParaBirimiKodu == secilenParaBirimi.Kod)
                    .OrderByDescending(k => k.Tarih)
                    .FirstOrDefault();
                if (sonKur != null && sonKur.Kur > 0)
                    tutarTL = tutar * sonKur.Kur;
            }

            using var transaction = _dbContext.Database.BeginTransaction();
            
            try
            {
                // 1. Gönderen Kasadan Çıkış (Gider)
                var cikisIslemi = new Islem
                {
                    KasaId = gonderenKasaId,
                    KategoriId = transferKategorisi.Id,
                    ParaBirimiId = secilenParaBirimi.Id,
                    Tur = "Gider",
                    Tutar = tutar,
                    TutarTL = tutarTL,
                    IslemTarihi = tarih,
                    Aciklama = $"Transfer Çıkışı: {aciklama}",
                    OlusturanId = _kullaniciId,
                    OlusturmaTarihi = DateTime.Now
                };
                _dbContext.Islemler.Add(cikisIslemi);

                // 2. Alıcı Kasaya Giriş (Gelir)
                var girisIslemi = new Islem
                {
                    KasaId = aliciKasaId,
                    KategoriId = transferKategorisi.Id,
                    ParaBirimiId = secilenParaBirimi.Id,
                    Tur = "Gelir",
                    Tutar = tutar,
                    TutarTL = tutarTL,
                    IslemTarihi = tarih,
                    Aciklama = $"Transfer Girişi: {aciklama}",
                    OlusturanId = _kullaniciId,
                    OlusturmaTarihi = DateTime.Now
                };
                _dbContext.Islemler.Add(girisIslemi);

                _dbContext.SaveChanges();
                transaction.Commit();

                IslemBasarili = true;
                UIYardimcisi.BasariGoster($"Transfer işlemi ({tutar:N4} {secilenParaBirimi.Kod}) başarıyla tamamlandı.");
                this.Close();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                UIYardimcisi.HataGoster($"Transfer işlemi sırasında bir hata oluştu: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster(ex.Message);
        }
    }

    private void SayisalGirisKontrolu(object sender, TextCompositionEventArgs e)
    {
        Regex regex = new Regex("[^0-9,]+");
        e.Handled = regex.IsMatch(e.Text);
    }

    private void PanodanSayisalGirisKontrolu(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(typeof(string)))
        {
            string text = (string)e.DataObject.GetData(typeof(string));
            Regex regex = new Regex("[^0-9,]+");
            if (regex.IsMatch(text))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            this.Close();
        }
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try { this.DragMove(); } catch { }
        }
    }
}
