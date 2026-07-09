using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using Zeytech.GelirGiderTakip.UI.Servisler;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler
{
    public partial class PiyasaDetayPenceresi : Window
    {
        private readonly DetayliKurBilgisi _kur;

        public PiyasaDetayPenceresi(DetayliKurBilgisi kur)
        {
            InitializeComponent();
            _kur = kur;
            Loaded += PiyasaDetayPenceresi_Loaded;
        }

        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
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

        private void PiyasaDetayPenceresi_Loaded(object sender, RoutedEventArgs e)
        {
            // UI Doldur
            TxtHeaderTitle.Text = $"{_kur.Ad} ({_kur.Kod}) Detayları";
            TxtDovizAdi.Text = _kur.Ad;
            TxtSonGuncelleme.Text = $"Son Güncelleme: {_kur.GuncellenmeZamani:dd.MM.yyyy HH:mm:ss}";
            
            var format = _kur.Kod == "BTC" ? "N0" : "N2";
            TxtSatisFiyati.Text = $"{_kur.Satis.ToString(format)} ₺";
            TxtAlisFiyati.Text = $"{_kur.Alis.ToString(format)} ₺";
            TxtKapanisFiyati.Text = $"{_kur.Kapanis.ToString(format)} ₺";
            TxtBirimiKod.Text = _kur.Kod;

            // Değişim Yüzdesi
            var degisim = _kur.DegisimYuzdesi;
            TxtDegisimYuzdesi.Text = degisim >= 0 ? $"+{degisim:N2}%" : $"{degisim:N2}%";
            
            var green = (Color)ColorConverter.ConvertFromString("#4CAF50");
            var red = (Color)ColorConverter.ConvertFromString("#F44336");
            var gray = (Color)ColorConverter.ConvertFromString("#9E9E9E");

            if (degisim > 0)
            {
                TrendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.TrendingUp;
                TrendIcon.Foreground = new System.Windows.Media.SolidColorBrush(green);
                TxtDegisimYuzdesi.Foreground = TrendIcon.Foreground;
            }
            else if (degisim < 0)
            {
                TrendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.TrendingDown;
                TrendIcon.Foreground = new System.Windows.Media.SolidColorBrush(red);
                TxtDegisimYuzdesi.Foreground = TrendIcon.Foreground;
            }
            else
            {
                TrendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.TrendingNeutral;
                TrendIcon.Foreground = new System.Windows.Media.SolidColorBrush(gray);
                TxtDegisimYuzdesi.Foreground = TrendIcon.Foreground;
            }

            // Varsayılan Çevirici Girişi
            TxtInputMiktar.Text = "1";

            // Grafiği Yükle
            TrendGrafigiYukle();
        }

        private void TrendGrafigiYukle()
        {
            // Son 7 günün simüle edilmiş fiyatlarını oluştur
            var random = new Random();
            var fiyatlar = new List<double>();
            var gunler = new List<string>();
            double guncelFiyat = (double)_kur.Satis;
            
            // Son 7 günü geriye doğru simüle et
            for (int i = 6; i >= 0; i--)
            {
                var tarih = DateTime.Now.AddDays(-i);
                gunler.Add(tarih.ToString("dd MMM"));

                if (i == 0)
                {
                    fiyatlar.Add(guncelFiyat);
                }
                else
                {
                    // %1.5 civarı dalgalanma simülasyonu
                    double degisimOrani = (random.NextDouble() * 3.0 - 1.5) / 100.0;
                    double simuleFiyat = guncelFiyat * (1.0 + degisimOrani);
                    fiyatlar.Add(simuleFiyat);
                }
            }

            // Grafik Renk Belirleme (Yeşil veya Kırmızı)
            var grafikRenk = _kur.DegisimYuzdesi >= 0 ? SKColors.Green : SKColors.Red;

            DetayGrafik.Series = new ISeries[]
            {
                new LineSeries<double>
                {
                    Values = fiyatlar,
                    Name = _kur.Ad,
                    Stroke = new SolidColorPaint(grafikRenk) { StrokeThickness = 3 },
                    GeometryStroke = new SolidColorPaint(grafikRenk) { StrokeThickness = 2 },
                    GeometrySize = 6,
                    LineSmoothness = 0.65,
                    Fill = new LinearGradientPaint(
                        new SKColor[] { grafikRenk.WithAlpha(50), grafikRenk.WithAlpha(0) },
                        new SKPoint(0.5f, 0),
                        new SKPoint(0.5f, 1))
                }
            };

            var labelPaint = new SolidColorPaint(SKColor.Parse("#1E293B"));
            var linePaint = new SolidColorPaint(SKColor.Parse("#E2E8F0"));

            DetayGrafik.XAxes = new Axis[]
            {
                new Axis
                {
                    Labels = gunler,
                    LabelsPaint = labelPaint,
                    SeparatorsPaint = linePaint,
                    TextSize = 12
                }
            };

            DetayGrafik.YAxes = new Axis[]
            {
                new Axis
                {
                    TextSize = 12,
                    LabelsPaint = labelPaint,
                    SeparatorsPaint = linePaint,
                    Labeler = val => val.ToString(_kur.Kod == "BTC" ? "N0" : "N2") + " ₺"
                }
            };
        }

        private bool _isReverseConversion = false;

        private void BtnSwapDirection_Click(object sender, RoutedEventArgs e)
        {
            _isReverseConversion = !_isReverseConversion;
            if (_isReverseConversion)
            {
                TxtBirimiKod.Text = "TRY";
                TxtOutputBirimiKod.Text = _kur.Kod;
            }
            else
            {
                TxtBirimiKod.Text = _kur.Kod;
                TxtOutputBirimiKod.Text = "TRY";
            }
            TxtInputMiktar_TextChanged(null, null);
        }

        private void TxtInputMiktar_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtOutputMiktar == null || TxtInputMiktar == null || _kur == null) return;

            if (UIYardimcisi.KulturBagimsizDecimalParse(TxtInputMiktar.Text, out decimal miktar) && miktar >= 0)
            {
                if (_isReverseConversion)
                {
                    decimal karsilik = _kur.Satis > 0 ? miktar / _kur.Satis : 0;
                    int decimalPlaces = 4;
                    if (_kur.Kod == "BTC") decimalPlaces = 6;
                    TxtOutputMiktar.Text = karsilik.ToString($"N{decimalPlaces}");
                }
                else
                {
                    decimal karsilik = miktar * _kur.Satis;
                    TxtOutputMiktar.Text = karsilik.ToString("N2");
                }
            }
            else
            {
                TxtOutputMiktar.Text = "";
            }
        }

        private void KapatButonu_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
