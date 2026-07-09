using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class WidgetAyarlariPenceresi : Window
{
    private readonly int _kullaniciId;
    private bool _loadingData = false;
    
    public ObservableCollection<ActiveWidgetInfo> ActiveWidgets { get; set; } = new();

    public WidgetAyarlariPenceresi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        LstActiveWidgets.ItemsSource = ActiveWidgets;
        AyarlariYukle();
    }

    private void AyarlariYukle()
    {
        try
        {
            _loadingData = true;
            
            // Read saved config or fallback to defaults
            var seciliWidgetlarStr = Zeytech.GelirGiderTakip.UI.Yardimcilar.KullaniciAyarlariYardimcisi.AyarOku(
                _kullaniciId, "SeciliWidgetlar", 
                "AylikNakitAkisi:Wide,HarcamaDagilimi:Normal,Hedefler:Normal,Abonelikler:Normal,SonIslemler:Wide,ButceDurum:Normal,BekleyenTaksitler:Normal,KasaDurumlari:Normal,Piyasa:Normal,HizliIslemler:Normal,Analiz:Normal,HesapMakinesi:Normal,ExcelPdfAktarim:Normal");
            
            var tokens = seciliWidgetlarStr.Split(',', StringSplitOptions.RemoveEmptyEntries);

            ActiveWidgets.Clear();

            // Set checkboxes and populate active list
            foreach (var token in tokens)
            {
                var parts = token.Split(':');
                var kod = parts[0];
                var boyut = parts.Length > 1 ? parts[1] : "Normal";

                var ad = GetWidgetDisplayName(kod);
                if (ad != "Bilinmeyen")
                {
                    ActiveWidgets.Add(new ActiveWidgetInfo { Kod = kod, Ad = ad, Boyut = boyut });
                }
            }

            // Sync Checkboxes based on ActiveWidgets
            ChkAylikNakitAkisi.IsChecked = ActiveWidgets.Any(w => w.Kod == "AylikNakitAkisi");
            ChkKasaDurumlari.IsChecked = ActiveWidgets.Any(w => w.Kod == "KasaDurumlari");
            ChkPiyasa.IsChecked = ActiveWidgets.Any(w => w.Kod == "Piyasa");
            ChkHarcamaDagilimi.IsChecked = ActiveWidgets.Any(w => w.Kod == "HarcamaDagilimi");
            ChkButce.IsChecked = ActiveWidgets.Any(w => w.Kod == "ButceDurum");
            ChkHedefler.IsChecked = ActiveWidgets.Any(w => w.Kod == "Hedefler");
            ChkAnaliz.IsChecked = ActiveWidgets.Any(w => w.Kod == "Analiz");
            ChkSonIslemler.IsChecked = ActiveWidgets.Any(w => w.Kod == "SonIslemler");
            ChkAbonelikler.IsChecked = ActiveWidgets.Any(w => w.Kod == "Abonelikler");

            ChkHizliIslemler.IsChecked = ActiveWidgets.Any(w => w.Kod == "HizliIslemler");
            ChkHesapMakinesi.IsChecked = ActiveWidgets.Any(w => w.Kod == "HesapMakinesi");
            ChkExcelPdfAktarim.IsChecked = ActiveWidgets.Any(w => w.Kod == "ExcelPdfAktarim");

        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ayarlar yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _loadingData = false;
        }
    }

    private string GetWidgetDisplayName(string kod)
    {
        return kod switch
        {
            "AylikNakitAkisi" => "Aylık Nakit Akışı (Grafik)",
            "KasaDurumlari" => "Kasa Durumları (Bakiyeler)",
            "Piyasa" => "Canlı Kurlar (Döviz & Altın)",
            "HarcamaDagilimi" => "Harcama Dağılımı (Kategoriler)",
            "ButceDurum" => "Bütçe Durumu (Aylık Limitler)",
            "Hedefler" => "Birikim Hedefleri",
            "Analiz" => "Detaylı Tasarruf Analizi",
            "SonIslemler" => "Son İşlemler (Son Hareketler)",
            "Abonelikler" => "Abonelikler & Düzenli Ödemeler",

            "BekleyenTaksitler" => "Bekleyen Taksitler",
            "HizliIslemler" => "Hızlı İşlem Kısayolları",
            "HesapMakinesi" => "Hesap Makinesi Widgetı",
            "ExcelPdfAktarim" => "Excel & PDF Veri Aktarımı",
            _ => "Bilinmeyen"
        };
    }

    private void Checkbox_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingData) return;

        var chk = sender as CheckBox;
        if (chk == null) return;

        var kod = chk.Name switch
        {
            "ChkAylikNakitAkisi" => "AylikNakitAkisi",
            "ChkKasaDurumlari" => "KasaDurumlari",
            "ChkPiyasa" => "Piyasa",
            "ChkHarcamaDagilimi" => "HarcamaDagilimi",
            "ChkButce" => "ButceDurum",
            "ChkHedefler" => "Hedefler",
            "ChkAnaliz" => "Analiz",
            "ChkSonIslemler" => "SonIslemler",
            "ChkAbonelikler" => "Abonelikler",


            "ChkHizliIslemler" => "HizliIslemler",
            "ChkHesapMakinesi" => "HesapMakinesi",
            "ChkExcelPdfAktarim" => "ExcelPdfAktarim",
            _ => ""
        };

        if (string.IsNullOrEmpty(kod)) return;

        if (chk.IsChecked == true)
        {
            // Add if not present
            if (!ActiveWidgets.Any(w => w.Kod == kod))
            {
                var ad = GetWidgetDisplayName(kod);
                // Default sizes
                var varsayilanBoyut = kod switch
                {
                    "AylikNakitAkisi" => "Wide",
                    "SonIslemler" => "Wide",
                    _ => "Normal"
                };
                ActiveWidgets.Add(new ActiveWidgetInfo { Kod = kod, Ad = ad, Boyut = varsayilanBoyut });
            }
        }
        else
        {
            // Remove if present
            var item = ActiveWidgets.FirstOrDefault(w => w.Kod == kod);
            if (item != null)
            {
                ActiveWidgets.Remove(item);
            }
        }
    }

    private void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var tokens = ActiveWidgets.Select(w => $"{w.Kod}:{w.Boyut}");
            var configValue = string.Join(",", tokens);

            Zeytech.GelirGiderTakip.UI.Yardimcilar.KullaniciAyarlariYardimcisi.AyarYaz(_kullaniciId, "SeciliWidgetlar", configValue);
            
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ayarlar kaydedilirken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Iptal_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void TumunuSec_Click(object sender, RoutedEventArgs e)
    {
        ChkAylikNakitAkisi.IsChecked = true;
        ChkKasaDurumlari.IsChecked = true;
        ChkPiyasa.IsChecked = true;
        ChkHarcamaDagilimi.IsChecked = true;
        ChkButce.IsChecked = true;
        ChkHedefler.IsChecked = true;
        ChkAnaliz.IsChecked = true;
        ChkSonIslemler.IsChecked = true;
        ChkAbonelikler.IsChecked = true;

        ChkHizliIslemler.IsChecked = true;
        ChkHesapMakinesi.IsChecked = true;
        ChkExcelPdfAktarim.IsChecked = true;
    }

    private void Temizle_Click(object sender, RoutedEventArgs e)
    {
        ChkAylikNakitAkisi.IsChecked = false;
        ChkKasaDurumlari.IsChecked = false;
        ChkPiyasa.IsChecked = false;
        ChkHarcamaDagilimi.IsChecked = false;
        ChkButce.IsChecked = false;
        ChkHedefler.IsChecked = false;
        ChkAnaliz.IsChecked = false;
        ChkSonIslemler.IsChecked = false;
        ChkAbonelikler.IsChecked = false;

        ChkHizliIslemler.IsChecked = false;
        ChkHesapMakinesi.IsChecked = false;
        ChkExcelPdfAktarim.IsChecked = false;
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            try { this.DragMove(); } catch { }
        }
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void BtnTasiYukari_Click(object sender, RoutedEventArgs e)
    {
        var btn = sender as Button;
        var context = btn?.DataContext as ActiveWidgetInfo;
        if (context == null) return;

        var index = ActiveWidgets.IndexOf(context);
        if (index > 0)
        {
            ActiveWidgets.Move(index, index - 1);
        }
    }

    private void BtnTasiAsagi_Click(object sender, RoutedEventArgs e)
    {
        var btn = sender as Button;
        var context = btn?.DataContext as ActiveWidgetInfo;
        if (context == null) return;

        var index = ActiveWidgets.IndexOf(context);
        if (index >= 0 && index < ActiveWidgets.Count - 1)
        {
            ActiveWidgets.Move(index, index + 1);
        }
    }

    private Point _dragStartPoint;

    private void LstActiveWidgets_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Prevent dragging if the user clicked on a button, combobox or other interactive controls
        var element = e.OriginalSource as DependencyObject;
        while (element != null)
        {
            if (element is Button || element is ComboBox || element is ComboBoxItem)
            {
                return;
            }
            element = VisualTreeHelper.GetParent(element);
        }

        _dragStartPoint = e.GetPosition(null);
    }

    private void LstActiveWidgets_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            Point mousePos = e.GetPosition(null);
            Vector diff = _dragStartPoint - mousePos;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                // Get the dragged ListBoxItem
                var listBox = sender as ListBox;
                if (listBox == null) return;

                var listBoxItem = FindVisualParent<ListBoxItem>((DependencyObject)e.OriginalSource);

                if (listBoxItem != null)
                {
                    // Find the data bound to this item
                    var data = listBox.ItemContainerGenerator.ItemFromContainer(listBoxItem) as ActiveWidgetInfo;
                    if (data != null)
                    {
                        DragDrop.DoDragDrop(listBoxItem, data, DragDropEffects.Move);
                    }
                }
            }
        }
    }

    private void LstActiveWidgets_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(ActiveWidgetInfo)))
        {
            var droppedData = e.Data.GetData(typeof(ActiveWidgetInfo)) as ActiveWidgetInfo;
            var listBox = sender as ListBox;

            if (droppedData != null && listBox != null)
            {
                // Find where it was dropped
                var listBoxItem = FindVisualParent<ListBoxItem>((DependencyObject)e.OriginalSource);

                if (listBoxItem != null)
                {
                    var targetData = listBox.ItemContainerGenerator.ItemFromContainer(listBoxItem) as ActiveWidgetInfo;
                    if (targetData != null && droppedData != targetData)
                    {
                        int oldIndex = ActiveWidgets.IndexOf(droppedData);
                        int newIndex = ActiveWidgets.IndexOf(targetData);

                        if (oldIndex >= 0 && newIndex >= 0)
                        {
                            ActiveWidgets.Move(oldIndex, newIndex);
                        }
                    }
                }
            }
        }
    }

    private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
    {
        DependencyObject parentObject = VisualTreeHelper.GetParent(child);
        if (parentObject == null) return null;
        if (parentObject is T parent) return parent;
        return FindVisualParent<T>(parentObject);
    }
}

public class ActiveWidgetInfo : INotifyPropertyChanged
{
    private string _boyut = "Normal";

    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    
    public string Boyut
    {
        get => _boyut;
        set
        {
            if (_boyut != value)
            {
                _boyut = value;
                OnPropertyChanged(nameof(Boyut));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
