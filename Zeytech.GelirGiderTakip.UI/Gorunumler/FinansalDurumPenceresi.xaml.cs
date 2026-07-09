using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class FinansalDurumPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private DateTime _baslangic;
    private DateTime _bitis;

    public FinansalDurumPenceresi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!
                         .GetRequiredService<FinansDbBaglami>();

        // Varsayılan: Bu ay
        _baslangic = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        _bitis     = DateTime.Now.Date;

        BaslangicDP.SelectedDate = _baslangic;
        BitisDP.SelectedDate     = _bitis;

        VerileriYukle();
    }

    // â”€â”€â”€ Tarih seçici olayları â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void Tarih_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (BaslangicDP?.SelectedDate == null || BitisDP?.SelectedDate == null) return;
        _baslangic = BaslangicDP.SelectedDate.Value.Date;
        _bitis     = BitisDP.SelectedDate.Value.Date;
        if (_baslangic > _bitis) return;
        VerileriYukle();
    }

    private void Bugun_Click(object sender, RoutedEventArgs e)
        => AyarlaVeYukle(DateTime.Now.Date, DateTime.Now.Date);

    private void BuHafta_Click(object sender, RoutedEventArgs e)
    {
        var bugun = DateTime.Now.Date;
        var pz    = bugun.AddDays(-(int)bugun.DayOfWeek + 1); // Pazartesi
        AyarlaVeYukle(pz, bugun);
    }

    private void BuAy_Click(object sender, RoutedEventArgs e)
        => AyarlaVeYukle(new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1), DateTime.Now.Date);

    private void UcAy_Click(object sender, RoutedEventArgs e)
        => AyarlaVeYukle(DateTime.Now.Date.AddMonths(-3), DateTime.Now.Date);

    private void BuYil_Click(object sender, RoutedEventArgs e)
        => AyarlaVeYukle(new DateTime(DateTime.Now.Year, 1, 1), DateTime.Now.Date);

    private void Tumu_Click(object sender, RoutedEventArgs e)
    {
        var ilkIslem = _dbContext.Islemler
            .Where(i => i.OlusturanId == _kullaniciId)
            .Min(i => (DateTime?)i.IslemTarihi);
        var baslangic = ilkIslem.HasValue ? ilkIslem.Value.Date : DateTime.Now.Date.AddYears(-1);
        AyarlaVeYukle(baslangic, DateTime.Now.Date);
    }

    private void AyarlaVeYukle(DateTime baslangic, DateTime bitis)
    {
        _baslangic = baslangic;
        _bitis     = bitis;
        BaslangicDP.SelectedDate = baslangic;
        BitisDP.SelectedDate     = bitis;
        VerileriYukle();
    }

    private void GeriButonu_Click(object sender, RoutedEventArgs e) => this.Close();

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void GelismisAnalizlerButonu_Click(object sender, RoutedEventArgs e)
    {
        var pencere = new GelismisAnalizler(_kullaniciId);
        pencere.Owner = this;
        pencere.ShowDialog();
    }

    // â”€â”€â”€ Ana Veri Yükleme â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void VerileriYukle()
    {
        try
        {
            var islemler = _dbContext.Islemler
                .Include(i => i.Kategori)
                .Include(i => i.ParaBirimi)
                .Where(i => i.OlusturanId == _kullaniciId &&
                            i.IslemTarihi.Date >= _baslangic &&
                            i.IslemTarihi.Date <= _bitis)
                .OrderBy(i => i.IslemTarihi)
                .ToList()
                .Where(i => !FinansYardimcisi.KasaTransferiMi(i))
                .ToList();

            // Kur listesi (canlı kur yoksa TutarTL kullan)
            var kurlar = _dbContext.DovizKurlari.ToList();

            // TRY karşılığı hesapla
            decimal HesaplaTL(Cekirdek.Modeller.Islem islem)
            {
                if (islem.TutarTL > 0) return islem.TutarTL;
                if (islem.ParaBirimi?.Kod == "TRY" || islem.ParaBirimi == null) return islem.Tutar;
                var dbKod = FinansYardimcisi.DbKurKodu(FinansYardimcisi.ApiKurKodu(islem.ParaBirimi.Kod));
                var kur = kurlar
                    .Where(k => k.ParaBirimiKodu == dbKod)
                    .OrderByDescending(k => k.Tarih)
                    .FirstOrDefault();
                return kur != null ? islem.Tutar * kur.Kur : islem.Tutar;
            }

            var tumGelir = islemler.Where(i => i.Tur == "Gelir").Sum(i => HesaplaTL(i));
            var tumGider = islemler.Where(i => i.Tur == "Gider").Sum(i => HesaplaTL(i));
            var netBakiye = tumGelir - tumGider;

            int gelirSayisi = islemler.Count(i => i.Tur == "Gelir");
            int giderSayisi = islemler.Count(i => i.Tur == "Gider");

            // â”€â”€â”€ Özet Kartlar â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            OzetGelirText.Text       = $"{tumGelir:N2} {FinansYardimcisi.TrySembol}";
            GelirIslemSayisiText.Text = $"{gelirSayisi} işlem";
            OzetGiderText.Text       = $"{tumGider:N2} {FinansYardimcisi.TrySembol}";
            GiderIslemSayisiText.Text = $"{giderSayisi} işlem";
            OzetNetText.Text         = $"{netBakiye:N2} {FinansYardimcisi.TrySembol}";
            if (netBakiye < 0)
            {
                OzetNetText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
                NetDurumText.Text        = "Negatif bakiye";
            }
            else
            {
                OzetNetText.Foreground = Brushes.White;
                NetDurumText.Text        = "Pozitif bakiye";
            }

            decimal tasarruf = tumGelir > 0 ? Math.Round((netBakiye / tumGelir) * 100, 1) : 0;
            TasarrufOraniText.Text     = $"% {tasarruf}";
            TasarrufAciklamaText.Text  = tasarruf >= 20 ? "Harika tasarruf!" :
                                         tasarruf >= 0  ? "Dengeli bütçe"   : "Bütçe aşımı";

            // Dönem etiketi
            int gunSayisi = (_bitis - _baslangic).Days + 1;
            DonemEtiket.Text = $"{_baslangic:dd.MM.yyyy} – {_bitis:dd.MM.yyyy}  ({gunSayisi} gün)";

            // â”€â”€â”€ Grafik â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var gunler       = new List<string>();
            var gelirSeri    = new List<double>();
            var giderSeri    = new List<double>();

            if (gunSayisi <= 45)
            {
                // Günlük gruplama
                for (var d = _baslangic; d <= _bitis; d = d.AddDays(1))
                {
                    var gunIslemler = islemler.Where(i => i.IslemTarihi.Date == d).ToList();
                    double g  = (double)gunIslemler.Where(i => i.Tur == "Gelir").Sum(i => HesaplaTL(i));
                    double gi = (double)gunIslemler.Where(i => i.Tur == "Gider").Sum(i => HesaplaTL(i));

                    gunler.Add(d.ToString("dd MMM"));
                    gelirSeri.Add(g);
                    giderSeri.Add(gi);
                }
            }
            else if (gunSayisi <= 180)
            {
                // Haftalık gruplama
                for (var d = _baslangic; d <= _bitis; d = d.AddDays(7))
                {
                    var haftaSonu = d.AddDays(6) > _bitis ? _bitis : d.AddDays(6);
                    var haftaIslemler = islemler.Where(i => i.IslemTarihi.Date >= d.Date && i.IslemTarihi.Date <= haftaSonu.Date).ToList();
                    double g = (double)haftaIslemler.Where(i => i.Tur == "Gelir").Sum(i => HesaplaTL(i));
                    double gi = (double)haftaIslemler.Where(i => i.Tur == "Gider").Sum(i => HesaplaTL(i));

                    gunler.Add($"{d.ToString("dd MMM")} - {haftaSonu.ToString("dd MMM")}");
                    gelirSeri.Add(g);
                    giderSeri.Add(gi);
                }
            }
            else
            {
                // Aylık gruplama
                var kultur = new System.Globalization.CultureInfo("tr-TR");
                var d = new DateTime(_baslangic.Year, _baslangic.Month, 1);
                while (d <= _bitis)
                {
                    var aySonu = new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month));
                    if (aySonu > _bitis) aySonu = _bitis;

                    var ayIslemler = islemler.Where(i => i.IslemTarihi.Date >= d.Date && i.IslemTarihi.Date <= aySonu.Date).ToList();
                    double g = (double)ayIslemler.Where(i => i.Tur == "Gelir").Sum(i => HesaplaTL(i));
                    double gi = (double)ayIslemler.Where(i => i.Tur == "Gider").Sum(i => HesaplaTL(i));

                    gunler.Add(d.ToString("MMMM yyyy", kultur));
                    gelirSeri.Add(g);
                    giderSeri.Add(gi);

                    d = d.AddMonths(1);
                }
            }

            GunlukGrafik.Series = new ISeries[]
            {
                new LineSeries<double>
                {
                    Values          = gelirSeri,
                    Name            = "Gelir",
                    Stroke          = new SolidColorPaint(new SKColor(5,150,105))  { StrokeThickness = 3 },
                    GeometryStroke  = new SolidColorPaint(new SKColor(5,150,105))  { StrokeThickness = 2 },
                    GeometrySize    = 6,
                    Fill            = new SolidColorPaint(new SKColor(5,150,105,40))
                },
                new LineSeries<double>
                {
                    Values          = giderSeri,
                    Name            = "Gider",
                    Stroke          = new SolidColorPaint(new SKColor(220,38,38))  { StrokeThickness = 3 },
                    GeometryStroke  = new SolidColorPaint(new SKColor(220,38,38))  { StrokeThickness = 2 },
                    GeometrySize    = 6,
                    Fill            = new SolidColorPaint(new SKColor(220,38,38,40))
                }
            };

            GunlukGrafik.XAxes = new Axis[]
            {
                new Axis
                {
                    Labels          = gunler,
                    LabelsRotation  = gunler.Count > 20 ? 45 : 0,
                    LabelsPaint     = new SolidColorPaint(SKColor.Parse("#1E293B")),
                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0")),
                    TicksPaint      = new SolidColorPaint(SKColor.Parse("#CBD5E1")),
                    TextSize        = 11
                }
            };
            GunlukGrafik.YAxes = new Axis[]
            {
                new Axis
                {
                    LabelsPaint     = new SolidColorPaint(SKColor.Parse("#1E293B")),
                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0")),
                    Labeler         = v => $"₺{v:N0}",
                    TextSize        = 11
                }
            };

            // â”€â”€â”€ Kategori Dağılımı â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var kategoriOzetler = islemler
                .Where(i => i.Tur == "Gider")
                .GroupBy(i => i.Kategori?.Ad ?? "Diğer")
                .Select(g => new { KategoriAdi = g.Key, Toplam = g.Sum(i => HesaplaTL(i)) })
                .OrderByDescending(x => x.Toplam)
                .Take(10)
                .ToList();

            double maxToplam = kategoriOzetler.Any() ? (double)kategoriOzetler[0].Toplam : 1;
            const double maxBarPx = 200.0;

            KategoriListesi.ItemsSource = kategoriOzetler.Select(k => new KategoriOzetVM
            {
                KategoriAdi  = k.KategoriAdi,
                TutarStr     = $"{k.Toplam:N2} {FinansYardimcisi.TrySembol}",
                BarGenislik  = (double)k.Toplam / maxToplam * maxBarPx
            }).ToList();

            // â”€â”€â”€ Günlük Detay Tablosu â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var gunlukDetay = new List<GunlukDetayVM>();

            for (var d = _bitis; d >= _baslangic; d = d.AddDays(-1))
            {
                var gunIslemler = islemler.Where(i => i.IslemTarihi.Date == d).ToList();
                decimal g2  = gunIslemler.Where(i => i.Tur == "Gelir").Sum(i => HesaplaTL(i));
                decimal gi2 = gunIslemler.Where(i => i.Tur == "Gider").Sum(i => HesaplaTL(i));
                decimal net = g2 - gi2;

                // Yalnızca işlem olan günleri göster
                if (gunIslemler.Count == 0 && (_bitis - _baslangic).Days > 31) continue;

                // Öne çıkan kategori
                string notlar = "";
                var onKategori = gunIslemler
                    .GroupBy(i => i.Kategori?.Ad ?? "")
                    .OrderByDescending(g => g.Sum(i => HesaplaTL(i)))
                    .FirstOrDefault();
                if (onKategori != null) notlar = $"En yüksek: {onKategori.Key}";

                gunlukDetay.Add(new GunlukDetayVM
                {
                    TarihStr    = d.ToString("dd.MM.yyyy"),
                    GunAdi      = d.ToString("dddd", new System.Globalization.CultureInfo("tr-TR")),
                    GelirStr    = g2 > 0 ? $"{g2:N2} {FinansYardimcisi.TrySembol}" : "—",
                    GiderStr    = gi2 > 0 ? $"{gi2:N2} {FinansYardimcisi.TrySembol}" : "—",
                    NetStr      = net != 0 ? $"{net:N2} {FinansYardimcisi.TrySembol}" : "—",
                    NetRenk     = net >= 0 ? "#059669" : "#DC2626",
                    IslemSayisi = gunIslemler.Count,
                    Notlar      = notlar
                });
            }

            GunlukDetayGrid.ItemsSource = gunlukDetay;
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata: {ex.Message}");
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            this.DragMove();
    }
}

// â”€â”€â”€ View Model Sınıfları â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

public class KategoriOzetVM
{
    public string KategoriAdi { get; set; } = "";
    public string TutarStr    { get; set; } = "";
    public double BarGenislik { get; set; }
}

public class GunlukDetayVM
{
    public string TarihStr    { get; set; } = "";
    public string GunAdi      { get; set; } = "";
    public string GelirStr    { get; set; } = "";
    public string GiderStr    { get; set; } = "";
    public string NetStr      { get; set; } = "";
    public string NetRenk     { get; set; } = "#059669";
    public int    IslemSayisi { get; set; }
    public string Notlar      { get; set; } = "";
}

