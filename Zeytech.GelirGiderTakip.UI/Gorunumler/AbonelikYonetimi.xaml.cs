using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using System.Linq;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class AbonelikYonetimi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;

    public AbonelikYonetimi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        // Veritabanındaki bozuk ikon verilerini temizle (Migration)
        try
        {
            var bozukAbonelikler = _dbContext.Abonelikler
                .Where(a => a.Ikon != null && a.Ikon.Contains("System.Windows.Controls.ComboBoxItem:"))
                .ToList();
            if (bozukAbonelikler.Any())
            {
                foreach (var ab in bozukAbonelikler)
                {
                    ab.Ikon = ab.Ikon.Replace("System.Windows.Controls.ComboBoxItem: ", "").Trim();
                }
                _dbContext.SaveChanges();
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Abonelik ikon düzeltme migrasyonu sırasında hata.");
        }

        VerileriYukle();
        SonrakiOdemeDatePicker.SelectedDate = DateTime.Now.Date;
    }

    private void Kapat_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left && e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
        {
            try { this.DragMove(); } catch { }
        }
    }

    private void VerileriYukle()
    {
        try
        {
            var sablonlar = new[] { "Netflix", "Spotify", "YouTube Premium", "Disney+", "Amazon Prime", "iCloud", "Microsoft 365", "Ev Kirası", "İnternet Faturası", "Elektrik Faturası", "Su Faturası", "Doğalgaz Faturası", "Aidat", "Cep Telefonu", "GAİN", "Exxen", "TOD (beIN)", "S Sport Plus", "BluTV", "ChatGPT Plus", "Storytel", "Duolingo", "Canva", "Adobe Creative Cloud", "GitHub Copilot", "PlayStation Plus", "Xbox Game Pass" };
            AdComboBox.ItemsSource = sablonlar;

            ParaBirimiComboBox.ItemsSource = _dbContext.ParaBirimleri.Where(p => p.Aktifmi).ToList();
            if (ParaBirimiComboBox.Items.Count > 0) ParaBirimiComboBox.SelectedIndex = 0;

            var adminId = _dbContext.Kullanicilar.Min(u => u.Id);
            KategoriComboBox.ItemsSource = _dbContext.Kategoriler
                .Where(k => k.Tur == "Gider" && k.Aktifmi 
                         && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
                .ToList();
            if (KategoriComboBox.Items.Count > 0) KategoriComboBox.SelectedIndex = 0;

            KasaComboBox.ItemsSource = _dbContext.Kasalar
                .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();
            if (KasaComboBox.Items.Count > 0) KasaComboBox.SelectedIndex = 0;

            AbonelikleriYukle();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Veriler yüklenirken hata: " + ex.Message);
        }
    }

    private void AbonelikleriYukle()
    {
        try
        {
            var abonelikler = _dbContext.Abonelikler
                .Where(a => a.Aktifmi && a.OlusturanId == _kullaniciId)
                .Select(a => new { 
                    a.Id, a.Ad, a.Tutar, a.SonrakiOdemeTarihi, a.PeriyotGun, a.Ikon,
                    ParaBirimi = a.ParaBirimi.Sembol,
                    KategoriAdi = a.Kategori.Ad,
                    KasaAdi = a.Kasa.Ad
                })
                .OrderBy(a => a.SonrakiOdemeTarihi)
                .ToList();

            var viewModeller = new List<AbonelikViewModel>();

            foreach (var a in abonelikler)
            {
                int kalanGun = (a.SonrakiOdemeTarihi.Date - DateTime.Now.Date).Days;
                
                string renk = "#1976D2"; // Mavi
                string tarihDurumStr = "";

                if (kalanGun < 0)
                {
                    renk = "#B91C1C"; // Kırmızı (Gecikmiş)
                    tarihDurumStr = $"Gecikti ({-kalanGun} gün)";
                }
                else if (kalanGun == 0)
                {
                    renk = "#D97706"; // Turuncu (Bugün)
                    tarihDurumStr = "Bugün Ödenecek!";
                }
                else if (kalanGun <= 3)
                {
                    renk = "#D97706"; // Turuncu (Yaklaşıyor)
                    tarihDurumStr = $"{kalanGun} gün kaldı";
                }
                else
                {
                    tarihDurumStr = $"{kalanGun} gün kaldı ({a.SonrakiOdemeTarihi:dd.MM.yyyy})";
                }
                string brandIcon = !string.IsNullOrEmpty(a.Ikon) ? a.Ikon : "CreditCardOutline";
                string lowerAd = a.Ad.ToLower();

                if (string.IsNullOrEmpty(a.Ikon))
                {
                    if (lowerAd.Contains("netflix")) { brandIcon = "Netflix"; }
                    else if (lowerAd.Contains("spotify")) { brandIcon = "Spotify"; }
                    else if (lowerAd.Contains("youtube")) { brandIcon = "Youtube"; }
                    else if (lowerAd.Contains("amazon") || lowerAd.Contains("prime")) { brandIcon = "Amazon"; }
                    else if (lowerAd.Contains("apple")) { brandIcon = "Apple"; }
                    else if (lowerAd.Contains("google")) { brandIcon = "GooglePlay"; }
                    else if (lowerAd.Contains("disney")) { brandIcon = "TelevisionClassic"; }
                    else if (lowerAd.Contains("steam")) { brandIcon = "Steam"; }
                    else if (lowerAd.Contains("xbox")) { brandIcon = "Xbox"; }
                    else if (lowerAd.Contains("playstation")) { brandIcon = "SonyPlaystation"; }
                    else if (lowerAd.Contains("kira")) { brandIcon = "HomeCity"; }
                    else if (lowerAd.Contains("su") || lowerAd.Contains("iski")) { brandIcon = "WaterOutline"; }
                    else if (lowerAd.Contains("elektrik")) { brandIcon = "FlashOutline"; }
                    else if (lowerAd.Contains("doğalgaz") || lowerAd.Contains("gaz")) { brandIcon = "Fire"; }
                    else if (lowerAd.Contains("internet")) { brandIcon = "Wifi"; }
                    else if (lowerAd.Contains("telefon") || lowerAd.Contains("turkcell") || lowerAd.Contains("vodafone") || lowerAd.Contains("turk telekom")) { brandIcon = "Cellphone"; }
                    else if (lowerAd.Contains("gain")) { brandIcon = "PlayCircleOutline"; }
                    else if (lowerAd.Contains("exxen")) { brandIcon = "Video"; }
                    else if (lowerAd.Contains("tod") || lowerAd.Contains("bein")) { brandIcon = "SportsSoccer"; }
                    else if (lowerAd.Contains("s sport") || lowerAd.Contains("ssport")) { brandIcon = "Trophy"; }
                    else if (lowerAd.Contains("mubi")) { brandIcon = "Filmstrip"; }
                    else if (lowerAd.Contains("blutv") || lowerAd.Contains("max")) { brandIcon = "TelevisionClassic"; }
                    else if (lowerAd.Contains("chatgpt") || lowerAd.Contains("openai") || lowerAd.Contains("gpt")) { brandIcon = "Brain"; }
                    else if (lowerAd.Contains("claude") || lowerAd.Contains("anthropic")) { brandIcon = "Robot"; }
                    else if (lowerAd.Contains("midjourney")) { brandIcon = "Palette"; }
                    else if (lowerAd.Contains("github") || lowerAd.Contains("copilot")) { brandIcon = "Github"; }
                    else if (lowerAd.Contains("canva")) { brandIcon = "Draw"; }
                    else if (lowerAd.Contains("adobe") || lowerAd.Contains("photoshop")) { brandIcon = "Brush"; }
                    else if (lowerAd.Contains("storytel") || lowerAd.Contains("sesli kitap")) { brandIcon = "Headphones"; }
                    else if (lowerAd.Contains("duolingo")) { brandIcon = "Translate"; }
                    else if (lowerAd.Contains("gym") || lowerAd.Contains("fitness") || lowerAd.Contains("macfit") || lowerAd.Contains("spor")) { brandIcon = "Dumbbell"; }
                    else if (lowerAd.Contains("icloud")) { brandIcon = "Cloud"; }
                    else if (lowerAd.Contains("microsoft 365") || lowerAd.Contains("office")) { brandIcon = "MicrosoftOffice"; }
                    else if (lowerAd.Contains("patreon") || lowerAd.Contains("substack")) { brandIcon = "HeartOutline"; }
                }

                string brandColor = GetBrandColor(a.Ad, brandIcon);

                viewModeller.Add(new AbonelikViewModel
                {
                    Id = a.Id,
                    Ad = a.Ad,
                    TutarStr = $"{a.Tutar:N2} {a.ParaBirimi}",
                    KategoriKasaStr = $"{a.KategoriAdi} • {a.KasaAdi} • {a.PeriyotGun} günde bir",
                    TarihDurumStr = tarihDurumStr,
                    DurumRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString(renk)),
                    Ikon = brandIcon,
                    ArkaPlanRenk = brandColor
                });
            }

            AboneliklerItemsControl.ItemsSource = viewModeller;

            // Load All Subscriptions for Tab 2 Grid
            var tumAbonelikler = _dbContext.Abonelikler
                .Include(a => a.ParaBirimi)
                .Include(a => a.Kasa)
                .Include(a => a.Kategori)
                .Where(a => a.OlusturanId == _kullaniciId)
                .OrderBy(a => a.SonrakiOdemeTarihi)
                .ToList();
            
            AboneliklerDataGrid.ItemsSource = tumAbonelikler;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Abonelikler yüklenirken hata: " + ex.Message);
        }
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AdComboBox.Text))
        {
            UIYardimcisi.UyariGoster("Lütfen abonelik adını girin.");
            return;
        }

        if (!UIYardimcisi.KulturBagimsizDecimalParse(TutarTextBox.Text, out decimal tutar) || tutar <= 0)
        {
            UIYardimcisi.UyariGoster("Lütfen geçerli bir tutar girin.");
            return;
        }

        if (ParaBirimiComboBox.SelectedValue == null || KategoriComboBox.SelectedValue == null || KasaComboBox.SelectedValue == null)
        {
            UIYardimcisi.UyariGoster("Lütfen zorunlu alanları seçin.");
            return;
        }

        if (SonrakiOdemeDatePicker.SelectedDate == null)
        {
            UIYardimcisi.UyariGoster("Lütfen ödeme tarihini seçin.");
            return;
        }

        if (!int.TryParse(PeriyotTextBox.Text, out int periyot) || periyot <= 0)
        {
            UIYardimcisi.UyariGoster("Lütfen geçerli bir periyot (gün sayısı) girin.");
            return;
        }



        try
        {
            var abonelik = new Abonelik
            {
                Ad = AdComboBox.Text.Trim(),
                Ikon = null, // Formdan henüz ikon seçimi yok, manuel ikon için formu güncelleyeceğiz.
                Tutar = tutar,
                ParaBirimiId = (int)ParaBirimiComboBox.SelectedValue,
                KategoriId = (int)KategoriComboBox.SelectedValue,
                KasaId = (int)KasaComboBox.SelectedValue,
                SonrakiOdemeTarihi = SonrakiOdemeDatePicker.SelectedDate.Value,
                PeriyotGun = periyot,
                OlusturanId = _kullaniciId,
                OlusturmaTarihi = DateTime.Now,
                Aktifmi = true
            };

            // Eğer özel bir IkonComboBox varsa onu al (ComboBoxItem.Content değerini düzgün al)
            var ikonComboBox = FindName("IkonComboBox") as ComboBox;
            if (ikonComboBox?.SelectedItem is ComboBoxItem seciliItem)
            {
                string seciliIkon = seciliItem.Content?.ToString() ?? "Otomatik";
                if (seciliIkon != "Otomatik")
                {
                    abonelik.Ikon = seciliIkon;
                }
                else
                {
                    abonelik.Ikon = null;
                }
            }

            _dbContext.Abonelikler.Add(abonelik);
            _dbContext.SaveChanges();

            UIYardimcisi.BasariGoster("Abonelik kaydedildi.");
            
            AdComboBox.Text = "";
            TutarTextBox.Clear();
            AbonelikleriYukle();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Hata: " + ex.Message);
        }
    }

    private void Odendi_Click(object sender, RoutedEventArgs e)
    {
        var btn = sender as Button;
        if (btn?.Tag == null) return;

        int id = 0;
        if (btn.Tag is int intId)
        {
            id = intId;
        }
        else if (btn.Tag is AbonelikViewModel avm)
        {
            id = avm.Id;
        }
        else if (btn.Tag is Abonelik ab)
        {
            id = ab.Id;
        }

        var abonelik = _dbContext.Abonelikler.Find(id);
        
        if (abonelik != null)
        {
            var activeWindow = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) 
                               ?? Application.Current.MainWindow;

            string mesaj = $"'{abonelik.Ad}' ödemesini yapıldı olarak işaretlemek istiyorsunuz.\n\n" +
                           "Bu ödemeyi işlemlerinize GİDER olarak kaydetmek ister misiniz?\n\n" +
                           "• EVET: Ödemeyi yapıldı işaretler ve işlemlere Gider kaydı ekler. (Ekstre yüklemiyorsanız bunu seçin)\n" +
                           "• HAYIR: Ödemeyi sadece yapıldı işaretler ve bir sonraki tarihe erteler, işlemlere Gider eklemez. (Zaten otomatik ödemede ise ve ekstre yükleyecekseniz bunu seçin)\n" +
                           "• İPTAL: İşlemi iptal eder.";

            var secim = ModernMesajKutusu.Show(activeWindow, mesaj, "Abonelik Ödeme Seçeneği", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            
            if (secim == MessageBoxResult.Cancel || secim == MessageBoxResult.None)
            {
                return;
            }

            try
            {
                bool giderEkle = secim == MessageBoxResult.Yes;
                int seciliKasaId = abonelik.KasaId;

                if (giderEkle)
                {
                    var secilenKasa = KasaSecimPenceresi.KasaSec(activeWindow, _kullaniciId, abonelik.KasaId);
                    if (secilenKasa == null)
                    {
                        // Kullanıcı kasa seçimini iptal etti, tüm süreci durdur.
                        return;
                    }
                    seciliKasaId = secilenKasa.Value;

                    // Tutar hesaplama (TRY karşılığı için)
                    var pbKod = _dbContext.ParaBirimleri.Find(abonelik.ParaBirimiId)?.Kod;
                    decimal tutarTL = abonelik.Tutar;
                    if (pbKod != "TRY")
                    {
                        var kur = _dbContext.DovizKurlari.OrderByDescending(k => k.Id).FirstOrDefault(k => k.ParaBirimiKodu == pbKod);
                        if (kur != null) tutarTL = abonelik.Tutar * kur.Kur;
                    }

                    // İşlemlere kaydet
                    var islem = new Islem
                    {
                        Tur = "Gider",
                        Tutar = abonelik.Tutar,
                        TutarTL = tutarTL,
                        ParaBirimiId = abonelik.ParaBirimiId,
                        KategoriId = abonelik.KategoriId,
                        KasaId = seciliKasaId,
                        IslemTarihi = DateTime.Now,
                        Aciklama = $"[Otomatik] Abonelik Ödemesi: {abonelik.Ad}",
                        OlusturanId = _kullaniciId,
                        OlusturmaTarihi = DateTime.Now
                    };

                    _dbContext.Islemler.Add(islem);
                }

                // Sonraki ödeme tarihini periyot kadar ileri at
                abonelik.SonrakiOdemeTarihi = abonelik.SonrakiOdemeTarihi.AddDays(abonelik.PeriyotGun);

                _dbContext.SaveChanges();

                string basariMesaji = giderEkle
                    ? "Ödeme başarıyla işlendi, gider kaydı oluşturuldu ve bir sonraki tarihe ertelendi."
                    : "Ödeme yapıldı olarak işaretlendi ve bir sonraki tarihe ertelendi (Gider kaydı eklenmedi).";

                UIYardimcisi.BasariGoster(basariMesaji);
                AbonelikleriYukle();
            }
            catch (Exception ex)
            {
                UIYardimcisi.HataGoster("Hata: " + ex.Message);
            }
        }
    }

    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Abonelik abonelik)
        {
            var form = new AbonelikFormu(_kullaniciId, AbonelikleriYukle, abonelik);
            form.Owner = this;
            form.ShowDialog();
        }
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag != null)
        {
            Abonelik? abonelik = null;
            if (btn.Tag is Abonelik ab)
            {
                abonelik = ab;
            }
            else if (btn.Tag is AbonelikViewModel avm)
            {
                abonelik = _dbContext.Abonelikler.Find(avm.Id);
            }
            else if (btn.Tag is int id)
            {
                abonelik = _dbContext.Abonelikler.Find(id);
            }

            if (abonelik != null)
            {
                // Şifre onayı al
                if (!SifreOnayPenceresi.SifreOnayiAl(this, _kullaniciId, "Abonelik Silme"))
                {
                    return;
                }

                bool onay = UIYardimcisi.SoruSor($"'{abonelik.Ad}' isimli aboneliği silmek istediğinize emin misiniz?", "Abonelik Sil");
                if (onay)
                {
                    try
                    {
                        _dbContext.Abonelikler.Remove(abonelik);
                        _dbContext.SaveChanges();
                        UIYardimcisi.BasariGoster("Abonelik başarıyla silindi.");
                        AbonelikleriYukle();
                    }
                    catch (Exception ex)
                    {
                        UIYardimcisi.HataGoster($"Silinirken hata: {ex.Message}");
                    }
                }
            }
        }
    }

    private string GetBrandColor(string ad, string icon)
    {
        string lowerAd = ad.ToLower();
        string lowerIcon = icon.ToLower();

        if (lowerAd.Contains("netflix") || lowerIcon == "netflix") return "#E50914";
        if (lowerAd.Contains("spotify") || lowerIcon == "spotify") return "#16A34A";
        if (lowerAd.Contains("youtube") || lowerIcon == "youtube") return "#FF0000";
        if (lowerAd.Contains("amazon") || lowerAd.Contains("prime") || lowerIcon == "amazon") return "#00A8E1";
        if (lowerAd.Contains("apple") || lowerIcon == "apple") return "#000000";
        if (lowerAd.Contains("google") || lowerIcon == "googleplay") return "#34A853";
        if (lowerAd.Contains("disney")) return "#113CCF";
        if (lowerAd.Contains("steam") || lowerIcon == "steam") return "#171A21";
        if (lowerAd.Contains("xbox") || lowerIcon == "xbox") return "#107C10";
        if (lowerAd.Contains("playstation") || lowerIcon == "sonyplaystation") return "#003791";
        if (lowerAd.Contains("kira") || lowerIcon == "homecity") return "#475569";
        if (lowerAd.Contains("su") || lowerAd.Contains("iski") || lowerIcon == "wateroutline") return "#2563EB";
        if (lowerAd.Contains("elektrik") || lowerIcon == "flashoutline") return "#D97706";
        if (lowerAd.Contains("doğalgaz") || lowerAd.Contains("gaz") || lowerIcon == "fire") return "#EA580C";
        if (lowerAd.Contains("internet") || lowerIcon == "wifi") return "#7C3AED";
        if (lowerAd.Contains("telefon") || lowerAd.Contains("turkcell") || lowerAd.Contains("vodafone") || lowerAd.Contains("turk telekom") || lowerIcon == "cellphone") return "#0D9488";
        if (lowerAd.Contains("gain")) return "#DC2626";
        if (lowerAd.Contains("exxen")) return "#D97706";
        if (lowerAd.Contains("tod") || lowerAd.Contains("bein") || lowerIcon == "sportssoccer") return "#1E3A8A";
        if (lowerAd.Contains("s sport") || lowerAd.Contains("ssport") || lowerIcon == "trophy") return "#B91C1C";
        if (lowerAd.Contains("mubi") || lowerIcon == "filmstrip") return "#0052CC";
        if (lowerAd.Contains("blutv") || lowerAd.Contains("max")) return "#0891B2";
        if (lowerAd.Contains("chatgpt") || lowerAd.Contains("openai") || lowerAd.Contains("gpt") || lowerIcon == "brain") return "#10A37F";
        if (lowerAd.Contains("claude") || lowerAd.Contains("anthropic") || lowerIcon == "robot") return "#D97706";
        if (lowerAd.Contains("midjourney") || lowerIcon == "palette") return "#581C87";
        if (lowerAd.Contains("github") || lowerAd.Contains("copilot") || lowerIcon == "github") return "#24292E";
        if (lowerAd.Contains("canva") || lowerIcon == "draw") return "#00C4CC";
        if (lowerAd.Contains("adobe") || lowerAd.Contains("photoshop") || lowerIcon == "brush") return "#FF0000";
        if (lowerAd.Contains("storytel") || lowerAd.Contains("sesli kitap") || lowerIcon == "headphones") return "#FF5E3A";
        if (lowerAd.Contains("duolingo") || lowerIcon == "translate") return "#58CC02";
        if (lowerAd.Contains("gym") || lowerAd.Contains("fitness") || lowerAd.Contains("macfit") || lowerAd.Contains("spor") || lowerIcon == "dumbbell") return "#F97316";
        if (lowerAd.Contains("icloud") || lowerIcon == "cloud") return "#38BDF8";
        if (lowerAd.Contains("microsoft 365") || lowerAd.Contains("office") || lowerIcon == "microsoftoffice") return "#EB3C00";
        if (lowerAd.Contains("patreon") || lowerAd.Contains("substack") || lowerIcon == "heartoutline") return "#FF5500";

        return "#3B82F6"; // Default blue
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
}

public class AbonelikViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string TutarStr { get; set; } = "";
    public string KategoriKasaStr { get; set; } = "";
    public string TarihDurumStr { get; set; } = "";
    public SolidColorBrush DurumRenk { get; set; } = null!;
    public string Ikon { get; set; } = "CreditCardOutline";
    public string ArkaPlanRenk { get; set; } = "#1E293B";
}
