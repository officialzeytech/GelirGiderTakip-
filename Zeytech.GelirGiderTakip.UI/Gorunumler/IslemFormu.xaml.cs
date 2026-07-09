using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Text.RegularExpressions;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class IslemFormu : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly Action? _yenilemeCallback;
    private readonly Islem? _duzenlenecekIslem;
    private string? _geciciLogoUrl;

    /// <summary>Form başarıyla kaydedildi mi? Taksit grubu güncellemesi için kullanılır.</summary>
    public bool IslemKaydedildi { get; private set; } = false;

    public IslemFormu(int kullaniciId, Action? yenilemeCallback = null, Islem? duzenlenecekIslem = null, int? varsayilanKategoriId = null, bool isLockedFromBudget = false)
    {
        InitializeComponent();
        
        _kullaniciId = kullaniciId;
        _yenilemeCallback = yenilemeCallback;
        _duzenlenecekIslem = duzenlenecekIslem;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        if (_duzenlenecekIslem == null)
        {
            // Bugünün tarihi
            IslemTarihiDatePicker.SelectedDate = DateTime.Now;
        }
        else
        {
            this.Title = "İşlem Düzenle";
            BaslikTextBlock.Text = "İşlem Düzenle";
        }
        
        // Verileri yükle
        VerileriYukle(varsayilanKategoriId);

        if (isLockedFromBudget)
        {
            // Bütçeden gelindiğinde: Sadece Gider eklenebilir, Kategori değiştirilemez.
            GelirRadioButton.IsEnabled = false;
            TransferRadioButton.IsEnabled = false;
            GiderRadioButton.IsChecked = true;
            KategoriComboBox.IsEnabled = false;
            KategoriComboBox.IsEditable = false;

            BaslikTextBlock.Text = "Bütçeye Harcama Ekle";
        }
    }

    private void VerileriYukle(int? varsayilanKategoriId = null)
    {
        try
        {
            // Para birimlerini yükle
            var paraBirimleri = _dbContext.ParaBirimleri
                .Where(p => p.Aktifmi)
                .ToList();
            ParaBirimiComboBox.ItemsSource = paraBirimleri;

            KasalariFiltrele();

            // Transfer kategorisi oluştur/kontrol et
            var transferKategori = _dbContext.Kategoriler.FirstOrDefault(k => k.Ad == "Kasa Transferi");
            if (transferKategori == null)
            {
                transferKategori = new Kategori { Ad = "Kasa Transferi", Tur = "Transfer", Aktifmi = true, OlusturmaTarihi = DateTime.Now, OlusturanId = _kullaniciId };
                _dbContext.Kategoriler.Add(transferKategori);
                _dbContext.SaveChanges();
            }

            if (_duzenlenecekIslem != null)
            {
                TransferRadioButton.Visibility = Visibility.Collapsed;
                
                if (_duzenlenecekIslem.Tur == "Gelir") GelirRadioButton.IsChecked = true;
                else GiderRadioButton.IsChecked = true;
                
                KategorileriYukle(_duzenlenecekIslem.Tur);
                
                KategoriComboBox.SelectedValue = _duzenlenecekIslem.KategoriId;
                KasaComboBox.SelectedValue = _duzenlenecekIslem.KasaId;
                ParaBirimiComboBox.SelectedValue = _duzenlenecekIslem.ParaBirimiId;
                TutarTextBox.Text = _duzenlenecekIslem.Tutar.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",");
                IslemTarihiDatePicker.SelectedDate = _duzenlenecekIslem.IslemTarihi;
                AciklamaTextBox.Text = _duzenlenecekIslem.Aciklama;
            }
            else
            {
                ParaBirimiComboBox.SelectedIndex = 0; // TRY varsayılan
                if (KasaComboBox.Items.Count > 0)
                    KasaComboBox.SelectedIndex = 0;

                if (varsayilanKategoriId.HasValue)
                {
                    GiderRadioButton.IsChecked = true;
                    KategorileriYukle("Gider");
                    KategoriComboBox.SelectedValue = varsayilanKategoriId.Value;
                }
                else
                {
                    // Kategorileri yükle (Gelir için)
                    KategorileriYukle("Gelir");
                }
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata: {ex.Message}");
        }
    }

    private void KategorileriYukle(string tur)
    {
        try
        {
            var adminId = _dbContext.Kullanicilar.Min(u => u.Id);
            var kategoriler = _dbContext.Kategoriler
                .Where(k => (tur == "Transfer" ? k.Ad == "Kasa Transferi" : k.Tur == tur) 
                         && k.Aktifmi
                         && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
                .ToList();
            
            KategoriComboBox.ItemsSource = kategoriler;
            if (kategoriler.Any())
                KategoriComboBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Kategoriler yüklenirken hata: {ex.Message}");
        }
    }

    private void IslemTuru_Changed(object sender, RoutedEventArgs e)
    {
        if (GelirRadioButton == null || GiderRadioButton == null || TransferRadioButton == null)
            return;

        if (HedefKasaPanel != null)
        {
            if (TransferRadioButton.IsChecked == true)
            {
                HedefKasaPanel.Visibility = Visibility.Visible;
                KategorileriYukle("Transfer");
            }
            else
            {
                HedefKasaPanel.Visibility = Visibility.Collapsed;
                if (GelirRadioButton.IsChecked == true)
                    KategorileriYukle("Gelir");
                else if (GiderRadioButton.IsChecked == true)
                    KategorileriYukle("Gider");
            }
            KasalariFiltrele();
        }
    }

    private void KasalariFiltrele()
    {
        var kasalar = _dbContext.Kasalar
            .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
            .ToList();
            
        if (HedefKasaComboBox != null && HedefKasaComboBox.ItemsSource == null)
        {
            HedefKasaComboBox.ItemsSource = kasalar;
        }

        var seciliKasaId = KasaComboBox.SelectedValue as int?;

        if (TransferRadioButton?.IsChecked == true)
        {
            KasaComboBox.ItemsSource = kasalar;
        }
        else
        {
            // Gelir/Gider için kredi kartlarını gizle. Sadece ekstreden eklensin
            var filtrelenmis = kasalar.Where(k => k.Turu != "Kredi Kartı").ToList();
            
            // Düzenleme modundaysak ve işlem kredi kartındaysa seçilebilmesi için listeye dahil et
            if (_duzenlenecekIslem != null)
            {
                var ozelKasa = kasalar.FirstOrDefault(k => k.Id == _duzenlenecekIslem.KasaId);
                if (ozelKasa != null && !filtrelenmis.Any(k => k.Id == ozelKasa.Id))
                {
                    filtrelenmis.Add(ozelKasa);
                }
            }
            KasaComboBox.ItemsSource = filtrelenmis;
        }

        if (seciliKasaId.HasValue && KasaComboBox.ItemsSource.Cast<Kasa>().Any(k => k.Id == seciliKasaId.Value))
        {
            KasaComboBox.SelectedValue = seciliKasaId.Value;
        }
        else if (KasaComboBox.Items.Count > 0)
        {
            KasaComboBox.SelectedIndex = 0;
        }
    }

    private void ParaBirimiComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Para birimi TRY değilse kur bilgisini göster
        if (ParaBirimiComboBox.SelectedItem is ParaBirimi paraBirimi)
        {
            if (paraBirimi.Kod != "TRY")
            {
                // Son kuru al
                var sonKur = _dbContext.DovizKurlari
                    .Where(k => k.ParaBirimiKodu == paraBirimi.Kod)
                    .OrderByDescending(k => k.Tarih)
                    .FirstOrDefault();

                if (sonKur != null)
                {
                    KurBilgisiTextBlock.Text = $"Güncel kur: 1 {paraBirimi.Kod} = {sonKur.Kur:N4} TRY";
                    KurBilgisiTextBlock.Visibility = Visibility.Visible;
                }
                else
                {
                    KurBilgisiTextBlock.Text = $"⚠️ {paraBirimi.Kod} için kur bilgisi bulunamadı. Manuel giriş gerekebilir.";
                    KurBilgisiTextBlock.Visibility = Visibility.Visible;
                }
            }
            else
            {
                KurBilgisiTextBlock.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void KasaComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
    }

    private void TutarTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        // Sadece sayı ve virgül/nokta kabul et
        Regex regex = new Regex(@"^[0-9.,]+$");
        e.Handled = !regex.IsMatch(e.Text);
    }

    private void ZenginlestirButonu_Click(object sender, RoutedEventArgs e)
    {
        string hamMetin = AciklamaTextBox.Text;
        if (string.IsNullOrWhiteSpace(hamMetin))
        {
            UIYardimcisi.HataGoster("Lütfen zenginleştirmek için önce bir açıklama girin.");
            return;
        }

        var servis = ((App)Application.Current).ServiceProvider!.GetRequiredService<Zeytech.GelirGiderTakip.UI.Servisler.ZenginlestirmeServisi>();
        var sonuc = servis.Zenginlestir(hamMetin);

        // UI Güncelleme
        AciklamaTextBox.Text = sonuc.TemizIsim;
        _geciciLogoUrl = sonuc.LogoUrl;

        // Tür ayarlama
        if (sonuc.IslemTuru == "Gelir") GelirRadioButton.IsChecked = true;
        else if (sonuc.IslemTuru == "Gider") GiderRadioButton.IsChecked = true;

        // Kategori ayarlama
        var kategori = KategoriComboBox.Items.Cast<Kategori>().FirstOrDefault(k => k.Ad == sonuc.KategoriAd);
        if (kategori != null)
        {
            KategoriComboBox.SelectedItem = kategori;
        }
        else
        {
            // Eğer kategori yoksa, yeni oluştur ve seç
            var yeniKategori = new Kategori { Ad = sonuc.KategoriAd, Tur = sonuc.IslemTuru, Aktifmi = true, OlusturmaTarihi = DateTime.Now, OlusturanId = _kullaniciId };
            _dbContext.Kategoriler.Add(yeniKategori);
            _dbContext.SaveChanges();
            
            KategorileriYukle(sonuc.IslemTuru);
            KategoriComboBox.SelectedValue = yeniKategori.Id;
        }

        string mesaj = $"Sihirli dokunuş yapıldı!\nSatıcı: {sonuc.TemizIsim}\nKategori: {sonuc.KategoriAd}";
        if (!string.IsNullOrEmpty(sonuc.LogoUrl))
            mesaj += "\nMarka logosu eklendi.";
            
        UIYardimcisi.BasariGoster(mesaj);
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        IslemKaydet();
    }

    private void IslemKaydet()
    {
        HataMesajiTextBlock.Visibility = Visibility.Collapsed;

        try
        {
            // Validasyon
            int kategoriId = 0;
            if (KategoriComboBox.SelectedValue != null)
            {
                kategoriId = (int)KategoriComboBox.SelectedValue;
            }
            else if (!string.IsNullOrWhiteSpace(KategoriComboBox.Text))
            {
                var kategoriAdi = KategoriComboBox.Text.Trim();
                var tur = GelirRadioButton.IsChecked == true ? "Gelir" : "Gider";
                if (TransferRadioButton.IsChecked == true) tur = "Transfer";

                var adminId = _dbContext.Kullanicilar.Min(u => u.Id);
                var mevcutKategori = _dbContext.Kategoriler.FirstOrDefault(k => 
                    k.Ad.ToLower() == kategoriAdi.ToLower() && 
                    k.Tur == tur && 
                    k.Aktifmi && 
                    (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId));

                if (mevcutKategori != null)
                {
                    kategoriId = mevcutKategori.Id;
                }
                else
                {
                    var yeniKategori = new Kategori
                    {
                        Ad = kategoriAdi,
                        Tur = tur,
                        RenkKodu = "#9CA3AF",
                        Aktifmi = true,
                        OlusturanId = _kullaniciId,
                        OlusturmaTarihi = DateTime.Now
                    };
                    _dbContext.Kategoriler.Add(yeniKategori);
                    _dbContext.SaveChanges();
                    kategoriId = yeniKategori.Id;
                }
            }
            else
            {
                HataGoster("Lütfen kategori seçin veya yazın!");
                return;
            }

            if (KasaComboBox.SelectedValue == null)
            {
                HataGoster("Lütfen kasa seçin!");
                return;
            }

            if (ParaBirimiComboBox.SelectedValue == null)
            {
                HataGoster("Lütfen para birimi seçin!");
                return;
            }

            if (string.IsNullOrWhiteSpace(TutarTextBox.Text))
            {
                HataGoster("Lütfen tutar girin!");
                return;
            }

            if (!UIYardimcisi.KulturBagimsizDecimalParse(TutarTextBox.Text, out decimal tutar))
            {
                HataGoster("Geçerli bir tutar girin!");
                return;
            }

            if (tutar <= 0)
            {
                HataGoster("Tutar 0'dan büyük olmalıdır!");
                return;
            }

            if (IslemTarihiDatePicker.SelectedDate == null)
            {
                HataGoster("Lütfen tarih seçin!");
                return;
            }

            // Bakiye Kontrolü (Gider ve Transfer için)
            if (GiderRadioButton.IsChecked == true || TransferRadioButton.IsChecked == true)
            {
                int kasaId = (int)KasaComboBox.SelectedValue;
                int pbId = (int)ParaBirimiComboBox.SelectedValue;

                var digerIslemler = _dbContext.Islemler.Where(i => i.KasaId == kasaId && i.ParaBirimiId == pbId);
                if (_duzenlenecekIslem != null)
                {
                    digerIslemler = digerIslemler.Where(i => i.Id != _duzenlenecekIslem.Id);
                }

                var islemListesi = digerIslemler.ToList();
                decimal mevcutGelir = islemListesi.Where(i => i.Tur == "Gelir").Sum(i => i.Tutar);
                decimal mevcutGider = islemListesi.Where(i => i.Tur == "Gider").Sum(i => i.Tutar);
                decimal guncelBakiye = mevcutGelir - mevcutGider;

                if (tutar > guncelBakiye)
                {
                    var sembol = _dbContext.ParaBirimleri.Find(pbId)?.Sembol ?? "";
                    string kasaAdi = (KasaComboBox.SelectedItem as Kasa)?.Ad ?? "Seçili kasa";
                    bool onay = UIYardimcisi.SoruSor(
                        $"'{kasaAdi}' bakiyesi yetersiz (Güncel Bakiye: {guncelBakiye:N2} {sembol}).\nYine de işleme devam etmek istiyor musunuz?", 
                        "Yetersiz Bakiye Uyarısı");
                    if (!onay) return;
                }
            }



            // İşlem oluştur veya güncelle
            var islem = _duzenlenecekIslem ?? new Islem();
            
            islem.Tur = GelirRadioButton.IsChecked == true ? "Gelir" : (GiderRadioButton.IsChecked == true ? "Gider" : "Transfer");
            islem.KategoriId = kategoriId;
            islem.KasaId = (int)KasaComboBox.SelectedValue;
            islem.ParaBirimiId = (int)ParaBirimiComboBox.SelectedValue;
            islem.Tutar = tutar;
            islem.IslemTarihi = IslemTarihiDatePicker.SelectedDate.Value;
            islem.MarkaLogoUrl = _geciciLogoUrl;
            islem.Aciklama = AciklamaTextBox.Text;

            // Banka kesintisi tespiti (Fatura faizleri, gecikme bedelleri vb. için otomatik belirleme)
            var seciliKategori = _dbContext.Kategoriler.Find(kategoriId);
            if (seciliKategori?.Ad == "Banka Kesintileri" || 
                (islem.Aciklama != null && 
                 (islem.Aciklama.ToUpperInvariant().Contains("FAİZ") || 
                  islem.Aciklama.ToUpperInvariant().Contains("FAIZ") ||
                  islem.Aciklama.ToUpperInvariant().Contains("GECİKME") ||
                  islem.Aciklama.ToUpperInvariant().Contains("GECIKME") ||
                  islem.Aciklama.ToUpperInvariant().Contains("KKDF") ||
                  islem.Aciklama.ToUpperInvariant().Contains("BSMV") ||
                  islem.Aciklama.ToUpperInvariant().Contains("EFT") ||
                  islem.Aciklama.ToUpperInvariant().Contains("HAVALE"))))
            {
                islem.IsBankaKesintisi = true;
            }
            else
            {
                islem.IsBankaKesintisi = false;
            }

            // EF Core tracking çakışmalarını önlemek için navigation property'leri null'a çekiyoruz.
            // Sadece foreign key id'lerini set ettiğimiz için buna gerek kalmıyor.
            islem.Kategori = null;
            islem.Kasa = null;
            islem.ParaBirimi = null;

            if (_duzenlenecekIslem == null)
            {
                islem.OlusturanId = _kullaniciId;
                islem.OlusturmaTarihi = DateTime.Now;
            }

            // TRY karşılığını hesapla
            decimal tutarTL = tutar;
            var paraBirimi = ParaBirimiComboBox.SelectedItem as ParaBirimi;
            if (paraBirimi?.Kod != "TRY")
            {
                var dbKod = FinansYardimcisi.DbKurKodu(FinansYardimcisi.ApiKurKodu(paraBirimi!.Kod));
                var sonKur = _dbContext.DovizKurlari
                    .Where(k => k.ParaBirimiKodu == dbKod)
                    .OrderByDescending(k => k.Tarih)
                    .FirstOrDefault();

                if (sonKur != null) tutarTL = tutar * sonKur.Kur;
                else tutarTL = 0;
            }

            if (TransferRadioButton.IsChecked == true)
            {
                if (HedefKasaComboBox.SelectedValue == null)
                {
                    HataGoster("Lütfen hedef kasa seçin!");
                    return;
                }
                
                if ((int)KasaComboBox.SelectedValue == (int)HedefKasaComboBox.SelectedValue)
                {
                    HataGoster("Kaynak ve hedef kasa aynı olamaz!");
                    return;
                }

                // Transfer Çıkışı (Gider)
                var islemCikis = new Islem
                {
                    Tur = "Gider",
                    KategoriId = (int)KategoriComboBox.SelectedValue,
                    KasaId = (int)KasaComboBox.SelectedValue,
                    ParaBirimiId = (int)ParaBirimiComboBox.SelectedValue,
                    Tutar = tutar,
                    TutarTL = tutarTL,
                    IslemTarihi = IslemTarihiDatePicker.SelectedDate.Value,
                    Aciklama = string.IsNullOrWhiteSpace(AciklamaTextBox.Text) ? "Kasa Transferi (Çıkış)" : "Transfer Çıkışı: " + AciklamaTextBox.Text,
                    OlusturanId = _kullaniciId,
                    OlusturmaTarihi = DateTime.Now
                };

                // Transfer Girişi (Gelir)
                var islemGiris = new Islem
                {
                    Tur = "Gelir",
                    KategoriId = (int)KategoriComboBox.SelectedValue,
                    KasaId = (int)HedefKasaComboBox.SelectedValue,
                    ParaBirimiId = (int)ParaBirimiComboBox.SelectedValue,
                    Tutar = tutar,
                    TutarTL = tutarTL,
                    IslemTarihi = IslemTarihiDatePicker.SelectedDate.Value,
                    Aciklama = string.IsNullOrWhiteSpace(AciklamaTextBox.Text) ? "Kasa Transferi (Giriş)" : "Transfer Girişi: " + AciklamaTextBox.Text,
                    OlusturanId = _kullaniciId,
                    OlusturmaTarihi = DateTime.Now
                };

                _dbContext.Islemler.Add(islemCikis);
                _dbContext.Islemler.Add(islemGiris);
            }
            else
            {
                islem.TutarTL = tutarTL;

                if (_duzenlenecekIslem == null)
                {
                    _dbContext.Islemler.Add(islem);
                }
                else
                {
                    // EF Core Singleton yapısı yüzünden başka bir query aynı ID'ye sahip veriyi izliyor olabilir.
                    // Çakışmayı önlemek için önce izlenen varsa detach ediyoruz.
                    var trackedEntity = _dbContext.ChangeTracker.Entries<Islem>().FirstOrDefault(e => e.Entity.Id == islem.Id);
                    if (trackedEntity != null && trackedEntity.Entity != islem)
                    {
                        trackedEntity.State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                    }
                    
                    _dbContext.Islemler.Update(islem);
                }
            }
            
            _dbContext.SaveChanges();

            // ML.NET Kategori modelini arka planda yeniden eğit
            _ = Zeytech.GelirGiderTakip.UI.Servisler.MakineOgrenmesiServisi.Instance.ModeliEgitAsync(_dbContext, _kullaniciId);

            string islemTipi = _duzenlenecekIslem == null ? "İşlem Ekleme" : "İşlem Güncelleme";
            string logDetay = TransferRadioButton.IsChecked == true 
                ? $"Kasa Transferi (Tutar: {tutar:N2})"
                : $"{islem.Tur} İşlemi (Tutar: {tutar:N2}, Kategori ID: {islem.KategoriId})";
            AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, islemTipi, logDetay);
            UIYardimcisi.BasariGoster("İşlem başarıyla kaydedildi!");
            IslemKaydedildi = true;

            // Ana pencereyi yenile
            _yenilemeCallback?.Invoke();

            // Formu kapat
            this.DialogResult = true;
            this.Close();
        }
        catch (Exception ex)
        {
            HataGoster($"İşlem kaydedilirken hata: {ex.Message}");
        }
    }

    private void HataGoster(string mesaj)
    {
        HataMesajiTextBlock.Text = mesaj;
        HataMesajiTextBlock.Visibility = Visibility.Visible;
    }

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        this.DialogResult = false;
        this.Close();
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
}

