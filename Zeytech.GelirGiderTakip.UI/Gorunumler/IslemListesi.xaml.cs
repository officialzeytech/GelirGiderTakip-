using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using System.Threading.Tasks;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class IslemListesi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private bool _isResetting = false;

    public IslemListesi(int kullaniciId)
    {
        InitializeComponent();
        
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        // Filtre verilerini yükle
        FiltreVerileriniYukle();
        
        // İşlemleri yükle
        IslemleriYukle();
    }

    private void FiltreVerileriniYukle()
    {
        try
        {
            var adminId = _dbContext.Kullanicilar.Any() ? _dbContext.Kullanicilar.Min(u => u.Id) : 1;
            // Kategorileri yükle (Tümü seçeneği ile)
            var kategoriler = _dbContext.Kategoriler
                .AsNoTracking()
                .Where(k => k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId))
                .OrderBy(k => k.Ad)
                .ToList();
            
            kategoriler.Insert(0, new Kategori { Id = 0, Ad = "Tümü" });
            KategoriFiltresiComboBox.ItemsSource = kategoriler;
            KategoriFiltresiComboBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Filtre verileri yüklenirken hata: {ex.Message}");
        }
    }

    private async void IslemleriYukle()
    {
        // Erken tetikleme kontrolü
        if (_dbContext == null) return;

        try
        {
            var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
            bool isAdmin = kullanici?.Rol == "Admin" || kullanici?.Rol == "Yonetici";

            // Temel sorgu (AsNoTracking ile)
            var query = _dbContext.Islemler
                .AsNoTracking()
                .Include(i => i.Kategori)
                .Include(i => i.Kasa)
                .Include(i => i.ParaBirimi)
                .Include(i => i.Olusturan)
                .AsQueryable();

            if (!isAdmin)
            {
                query = query.Where(i => i.OlusturanId == _kullaniciId);
            }

            // Filtreleri veritabanı seviyesinde uygula (IQueryable)
            query = FiltreUygula(query);

            // Sıralama
            query = query.OrderByDescending(i => i.IslemTarihi)
                         .ThenByDescending(i => i.OlusturmaTarihi);

            // Veritabanından asenkron olarak çek
            var filtreliIslemler = await query.ToListAsync();

            // DataGrid'e bağla
            if (IslemlerDataGrid != null)
                IslemlerDataGrid.ItemsSource = filtreliIslemler;

            // Özet bilgileri güncelle
            OzetleriGuncelle(filtreliIslemler);

            // Boş liste kontrolü
            if (BosListeMesajiTextBlock != null)
                BosListeMesajiTextBlock.Visibility = filtreliIslemler.Count == 0 
                    ? Visibility.Visible 
                    : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"İşlemler yüklenirken hata: {ex.Message}");
        }
    }

    private IQueryable<Islem> FiltreUygula(IQueryable<Islem> query)
    {
        // Arama filtresi
        if (!string.IsNullOrWhiteSpace(AramaTextBox?.Text))
        {
            var arama = AramaTextBox.Text.ToLower();
            query = query.Where(i => 
                (i.Aciklama != null && i.Aciklama.ToLower().Contains(arama)) ||
                (i.Kategori != null && i.Kategori.Ad != null && i.Kategori.Ad.ToLower().Contains(arama)) ||
                (i.Kasa != null && i.Kasa.Ad != null && i.Kasa.Ad.ToLower().Contains(arama))
            );
        }

        // Tür filtresi
        if (TurFiltresiComboBox.SelectedIndex > 0)
        {
            var seciliTur = ((ComboBoxItem)TurFiltresiComboBox.SelectedItem).Content.ToString();
            query = query.Where(i => i.Tur == seciliTur);
        }

        // Kategori filtresi
        if (KategoriFiltresiComboBox.SelectedValue != null && 
            (int)KategoriFiltresiComboBox.SelectedValue > 0)
        {
            var kategoriId = (int)KategoriFiltresiComboBox.SelectedValue;
            query = query.Where(i => i.KategoriId == kategoriId);
        }

        // Başlangıç tarihi filtresi
        if (BaslangicTarihiDatePicker.SelectedDate.HasValue)
        {
            var baslangic = BaslangicTarihiDatePicker.SelectedDate.Value.Date;
            query = query.Where(i => i.IslemTarihi.Date >= baslangic);
        }

        // Bitiş tarihi filtresi
        if (BitisTarihiDatePicker.SelectedDate.HasValue)
        {
            var bitis = BitisTarihiDatePicker.SelectedDate.Value.Date;
            query = query.Where(i => i.IslemTarihi.Date <= bitis);
        }

        return query;
    }

    private void OzetleriGuncelle(List<Islem> islemler)
    {
        var toplamGelir = islemler.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL);
        var toplamGider = islemler.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL);
        var netTutar = toplamGelir - toplamGider;

        ToplamKayitTextBlock.Text = $"Toplam: {islemler.Count} kayıt";
        ToplamGelirTextBlock.Text = $"{toplamGelir:N2} {FinansYardimcisi.TrySembol}";
        ToplamGiderTextBlock.Text = $"{toplamGider:N2} {FinansYardimcisi.TrySembol}";
        NetTutarTextBlock.Text = $"{netTutar:N2} {FinansYardimcisi.TrySembol}";
    }

    private void Filtre_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isResetting) return;
        IslemleriYukle();
    }

    private void AramaTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isResetting) return;
        IslemleriYukle();
    }

    private void FiltreTemizleButonu_Click(object sender, RoutedEventArgs e)
    {
        _isResetting = true;
        try
        {
            if (AramaTextBox != null) AramaTextBox.Text = string.Empty;
            if (TurFiltresiComboBox != null) TurFiltresiComboBox.SelectedIndex = 0;
            if (KategoriFiltresiComboBox != null) KategoriFiltresiComboBox.SelectedIndex = 0;
            if (BaslangicTarihiDatePicker != null) BaslangicTarihiDatePicker.SelectedDate = null;
            if (BitisTarihiDatePicker != null) BitisTarihiDatePicker.SelectedDate = null;
        }
        finally
        {
            _isResetting = false;
        }
        IslemleriYukle();
    }

    private void YeniIslemButonu_Click(object sender, RoutedEventArgs e)
    {
        var islemFormu = new IslemFormu(_kullaniciId, IslemleriYukle);
        islemFormu.ShowDialog();
    }

    private void ExcelAktar_Click(object sender, RoutedEventArgs e)
    {
        var excelAktarim = new ExcelAktarimPenceresi(_kullaniciId);
        excelAktarim.Owner = Window.GetWindow(this);
        excelAktarim.ShowDialog();
        IslemleriYukle();
    }

    private void DuzenleButonu_Click(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        var seciliIslem = button?.Tag as Islem;
        
        if (seciliIslem != null)
        {
            IslemDuzenle(seciliIslem);
        }
    }

    private void IslemDuzenle(Islem seciliIslem)
    {
        // Taksit grubu varsa soru sor
        if (seciliIslem.TaksitGrubuId != null)
        {
            bool hepsiniGuncelle = UIYardimcisi.SoruSor(
                "Bu işlem bir taksit grubuna ait. Tüm taksitleri de güncelleyelim mi?\n" +
                "(Sadece bu taksit için 'Hayır' seçin)",
                "Taksit Grubu Güncelleme");
            
            var form = new IslemFormu(_kullaniciId, null, seciliIslem);
            form.ShowDialog();
            
            if (hepsiniGuncelle && form.IslemKaydedildi)
            {
                // Güncel işlemi tekrar oku
                var guncelIslem = _dbContext.Islemler.Find(seciliIslem.Id);
                if (guncelIslem != null)
                {
                    var grupIslemleri = _dbContext.Islemler
                        .Where(i => i.TaksitGrubuId == seciliIslem.TaksitGrubuId 
                                 && i.Id != seciliIslem.Id).ToList();
                    foreach (var grupIslemi in grupIslemleri)
                    {
                        grupIslemi.KategoriId = guncelIslem.KategoriId;
                        grupIslemi.KasaId = guncelIslem.KasaId;
                        grupIslemi.Aciklama = guncelIslem.Aciklama;
                    }
                    _dbContext.SaveChanges();
                    UIYardimcisi.BasariGoster($"Taksit grubundaki {grupIslemleri.Count + 1} işlem güncellendi.");
                }
            }
        }
        else
        {
            var form = new IslemFormu(_kullaniciId, null, seciliIslem);
            form.ShowDialog();
        }
        
        IslemleriYukle();
    }

    private void SilButonu_Click(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        var islem = button?.Tag as Islem;
        
        if (islem != null)
        {
            // Şifre onayı al
            if (!SifreOnayPenceresi.SifreOnayiAl(this, _kullaniciId, "İşlem Silme"))
            {
                return;
            }

            if (!string.IsNullOrEmpty(islem.TaksitGrubuId))
            {
                var sonuc = MessageBox.Show(
                    "Bu işlem bir taksit grubuna ait. Sadece bu işlemi silmek için 'Evet', gruptaki tüm taksitleri silmek için 'Hayır', iptal etmek için 'İptal'e tıklayın.",
                    "Taksitli İşlem Silme",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (sonuc == MessageBoxResult.Cancel) return;

                if (sonuc == MessageBoxResult.No)
                {
                    var grupIslemleri = _dbContext.Islemler.Where(i => i.TaksitGrubuId == islem.TaksitGrubuId).ToList();
                    _dbContext.Islemler.RemoveRange(grupIslemleri);
                    AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "İşlem Silme", $"Taksit Grubu Silindi (Grup ID: {islem.TaksitGrubuId}, Adet: {grupIslemleri.Count})");
                }
                else
                {
                    _dbContext.Islemler.Remove(islem);
                    AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "İşlem Silme", $"Taksitli İşlem Silindi (ID: {islem.Id}, Tutar: {islem.Tutar:N2})");
                }
            }
            else
            {
                bool onay = UIYardimcisi.SoruSor(
                    $"Bu işlemi silmek istediğinize emin misiniz?\n\n" +
                    $"Tür: {islem.Tur}\n" +
                    $"Kategori: {islem.Kategori?.Ad}\n" +
                    $"Tutar: {islem.Tutar:N2} {islem.ParaBirimi?.Sembol}\n" +
                    $"Tarih: {islem.IslemTarihi:dd.MM.yyyy}",
                    "İşlem Sil");

                if (!onay) return;
                _dbContext.Islemler.Remove(islem);
                AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "İşlem Silme", $"İşlem Silindi (ID: {islem.Id}, Tutar: {islem.Tutar:N2}, Tür: {islem.Tur})");
            }

            try
            {
                _dbContext.SaveChanges();
                UIYardimcisi.BasariGoster("İşlem(ler) başarıyla silindi.");
                IslemleriYukle();
            }
            catch (Exception ex)
            {
                UIYardimcisi.HataGoster($"İşlem silinirken hata: {ex.Message}");
            }
        }
    }

    private void IslemlerDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Çift tıklama ile doğrudan düzenleme modunu aç
        if (IslemlerDataGrid.SelectedItem is Islem islem)
        {
            IslemDuzenle(islem);
        }
    }

    private void GeriButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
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
}

