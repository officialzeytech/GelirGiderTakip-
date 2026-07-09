using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class AkilliIslemEklePenceresi : Window
{
    private readonly int _kullaniciId;
    private readonly FinansDbBaglami _dbContext;
    
    private Kategori? _bulunanKategori;
    private decimal _bulunanTutar;
    private string _islemTuru = "Gider";
    private string _aciklama = "";
    private System.Speech.Recognition.SpeechRecognitionEngine? _sesEngine;

    public AkilliIslemEklePenceresi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        this.Closed += (s, e) => _sesEngine?.Dispose();

        KombolariYukle();
    }

    private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            this.DragMove();
    }

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void KombolariYukle()
    {
        try
        {
            ComboKasa.ItemsSource = _dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();
            ComboParaBirimi.ItemsSource = _dbContext.ParaBirimleri.Where(p => p.Aktifmi).ToList();
            
            if (ComboKasa.Items.Count > 0)
            {
                var varsayilanKasa = _dbContext.Kasalar.FirstOrDefault(k => k.OlusturanId == _kullaniciId && k.Aktifmi && (k.Ad.Contains("Nakit") || k.Ad.Contains("Cüzdan"))) 
                                     ?? _dbContext.Kasalar.FirstOrDefault(k => k.OlusturanId == _kullaniciId && k.Aktifmi);
                if (varsayilanKasa != null) ComboKasa.SelectedValue = varsayilanKasa.Id;
                else ComboKasa.SelectedIndex = 0;
            }
            if (ComboParaBirimi.Items.Count > 0)
            {
                var varsayilanPb = _dbContext.ParaBirimleri.FirstOrDefault(p => p.Kod == "TRY") ?? _dbContext.ParaBirimleri.FirstOrDefault();
                if (varsayilanPb != null) ComboParaBirimi.SelectedValue = varsayilanPb.Id;
                else ComboParaBirimi.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Kasa/Para birimi yükleme hatası: {ex.Message}");
        }
    }

    private void KategorileriYukle(string tur)
    {
        try
        {
            var adminId = _dbContext.Kullanicilar.Any() ? _dbContext.Kullanicilar.Min(u => u.Id) : 1;
            var kategoriler = _dbContext.Kategoriler
                .Where(k => k.Tur == tur && k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
                .ToList();
            ComboKategori.ItemsSource = kategoriler;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Kategori yükleme hatası: {ex.Message}");
        }
    }

    private void ComboIslemTuru_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ComboIslemTuru == null || ComboKategori == null) return;
        var selectedItem = ComboIslemTuru.SelectedItem as ComboBoxItem;
        if (selectedItem != null)
        {
            string tur = selectedItem.Content.ToString()!;
            _islemTuru = tur;
            KategorileriYukle(tur);
            if (ComboKategori.Items.Count > 0) ComboKategori.SelectedIndex = 0;
        }
    }

    private void TxtTutar_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        Regex regex = new Regex("[^0-9,.]+");
        e.Handled = regex.IsMatch(e.Text);
    }

    private void CozumleButonu_Click(object sender, RoutedEventArgs e)
    {
        string metin = GirdiTextBox.Text.ToLower().Trim();
        if (string.IsNullOrWhiteSpace(metin)) return;

        // 1. Tür Belirleme (maaş, kazandım, yattı -> Gelir)
        _islemTuru = "Gider";
        if (metin.Contains("maaş") || metin.Contains("maas") || metin.Contains("kazandım") || metin.Contains("kazandim") || 
            metin.Contains("geldi") || metin.Contains("yattı") || metin.Contains("yatti") || metin.Contains("havale") || 
            metin.Contains("ikramiye") || metin.Contains("burs") || metin.Contains("kazanç") || metin.Contains("kazanc"))
        {
            if (!metin.Contains("ödemesi") && !metin.Contains("odemesi") && !metin.Contains("ödedim") && 
                !metin.Contains("odedim") && !metin.Contains("yaptım") && !metin.Contains("yaptim"))
            {
                _islemTuru = "Gelir";
            }
        }

        // 2. Tutar Bulma (Gelişmiş Tutar Ayrıştırıcı)
        _bulunanTutar = 0;
        var tutarMatch = Regex.Match(metin, @"(\d+([.,]\d+)?)\s*(?:tl|lira|dolar|euro|usd|eur|try|\$|€)");
        if (!tutarMatch.Success)
        {
            tutarMatch = Regex.Match(metin, @"(\d+([.,]\d+)?)");
        }

        if (tutarMatch.Success)
        {
            string tutarHam = tutarMatch.Groups[1].Value;
            string tutarStr = tutarHam.Replace(",", ".");
            decimal.TryParse(tutarStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out _bulunanTutar);
        }

        // 3. Tarih Bulma (Gelişmiş Tarih Çözümleyici)
        DateTime bulunanTarih = DateTime.Today;
        bool tarihBulundu = false;

        // 3a. dd.MM.yyyy veya dd/MM/yyyy
        var dateMatch = Regex.Match(metin, @"\b(\d{1,2})[./](\d{1,2})[./](\d{4})\b");
        if (dateMatch.Success)
        {
            if (DateTime.TryParseExact(dateMatch.Value, new[] { "d.M.yyyy", "dd.MM.yyyy", "d/M/yyyy", "dd/MM/yyyy" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime parseResult))
            {
                bulunanTarih = parseResult;
                tarihBulundu = true;
            }
        }

        // 3b. dd.MM veya dd/MM (Cari yıl)
        if (!tarihBulundu)
        {
            var dateShortMatch = Regex.Match(metin, @"\b(\d{1,2})[./](\d{1,2})\b");
            if (dateShortMatch.Success)
            {
                string tempDate = $"{dateShortMatch.Value}.{DateTime.Today.Year}";
                if (DateTime.TryParseExact(tempDate, new[] { "d.M.yyyy", "dd.MM.yyyy" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime parseResult))
                {
                    bulunanTarih = parseResult;
                    tarihBulundu = true;
                }
            }
        }

        // 3c. Yazılı Türkçe Aylar: "12 nisan", "15 temmuz 2026"
        if (!tarihBulundu)
        {
            string[] aylar = { "ocak", "şubat", "subat", "mart", "nisan", "mayıs", "mayis", "haziran", "temmuz", "ağustos", "agustos", "eylül", "eylul", "ekim", "kasım", "kasim", "aralık", "aralik" };
            var monthPattern = $@"\b(\d{{1,2}})\s+({string.Join("|", aylar)})(?:\s+(\d{{4}}))?\b";
            var writtenDateMatch = Regex.Match(metin, monthPattern);
            if (writtenDateMatch.Success)
            {
                int gun = int.Parse(writtenDateMatch.Groups[1].Value);
                string ayAdi = writtenDateMatch.Groups[2].Value;
                
                // Normalleştirme (Türkçe karakter eşleme)
                if (ayAdi == "subat") ayAdi = "şubat";
                if (ayAdi == "mayis") ayAdi = "mayıs";
                if (ayAdi == "agustos") ayAdi = "ağustos";
                if (ayAdi == "eylul") ayAdi = "eylül";
                if (ayAdi == "kasim") ayAdi = "kasım";
                if (ayAdi == "aralik") ayAdi = "aralık";

                int ayIndex = Array.IndexOf(new[] { "ocak", "şubat", "mart", "nisan", "mayıs", "haziran", "temmuz", "ağustos", "eylül", "ekim", "kasım", "aralık" }, ayAdi) + 1;
                int yil = DateTime.Today.Year;
                if (writtenDateMatch.Groups[3].Success)
                {
                    int.TryParse(writtenDateMatch.Groups[3].Value, out yil);
                }

                try
                {
                    bulunanTarih = new DateTime(yil, ayIndex, gun);
                    tarihBulundu = true;
                }
                catch { }
            }
        }

        // 3d. Göreceli Kelimeler
        if (!tarihBulundu)
        {
            if (metin.Contains("dün") || metin.Contains("dun") || metin.Contains("dünkü") || metin.Contains("dunku"))
            {
                bulunanTarih = DateTime.Today.AddDays(-1);
                tarihBulundu = true;
            }
            else if (metin.Contains("evvelsi gün") || metin.Contains("evvelsi gun") || metin.Contains("önceki gün") || metin.Contains("onceki gun"))
            {
                bulunanTarih = DateTime.Today.AddDays(-2);
                tarihBulundu = true;
            }
            else
            {
                var gunOnceMatch = Regex.Match(metin, @"(\d+)\s+gün\s+önce");
                if (!gunOnceMatch.Success) gunOnceMatch = Regex.Match(metin, @"(\d+)\s+gun\s+once");
                if (gunOnceMatch.Success)
                {
                    int gunSayisi = int.Parse(gunOnceMatch.Groups[1].Value);
                    bulunanTarih = DateTime.Today.AddDays(-gunSayisi);
                    tarihBulundu = true;
                }
                else
                {
                    var haftaOnceMatch = Regex.Match(metin, @"(\d+)\s+hafta\s+önce");
                    if (!haftaOnceMatch.Success) haftaOnceMatch = Regex.Match(metin, @"(\d+)\s+hafta\s+once");
                    if (haftaOnceMatch.Success)
                    {
                        int haftaSayisi = int.Parse(haftaOnceMatch.Groups[1].Value);
                        bulunanTarih = DateTime.Today.AddDays(-7 * haftaSayisi);
                        tarihBulundu = true;
                    }
                }
            }
        }

        // 3e. "ayın X'inde" / "ayın X'i"
        if (!tarihBulundu)
        {
            var ayinGunuMatch = Regex.Match(metin, @"ayın\s+(\d+)(?:'i|'inde|'si|'sinde|'si|'sinde)?");
            if (ayinGunuMatch.Success)
            {
                int hedefGun = int.Parse(ayinGunuMatch.Groups[1].Value);
                if (hedefGun >= 1 && hedefGun <= 31)
                {
                    int yil = DateTime.Today.Year;
                    int ay = DateTime.Today.Month;

                    if (hedefGun > DateTime.Today.Day)
                    {
                        var gecenAy = DateTime.Today.AddMonths(-1);
                        yil = gecenAy.Year;
                        ay = gecenAy.Month;
                    }

                    try
                    {
                        bulunanTarih = new DateTime(yil, ay, hedefGun);
                        tarihBulundu = true;
                    }
                    catch { }
                }
            }
        }

        // 3f. "geçen hafta [gün]"
        if (!tarihBulundu)
        {
            string[] gunler = { "pazartesi", "salı", "çarşamba", "perşembe", "cuma", "cumartesi", "pazar" };
            var gecenHaftaMatch = Regex.Match(metin, $@"geçen\s+hafta\s+({string.Join("|", gunler)})");
            if (!gecenHaftaMatch.Success) gecenHaftaMatch = Regex.Match(metin, $@"gecen\s+hafta\s+({string.Join("|", gunler)})");
            if (gecenHaftaMatch.Success)
            {
                string hedefGunAdi = gecenHaftaMatch.Groups[1].Value;
                int hedefDayOfWeekIndex = Array.IndexOf(gunler, hedefGunAdi) + 1; // 1: Pazartesi

                int currentDayOfWeekIndex = (int)DateTime.Today.DayOfWeek;
                if (currentDayOfWeekIndex == 0) currentDayOfWeekIndex = 7; // Pazar = 7

                int gunFarki = currentDayOfWeekIndex - hedefDayOfWeekIndex;
                bulunanTarih = DateTime.Today.AddDays(-gunFarki - 7);
                tarihBulundu = true;
            }
        }

        // 4. Kasa (Hesap) Tespiti
        int? bulunanKasaId = null;
        var kasalar = _dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();

        if (metin.Contains("nakit") || metin.Contains("elden") || metin.Contains("cüzdan") || metin.Contains("cuzdan"))
        {
            var nakitKasa = kasalar.FirstOrDefault(k => k.Turu.Contains("Nakit") || k.Ad.ToLower().Contains("nakit"));
            if (nakitKasa != null) bulunanKasaId = nakitKasa.Id;
        }

        if (bulunanKasaId == null)
        {
            foreach (var kasa in kasalar)
            {
                if (metin.Contains(kasa.Ad.ToLower()))
                {
                    bulunanKasaId = kasa.Id;
                    break;
                }
            }
        }

        if (bulunanKasaId == null)
        {
            if (metin.Contains("garanti"))
            {
                var k = kasalar.FirstOrDefault(x => x.Ad.ToLower().Contains("garanti"));
                if (k != null) bulunanKasaId = k.Id;
            }
            else if (metin.Contains("akbank"))
            {
                var k = kasalar.FirstOrDefault(x => x.Ad.ToLower().Contains("akbank"));
                if (k != null) bulunanKasaId = k.Id;
            }
            else if (metin.Contains("yapı kredi") || metin.Contains("yapi kredi") || metin.Contains("ykb"))
            {
                var k = kasalar.FirstOrDefault(x => x.Ad.ToLower().Contains("yapı") || x.Ad.ToLower().Contains("yapi") || x.Ad.ToLower().Contains("ykb"));
                if (k != null) bulunanKasaId = k.Id;
            }
            else if (metin.Contains("iş bankası") || metin.Contains("is bankasi") || metin.Contains("işcep") || metin.Contains("iscep"))
            {
                var k = kasalar.FirstOrDefault(x => x.Ad.ToLower().Contains("iş") || x.Ad.ToLower().Contains("is bank"));
                if (k != null) bulunanKasaId = k.Id;
            }
            else if (metin.Contains("ziraat"))
            {
                var k = kasalar.FirstOrDefault(x => x.Ad.ToLower().Contains("ziraat"));
                if (k != null) bulunanKasaId = k.Id;
            }
            else if (metin.Contains("papara"))
            {
                var k = kasalar.FirstOrDefault(x => x.Ad.ToLower().Contains("papara"));
                if (k != null) bulunanKasaId = k.Id;
            }
        }

        // 5. Kategori Bulma (A. ML.NET ile tahmin -> B. Kural bazlı arama -> C. İlk kategori)
        _bulunanKategori = null;

        // ML.NET Kategorizasyon Tahmini yap
        int? mlKategoriId = Servisler.MakineOgrenmesiServisi.Instance.KategoriTahminEt(metin);
        if (mlKategoriId.HasValue)
        {
            _bulunanKategori = _dbContext.Kategoriler.Find(mlKategoriId.Value);
        }

        if (_bulunanKategori == null || _bulunanKategori.Tur != _islemTuru)
        {
            _bulunanKategori = null;
            var adminId = _dbContext.Kullanicilar.Any() ? _dbContext.Kullanicilar.Min(u => u.Id) : 1;
            var kategoriler = _dbContext.Kategoriler
                .Where(k => k.Tur == _islemTuru && k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
                .ToList();

            foreach (var kat in kategoriler)
            {
                if (metin.Contains(kat.Ad.ToLower()))
                {
                    _bulunanKategori = kat;
                    break;
                }
            }

            if (_bulunanKategori == null)
            {
                var zenginlestirmeServisi = ((App)Application.Current).ServiceProvider!.GetRequiredService<Zeytech.GelirGiderTakip.UI.Servisler.ZenginlestirmeServisi>();
                var zenginlesmis = zenginlestirmeServisi.Zenginlestir(metin);
                if (!string.IsNullOrEmpty(zenginlesmis.KategoriAd))
                {
                    _bulunanKategori = kategoriler.FirstOrDefault(k => k.Ad.Equals(zenginlesmis.KategoriAd, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (_bulunanKategori == null)
            {
                _bulunanKategori = _dbContext.Kategoriler
                    .FirstOrDefault(k => k.Tur == _islemTuru && k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId));
            }
        }

        // UI Güncelleme
        ComboIslemTuru.SelectedIndex = _islemTuru == "Gelir" ? 1 : 0;
        KategorileriYukle(_islemTuru);

        if (_bulunanKategori != null)
        {
            ComboKategori.SelectedValue = _bulunanKategori.Id;
        }
        else if (ComboKategori.Items.Count > 0)
        {
            ComboKategori.SelectedIndex = 0;
        }

        if (bulunanKasaId.HasValue)
        {
            ComboKasa.SelectedValue = bulunanKasaId.Value;
        }

        TxtTutar.Text = _bulunanTutar.ToString("N2");
        DateIslemTarihi.SelectedDate = bulunanTarih.Date;

        _aciklama = GirdiTextBox.Text;

        OnIzlemePaneli.Visibility = Visibility.Visible;
        YenileButon.Visibility = Visibility.Visible;
        KaydetButon.IsEnabled = true;
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        decimal tutar = 0;
        if (!UIYardimcisi.KulturBagimsizDecimalParse(TxtTutar.Text, out tutar) || tutar <= 0)
        {
            UIYardimcisi.HataGoster("Lütfen geçerli bir tutar giriniz.", "Hata");
            return;
        }

        if (ComboKategori.SelectedValue == null)
        {
            UIYardimcisi.HataGoster("Lütfen bir kategori seçiniz.", "Hata");
            return;
        }

        if (ComboKasa.SelectedValue == null)
        {
            UIYardimcisi.HataGoster("Lütfen bir kasa seçiniz.", "Hata");
            return;
        }

        if (ComboParaBirimi.SelectedValue == null)
        {
            UIYardimcisi.HataGoster("Lütfen bir para birimi seçiniz.", "Hata");
            return;
        }

        int kategoriId = (int)ComboKategori.SelectedValue;
        int kasaId = (int)ComboKasa.SelectedValue;
        int paraBirimiId = (int)ComboParaBirimi.SelectedValue;
        DateTime islemTarihi = DateIslemTarihi.SelectedDate ?? DateTime.Now;

        try
        {
            var yeniIslem = new Islem
            {
                Tur = _islemTuru,
                Tutar = tutar,
                TutarTL = tutar,
                KategoriId = kategoriId,
                KasaId = kasaId,
                ParaBirimiId = paraBirimiId,
                IslemTarihi = islemTarihi,
                OlusturmaTarihi = DateTime.Now,
                OlusturanId = _kullaniciId,
                Aciklama = "Akıllı Ekle: " + _aciklama
            };

            // TRY değilse kura göre TutarTL hesapla
            var pb = _dbContext.ParaBirimleri.Find(paraBirimiId);
            if (pb != null && pb.Kod != "TRY")
            {
                var kur = _dbContext.DovizKurlari
                    .Where(k => k.ParaBirimiKodu == pb.Kod)
                    .OrderByDescending(k => k.Tarih)
                    .FirstOrDefault();
                if (kur != null)
                {
                    yeniIslem.TutarTL = tutar * kur.Kur;
                }
            }

            _dbContext.Islemler.Add(yeniIslem);
            _dbContext.SaveChanges();

            // ML.NET Kategori modelini arka planda yeniden eğit
            _ = Zeytech.GelirGiderTakip.UI.Servisler.MakineOgrenmesiServisi.Instance.ModeliEgitAsync(_dbContext, _kullaniciId);

            UIYardimcisi.BasariGoster("İşlem başarıyla kaydedildi.");
            this.Close();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Hata oluştu: {ex.Message}", "Hata");
        }
    }

    private void MikrofonButonu_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // tr-TR dil paketinin yüklü olup olmadığını kontrol et
            var yuklüDiller = System.Speech.Recognition.SpeechRecognitionEngine.InstalledRecognizers();
            var trTaniyici = yuklüDiller.FirstOrDefault(r => r.Culture.Name == "tr-TR");
            
            if (trTaniyici == null)
            {
                UIYardimcisi.HataGoster(
                    "Türkçe konuşma tanıma dil paketi yüklü değil.\n\n" +
                    "Yüklemek için: Ayarlar → Saat ve Dil → Konuşma → Konuşma dili\n" +
                    "'Türkçe' ekleyin ve Çevrimdışı konuşma tanımayı indirin.",
                    "Dil Paketi Eksik");
                return;
            }
            
            MikrofonButon.IsEnabled = false;
            MikrofonButon.ToolTip = "Dinleniyor...";
            
            _sesEngine?.Dispose();
            _sesEngine = new System.Speech.Recognition.SpeechRecognitionEngine(trTaniyici);
            _sesEngine.LoadGrammar(new System.Speech.Recognition.DictationGrammar());
            _sesEngine.SetInputToDefaultAudioDevice();
            
            _sesEngine.SpeechRecognized += (s, args) =>
            {
                Dispatcher.Invoke(() =>
                {
                    GirdiTextBox.Text = args.Result.Text;
                    MikrofonButon.IsEnabled = true;
                    MikrofonButon.ToolTip = "Sesli giriş (Türkçe)";
                    _sesEngine?.Dispose();
                    _sesEngine = null;
                });
            };
            
            _sesEngine.SpeechRecognitionRejected += (s, args) =>
            {
                Dispatcher.Invoke(() =>
                {
                    MikrofonButon.IsEnabled = true;
                    MikrofonButon.ToolTip = "Sesli giriş (Türkçe)";
                    UIYardimcisi.UyariGoster("Ses tanınamadı. Lütfen tekrar deneyin.");
                    _sesEngine?.Dispose();
                    _sesEngine = null;
                });
            };
            
            _sesEngine.RecognizeAsync(System.Speech.Recognition.RecognizeMode.Single);
        }
        catch (Exception ex)
        {
            MikrofonButon.IsEnabled = true;
            MikrofonButon.ToolTip = "Sesli giriş (Türkçe)";
            UIYardimcisi.HataGoster(
                $"Mikrofon başlatılamadı: {ex.Message}\n\nMikrofon bağlı ve izin verilmiş olduğundan emin olun.",
                "Mikrofon Hatası");
        }
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}

