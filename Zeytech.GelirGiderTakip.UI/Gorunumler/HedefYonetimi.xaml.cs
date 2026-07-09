using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using System.Linq;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class HedefYonetimi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;

    public HedefYonetimi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        VerileriYukle();
    }

    private void Kapat_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            this.DragMove();
    }

    private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
    {
        if (this.WindowState == WindowState.Maximized)
        {
            this.WindowState = WindowState.Normal;
            MaximizeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.Fullscreen;
        }
        else
        {
            this.WindowState = WindowState.Maximized;
            MaximizeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.FullscreenExit;
        }
    }

    private void YeniBirikimKasasiEkle_Click(object sender, RoutedEventArgs e)
    {
        var form = new KasaFormu(_kullaniciId, varsayilanTur: "Kumbara");
        form.Owner = this;
        form.ShowDialog();
        if (form.IslemBasarili)
        {
            // Refresh ComboBox
            KasaComboBox.ItemsSource = _dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();
            
            // Select the newly added Kasa
            var sonKasa = _dbContext.Kasalar
                .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
                .OrderByDescending(k => k.Id)
                .FirstOrDefault();
            if (sonKasa != null)
            {
                KasaComboBox.SelectedValue = sonKasa.Id;
            }
        }
    }

    private void VerileriYukle()
    {
        try
        {
            ParaBirimiComboBox.ItemsSource = _dbContext.ParaBirimleri.ToList();
            if (ParaBirimiComboBox.Items.Count > 0) ParaBirimiComboBox.SelectedIndex = 0;

            KasaComboBox.ItemsSource = _dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();
            if (KasaComboBox.Items.Count > 0) KasaComboBox.SelectedIndex = 0;

            HedefleriYukle();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Veriler yüklenirken hata: " + ex.Message);
        }
    }

    private void HedefleriYukle()
    {
        try
        {
            var hedefler = _dbContext.Hedefler
                .Where(h => h.Aktifmi && h.OlusturanId == _kullaniciId)
                .Select(h => new { 
                    h.Id, h.Ad, h.HedefTutar, h.SonTarih, h.KasaId,
                    ParaBirimi = h.ParaBirimi.Sembol,
                    ParaBirimiId = h.ParaBirimiId,
                    KasaAdi = h.Kasa.Ad,
                    h.BaslangicBakiye,
                    h.OlusturmaTarihi,
                    h.Emoji
                })
                .ToList();

            var tumIslemler = _dbContext.Islemler.Where(i => i.OlusturanId == _kullaniciId).ToList();

            var viewModeller = new List<HedefViewModel>();

            foreach (var h in hedefler)
            {
                // Kasa bazında sadece hedefin para birimine ait net bakiyeyi hesapla
                // Veya tüm bakiyeleri TRY olarak hesaplayıp hedefi de TRY'ye çevirebiliriz.
                // Basit olması adına hedefin kendi para birimindeki net bakiyesine bakacağız.
                
                var kasaIslemleri = tumIslemler.Where(i => i.KasaId == h.KasaId && i.ParaBirimiId == h.ParaBirimiId).ToList();
                var gelir = kasaIslemleri.Where(i => i.Tur == "Gelir").Sum(i => i.Tutar);
                var gider = kasaIslemleri.Where(i => i.Tur == "Gider").Sum(i => i.Tutar);
                var netBakiye = gelir - gider;

                // Snapshot'tan bu yana biriken tutar
                var ilerleme = netBakiye - h.BaslangicBakiye;
                if (ilerleme < 0) ilerleme = 0;

                var yuzde = h.HedefTutar > 0 ? (double)(ilerleme * 100 / h.HedefTutar) : 0;
                if (yuzde > 100) yuzde = 100;

                string renk = "#4CAF50"; // Yeşil (İyi)
                if (yuzde < 25) renk = "#F44336"; // Kırmızı (Zayıf)
                else if (yuzde < 75) renk = "#FF9800"; // Turuncu (Orta)
                else if (yuzde == 100) renk = "#2196F3"; // Mavi (Tamamlandı)

                string zamanDurumu = "";
                if (h.SonTarih > DateTime.MinValue && h.SonTarih != default)
                {
                    int kalanGun = (h.SonTarih.Date - DateTime.Now.Date).Days;
                    if (yuzde == 100) zamanDurumu = "Tamamlandı!";
                    else if (kalanGun < 0) zamanDurumu = "Süre Doldu!";
                    else if (kalanGun == 0) zamanDurumu = "Son Gün!";
                    else zamanDurumu = $"{kalanGun} gün kaldı";
                }
                else
                {
                    zamanDurumu = yuzde == 100 ? "Tamamlandı!" : "Süresiz Hedef";
                }

                string motivasyon = "";
                if (yuzde == 100) motivasyon = "Tebrikler! Hedefinize ulaştınız! 🎉";
                else if (yuzde >= 80) motivasyon = "Harika gidiyorsun, hedefe çok az kaldı! 🚀";
                else if (yuzde >= 50) motivasyon = "Yarıyı geçtin, aynen böyle devam et! 💪";
                else if (yuzde > 0) motivasyon = "Güzel başlangıç, damlaya damlaya göl olur! 🌱";
                else motivasyon = "Hadi başlayalım, ilk adımı atma zamanı! ✨";

                // Ekleme ve çıkarma geçmişini sorgula (Hedef oluşturulduktan sonra eklenen/çıkarılan işlemler)
                var gecmisIslemler = kasaIslemleri
                    .Where(i => i.OlusturmaTarihi >= h.OlusturmaTarihi)
                    .OrderByDescending(i => i.IslemTarihi)
                    .ThenByDescending(i => i.Id)
                    .Select(i => new HedefGecmisViewModel
                    {
                        TarihStr = i.IslemTarihi.ToString("dd.MM.yyyy"),
                        Tur = i.Tur,
                        TutarStr = $"{(i.Tur == "Gelir" ? "+" : "-")}{i.Tutar:N2} {h.ParaBirimi}",
                        Aciklama = i.Aciklama ?? (i.Tur == "Gelir" ? "Birikim Eklendi" : "Birikim Çekildi"),
                        YonRenk = i.Tur == "Gelir" ? new SolidColorBrush(Color.FromRgb(76, 175, 80)) : new SolidColorBrush(Color.FromRgb(244, 67, 54)),
                        YonSembol = i.Tur == "Gelir" ? "Plus" : "Minus"
                    })
                    .ToList();

                var realHedef = _dbContext.Hedefler.Find(h.Id);
                viewModeller.Add(new HedefViewModel
                {
                    Id = h.Id,
                    OrjinalHedef = realHedef!,
                    Ad = h.Ad,
                    Emoji = h.Emoji ?? "🎯",
                    GorselYolu = realHedef?.GorselYolu,
                    HedefTutarStr = $"{h.HedefTutar:N2} {h.ParaBirimi}",
                    ToplananTutarStr = $"{ilerleme:N2} {h.ParaBirimi}",
                    Yuzde = yuzde,
                    DurumRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString(renk)),
                    KasaAdi = h.KasaAdi,
                    ZamanDurumu = zamanDurumu,
                    MotivasyonMesaji = motivasyon,
                    BaslangicTarihiStr = h.OlusturmaTarihi.ToString("dd.MM.yyyy"),
                    BaslangicBakiyeStr = $"{h.BaslangicBakiye:N2} {h.ParaBirimi}",
                    Gecmis = gecmisIslemler
                });
            }

            HedeflerItemsControl.ItemsSource = viewModeller.OrderByDescending(v => v.Yuzde).ToList();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Hedefler yüklenirken hata: " + ex.Message);
        }
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AdTextBox.Text))
        {
            UIYardimcisi.UyariGoster("Lütfen hedef adını girin.");
            return;
        }

        if (!UIYardimcisi.KulturBagimsizDecimalParse(TutarTextBox.Text, out decimal tutar) || tutar <= 0)
        {
            UIYardimcisi.UyariGoster("Lütfen geçerli bir tutar girin.");
            return;
        }

        if (ParaBirimiComboBox.SelectedValue == null || KasaComboBox.SelectedValue == null)
        {
            UIYardimcisi.UyariGoster("Lütfen para birimi ve kasa seçin.");
            return;
        }



        try
        {
            // Hedef oluşturulurken mevcut kasa bakiyesini snapshot al
            int kasaId = (int)KasaComboBox.SelectedValue;
            int paraBirimiId = (int)ParaBirimiComboBox.SelectedValue;
            var kasaIslemleri = _dbContext.Islemler
                .Where(i => i.KasaId == kasaId && i.ParaBirimiId == paraBirimiId && i.OlusturanId == _kullaniciId)
                .ToList();
            var snapshotGelir = kasaIslemleri.Where(i => i.Tur == "Gelir").Sum(i => i.Tutar);
            var snapshotGider = kasaIslemleri.Where(i => i.Tur == "Gider").Sum(i => i.Tutar);
            var kasaBakiyesiSnapshot = snapshotGelir - snapshotGider;

            var hedef = new Hedef
            {
                Ad = AdTextBox.Text.Trim(),
                HedefTutar = tutar,
                ParaBirimiId = paraBirimiId,
                KasaId = kasaId,
                SonTarih = SonTarihDatePicker.SelectedDate ?? DateTime.MinValue,
                OlusturanId = _kullaniciId,
                OlusturmaTarihi = DateTime.Now,
                BaslangicBakiye = kasaBakiyesiSnapshot,
                Emoji = EmojiWrapPanel.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Content?.ToString() ?? "🎯"
            };

            _dbContext.Hedefler.Add(hedef);
            _dbContext.SaveChanges();

            UIYardimcisi.BasariGoster("Birikim hedefi başarıyla oluşturuldu.");
            
            // Formu temizle
            AdTextBox.Clear();
            TutarTextBox.Clear();
            SonTarihDatePicker.SelectedDate = null;
            HedefleriYukle();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster("Hata: " + ex.Message);
        }
    }
    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is HedefViewModel vm && vm.OrjinalHedef != null)
        {
            var form = new HedefFormu(_kullaniciId, HedefleriYukle, vm.OrjinalHedef);
            form.Owner = this;
            form.ShowDialog();
        }
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is HedefViewModel vm && vm.OrjinalHedef != null)
        {
            // Şifre onayı al
            if (!SifreOnayPenceresi.SifreOnayiAl(this, _kullaniciId, "Hedef Silme"))
            {
                return;
            }

            bool onay = UIYardimcisi.SoruSor($"{vm.Ad} hedefini silmek istediğinize emin misiniz?", "Onay");
            if (onay)
            {
                try
                {
                    vm.OrjinalHedef.Aktifmi = false;
                    _dbContext.SaveChanges();
                    HedefleriYukle();
                    UIYardimcisi.BasariGoster("Hedef silindi.");
                }
                catch (Exception ex)
                {
                    UIYardimcisi.HataGoster($"Hedef silinirken hata: {ex.Message}");
                }
            }
        }
    }
    private void Card_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Butonlara tıklanmışsa kartın detayını açma
        var clickedElement = e.OriginalSource as DependencyObject;
        while (clickedElement != null && clickedElement != sender)
        {
            if (clickedElement is Button)
            {
                return;
            }
            clickedElement = VisualTreeHelper.GetParent(clickedElement);
        }

        if (sender is FrameworkElement element && element.DataContext is HedefViewModel vm)
        {
            vm.IsExpanded = !vm.IsExpanded;
        }
    }
}

public class HedefGecmisViewModel
{
    public string TarihStr { get; set; } = "";
    public string Tur { get; set; } = ""; 
    public string TutarStr { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public SolidColorBrush YonRenk { get; set; } = null!;
    public string YonSembol { get; set; } = ""; 
}

public class HedefViewModel : INotifyPropertyChanged
{
    public int Id { get; set; }
    public Hedef OrjinalHedef { get; set; } = null!;
    public string Ad { get; set; } = "";
    public string Emoji { get; set; } = "🎯";
    public string? GorselYolu { get; set; }
    public string HedefTutarStr { get; set; } = "";
    public string ToplananTutarStr { get; set; } = "";
    public double Yuzde { get; set; }
    public SolidColorBrush DurumRenk { get; set; } = null!;
    public string KasaAdi { get; set; } = "";
    public string ZamanDurumu { get; set; } = "";
    public string MotivasyonMesaji { get; set; } = "";
    public string BaslangicTarihiStr { get; set; } = "";
    public string BaslangicBakiyeStr { get; set; } = "";
    public List<HedefGecmisViewModel> Gecmis { get; set; } = new();

    private bool _isExpanded;
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded != value)
            {
                _isExpanded = value;
                OnPropertyChanged();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
