using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler
{
    public partial class GelismisAnalizler : Window
    {
        private readonly FinansDbBaglami _dbContext;
        private readonly int _kullaniciId;
        private int _seciliYil;

        public GelismisAnalizler(int kullaniciId = 1)
        {
            InitializeComponent();
            _kullaniciId = kullaniciId;
            _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
            
            // Yılları doldur
            var islemler = _dbContext.Islemler.Where(i => i.OlusturanId == _kullaniciId).ToList();
            var yillar = islemler.Select(i => i.IslemTarihi.Year).Distinct().OrderByDescending(y => y).ToList();
            if (!yillar.Contains(DateTime.Now.Year)) yillar.Add(DateTime.Now.Year);
            
            YilComboBox.ItemsSource = yillar;
            _seciliYil = DateTime.Now.Year;
            YilComboBox.SelectedItem = _seciliYil;
            Loaded += async (_, _) => await VerileriHesaplaVeGoster();
        }

        private void KapatButonu_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        private async void YilComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (YilComboBox.SelectedItem is int yil)
            {
                _seciliYil = yil;
                await VerileriHesaplaVeGoster();
            }
        }

        private async System.Threading.Tasks.Task VerileriHesaplaVeGoster()
        {
            try
            {
                YukleniyorKatmani.Visibility = Visibility.Visible;

                var islemler = await _dbContext.Islemler
                    .Include(i => i.Kategori)
                    .Where(i => i.OlusturanId == _kullaniciId && i.IslemTarihi.Year == _seciliYil)
                    .ToListAsync();

                // 1. Aylık Trend Grafiği (Ocak - Aralık)
                var aylar = new[] { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
                var aylikGelirler = new double[12];
                var aylikGiderler = new double[12];

                foreach (var islem in islemler)
                {
                    int ayIndeks = islem.IslemTarihi.Month - 1;
                    if (islem.Tur == "Gelir") aylikGelirler[ayIndeks] += (double)islem.TutarTL;
                    else aylikGiderler[ayIndeks] += (double)islem.TutarTL;
                }

                TrendGrafik.Series = new ISeries[]
                {
                    new ColumnSeries<double>
                    {
                        Name = "Gelir",
                        Values = aylikGelirler,
                        Fill = new SolidColorPaint(SKColor.Parse("#2E7D32")), // Yeşil
                        MaxBarWidth = 30
                    },
                    new ColumnSeries<double>
                    {
                        Name = "Gider",
                        Values = aylikGiderler,
                        Fill = new SolidColorPaint(SKColor.Parse("#D32F2F")), // Kırmızı
                        MaxBarWidth = 30
                    }
                };

                TrendGrafik.XAxes = new[]
                {
                    new Axis
                    {
                        Labels = aylar,
                        LabelsPaint = new SolidColorPaint(SKColor.Parse("#1E293B")),
                        SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0")),
                        TicksPaint = new SolidColorPaint(SKColor.Parse("#CBD5E1")),
                        TextSize = 13
                    }
                };
                
                TrendGrafik.YAxes = new[]
                {
                    new Axis
                    {
                        LabelsPaint = new SolidColorPaint(SKColor.Parse("#1E293B")),
                        SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0")),
                        TextSize = 12,
                        Labeler = value => value.ToString("C0")
                    }
                };

                // 2. Kategori Dağılımı (Gider)
                var giderKategorileri = islemler.Where(i => i.Tur == "Gider" && i.Kategori != null)
                    .GroupBy(i => i.Kategori!.Ad)
                    .Select(g => new { Kategori = g.Key, Toplam = g.Sum(i => (double)i.TutarTL) })
                    .OrderByDescending(x => x.Toplam)
                    .Take(7) // İlk 7 kategori
                    .ToList();

                var giderSeries = new List<ISeries>();
                foreach (var k in giderKategorileri)
                {
                    giderSeries.Add(new PieSeries<double>
                    {
                        Name = k.Kategori,
                        Values = new[] { k.Toplam },
                        DataLabelsPaint = new SolidColorPaint(SKColors.White),
                        DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                        DataLabelsFormatter = point => point.Coordinate.PrimaryValue.ToString("C0"),
                        InnerRadius = 50 // Donut tarzı için
                    });
                }
                GiderKategoriGrafik.Series = giderSeries;

                // 3. Kategori Dağılımı (Gelir)
                var gelirKategorileri = islemler.Where(i => i.Tur == "Gelir" && i.Kategori != null)
                    .GroupBy(i => i.Kategori!.Ad)
                    .Select(g => new { Kategori = g.Key, Toplam = g.Sum(i => (double)i.TutarTL) })
                    .OrderByDescending(x => x.Toplam)
                    .ToList();

                var gelirSeries = new List<ISeries>();
                foreach (var k in gelirKategorileri)
                {
                    gelirSeries.Add(new PieSeries<double>
                    {
                        Name = k.Kategori,
                        Values = new[] { k.Toplam },
                        DataLabelsPaint = new SolidColorPaint(SKColors.White),
                        DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                        DataLabelsFormatter = point => point.Coordinate.PrimaryValue.ToString("C0"),
                        InnerRadius = 50
                    });
                }
                GelirKategoriGrafik.Series = gelirSeries;

                // 4. Yıllık Özet KPI Kartları ve Aylık Tablo
                decimal toplamGelir = islemler.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL);
                decimal toplamGider = islemler.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL);
                decimal netTasarruf = toplamGelir - toplamGider;
                decimal tasarrufOrani = toplamGelir > 0 ? (netTasarruf / toplamGelir) * 100 : 0;

                TxtToplamGelir.Text = $"{toplamGelir:N2} ₺";
                TxtToplamGider.Text = $"{toplamGider:N2} ₺";
                TxtNetTasarruf.Text = $"{netTasarruf:N2} ₺";
                
                if (netTasarruf < 0)
                {
                    TxtNetTasarruf.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#EF4444"));
                }
                else
                {
                    TxtNetTasarruf.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2196F3"));
                }

                TxtTasarrufOrani.Text = $"%{tasarrufOrani:N1}";
                if (tasarrufOrani < 0)
                {
                    TxtTasarrufOrani.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#EF4444"));
                }
                else
                {
                    TxtTasarrufOrani.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#9C27B0"));
                }

                // Aylık Özet Listesi
                var aylikOzetListesi = new List<AylikOzetModel>();
                for (int i = 0; i < 12; i++)
                {
                    decimal gelir = (decimal)aylikGelirler[i];
                    decimal gider = (decimal)aylikGiderler[i];
                    decimal tasarruf = gelir - gider;
                    decimal oran = gelir > 0 ? (tasarruf / gelir) * 100 : 0;

                    aylikOzetListesi.Add(new AylikOzetModel
                    {
                        AyAdi = $"{aylar[i]} {_seciliYil}",
                        Gelir = gelir,
                        Gider = gider,
                        Tasarruf = tasarruf,
                        Oran = oran
                    });
                }
                AylikOzetGrid.ItemsSource = aylikOzetListesi;

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Analizler yüklenirken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                YukleniyorKatmani.Visibility = Visibility.Collapsed;
            }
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

    public class AylikOzetModel
    {
        public string AyAdi { get; set; } = "";
        public decimal Gelir { get; set; }
        public decimal Gider { get; set; }
        public decimal Tasarruf { get; set; }
        public decimal Oran { get; set; }

        public string GelirGosterim => $"{Gelir:N2} ₺";
        public string GiderGosterim => $"{Gider:N2} ₺";
        public string TasarrufGosterim => $"{Tasarruf:N2} ₺";
        public string OranGosterim => Gelir > 0 ? $"%{Oran:N1}" : "-";
    }
}
