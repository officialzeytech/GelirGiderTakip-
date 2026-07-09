using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class HedefFormu : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly Action? _yenilemeCallback;
    private readonly Hedef? _duzenlenecekHedef;

    public HedefFormu(int kullaniciId, Action? yenilemeCallback = null, Hedef? duzenlenecekHedef = null)
    {
        InitializeComponent();
        
        _kullaniciId = kullaniciId;
        _yenilemeCallback = yenilemeCallback;
        _duzenlenecekHedef = duzenlenecekHedef;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        if (_duzenlenecekHedef == null)
        {
            SonTarihDatePicker.SelectedDate = DateTime.Now.AddMonths(6);
        }
        else
        {
            this.Title = "Hedef Düzenle";
            BaslikTextBlock.Text = "Hedef Düzenle";
        }
        
        VerileriYukle();
    }

    private void VerileriYukle()
    {
        try
        {
            ParaBirimiComboBox.ItemsSource = _dbContext.ParaBirimleri.Where(p => p.Aktifmi).ToList();
            KasaComboBox.ItemsSource = _dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();

            if (_duzenlenecekHedef != null)
            {
                AdTextBox.Text = _duzenlenecekHedef.Ad;
                ParaBirimiComboBox.SelectedValue = _duzenlenecekHedef.ParaBirimiId;
                TutarTextBox.Text = _duzenlenecekHedef.HedefTutar.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",");
                KasaComboBox.SelectedValue = _duzenlenecekHedef.KasaId;
                SonTarihDatePicker.SelectedDate = _duzenlenecekHedef.SonTarih;
                AktifmiCheckBox.IsChecked = _duzenlenecekHedef.Aktifmi;
                
                if (!string.IsNullOrEmpty(_duzenlenecekHedef.GorselYolu))
                {
                    _secilenGorselYolu = _duzenlenecekHedef.GorselYolu;
                    GorseliGuncelle();
                }
            }
            else
            {
                ParaBirimiComboBox.SelectedIndex = 0;
                if (KasaComboBox.Items.Count > 0) KasaComboBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata: {ex.Message}");
        }
    }

    private void TutarTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        Regex regex = new Regex(@"^[0-9.,]+$");
        e.Handled = !regex.IsMatch(e.Text);
    }

    private string? _secilenGorselYolu;

    private void GorselSec_Click(object sender, RoutedEventArgs e)
    {
        Microsoft.Win32.OpenFileDialog ofd = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Resim Dosyaları|*.jpg;*.jpeg;*.png;*.gif",
            Title = "Hedef İçin Görsel Seç"
        };
        
        if (ofd.ShowDialog() == true)
        {
            _secilenGorselYolu = ofd.FileName;
            GorseliGuncelle();
        }
    }

    private void GorselKaldir_Click(object sender, RoutedEventArgs e)
    {
        _secilenGorselYolu = null;
        GorseliGuncelle();
    }

    private void GorseliGuncelle()
    {
        if (!string.IsNullOrEmpty(_secilenGorselYolu))
        {
            try
            {
                var uri = new Uri(_secilenGorselYolu, UriKind.Absolute);
                SecilenGorselBrush.ImageSource = new System.Windows.Media.Imaging.BitmapImage(uri);
                GorselOnizlemePaneli.Visibility = Visibility.Visible;
                EmojiSecimBorder.Visibility = Visibility.Collapsed;
            }
            catch
            {
                _secilenGorselYolu = null;
                GorselOnizlemePaneli.Visibility = Visibility.Collapsed;
                EmojiSecimBorder.Visibility = Visibility.Visible;
            }
        }
        else
        {
            GorselOnizlemePaneli.Visibility = Visibility.Collapsed;
            EmojiSecimBorder.Visibility = Visibility.Visible;
        }
    }

    private string? GorselKaydet()
    {
        if (string.IsNullOrEmpty(_secilenGorselYolu)) return null;

        // Dosya zaten bizim klasörümüzdeyse dokunma
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var targetFolder = System.IO.Path.Combine(appData, "Zeytech", "GelirGiderTakip", "Gorseller", "Hedefler");
        
        if (_secilenGorselYolu.StartsWith(targetFolder, StringComparison.OrdinalIgnoreCase))
        {
            return _secilenGorselYolu;
        }

        try
        {
            if (!System.IO.Directory.Exists(targetFolder))
                System.IO.Directory.CreateDirectory(targetFolder);

            var ext = System.IO.Path.GetExtension(_secilenGorselYolu);
            var newFileName = $"{Guid.NewGuid()}{ext}";
            var newPath = System.IO.Path.Combine(targetFolder, newFileName);

            System.IO.File.Copy(_secilenGorselYolu, newPath, true);
            return newPath;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Hedef görseli kopyalanırken hata oluştu.");
            return null;
        }
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        HataMesajiTextBlock.Visibility = Visibility.Collapsed;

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
            string selectedEmoji = EmojiWrapPanel.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Content?.ToString() ?? "🎯";
            string? yeniGorselYolu = GorselKaydet();

            if (_duzenlenecekHedef != null)
            {
                _duzenlenecekHedef.Ad = AdTextBox.Text.Trim();
                _duzenlenecekHedef.HedefTutar = tutar;
                _duzenlenecekHedef.ParaBirimiId = (int)ParaBirimiComboBox.SelectedValue;
                _duzenlenecekHedef.KasaId = (int)KasaComboBox.SelectedValue;
                _duzenlenecekHedef.SonTarih = SonTarihDatePicker.SelectedDate ?? DateTime.MinValue;
                _duzenlenecekHedef.Aktifmi = AktifmiCheckBox.IsChecked ?? true;
                _duzenlenecekHedef.Emoji = selectedEmoji;
                _duzenlenecekHedef.GorselYolu = string.IsNullOrEmpty(yeniGorselYolu) ? null : yeniGorselYolu;

                _dbContext.SaveChanges();
                
                AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Hedef Güncelleme", $"'{_duzenlenecekHedef.Ad}' hedefi (Tutar: {tutar:N2}) işlemi yapıldı.");
            }
            else
            {
                var hedef = new Hedef
                {
                    Ad = AdTextBox.Text.Trim(),
                    HedefTutar = tutar,
                    ParaBirimiId = (int)ParaBirimiComboBox.SelectedValue,
                    KasaId = (int)KasaComboBox.SelectedValue,
                    SonTarih = SonTarihDatePicker.SelectedDate ?? DateTime.Now,
                    Aktifmi = AktifmiCheckBox.IsChecked ?? true,
                    Emoji = selectedEmoji,
                    GorselYolu = string.IsNullOrEmpty(yeniGorselYolu) ? null : yeniGorselYolu,
                    OlusturanId = _kullaniciId,
                    OlusturmaTarihi = DateTime.Now
                };

                var islemler = _dbContext.Islemler.Where(i => i.KasaId == hedef.KasaId && i.ParaBirimiId == hedef.ParaBirimiId).ToList();
                decimal gelir = islemler.Where(i => i.Tur == "Gelir").Sum(i => i.Tutar);
                decimal gider = islemler.Where(i => i.Tur == "Gider").Sum(i => i.Tutar);
                hedef.BaslangicBakiye = gelir - gider;

                _dbContext.Hedefler.Add(hedef);
                _dbContext.SaveChanges();
                
                AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Hedef Ekleme", $"'{hedef.Ad}' hedefi (Tutar: {tutar:N2}) işlemi yapıldı.");
            }
            
            UIYardimcisi.BasariGoster("Hedef başarıyla kaydedildi!");
            
            _yenilemeCallback?.Invoke();
            this.Close();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Hedef kaydedilirken hata oluştu: {ex.Message}");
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

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}
