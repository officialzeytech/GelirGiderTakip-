using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class MasrafVeFaizYonetimi : Window
{
    private readonly int _kullaniciId;
    private readonly FinansDbBaglami _dbContext;
    private List<Islem> _tumIslemler = new();

    public MasrafVeFaizYonetimi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;

        var app = (App)Application.Current;
        _dbContext = app.ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        Loaded += Window_Loaded;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // Yılları ve ayları doldur
        var aylar = new List<string> { "Tümü" };
        var simdi = DateTime.Now;
        for (int i = 0; i < 12; i++)
        {
            aylar.Add(simdi.AddMonths(-i).ToString("MMMM yyyy"));
        }
        CmbAyFiltre.ItemsSource = aylar;
        CmbAyFiltre.SelectedIndex = 0;

        VerileriYukle();
    }

    private void VerileriYukle()
    {
        _tumIslemler = _dbContext.Islemler
            .Include(i => i.Kasa)
            .Include(i => i.Kategori)
            .Include(i => i.ParaBirimi)
            .Where(i => i.OlusturanId == _kullaniciId && i.IsBankaKesintisi)
            .OrderByDescending(i => i.IslemTarihi)
            .ToList();

        FiltreUygula();
        OzetleriHesapla();
    }

    private void OzetleriHesapla()
    {
        decimal toplam = _tumIslemler.Sum(x => x.TutarTL);
        TxtTotalKesinti.Text = $"{toplam:N2} ₺";

        decimal buAy = _tumIslemler
            .Where(x => x.IslemTarihi.Month == DateTime.Now.Month && x.IslemTarihi.Year == DateTime.Now.Year)
            .Sum(x => x.TutarTL);
        TxtBuAyKesinti.Text = $"{buAy:N2} ₺";

        TxtAdet.Text = _tumIslemler.Count.ToString();
    }

    private void FiltreUygula()
    {
        var filtreli = _tumIslemler.AsEnumerable();

        if (CmbAyFiltre.SelectedIndex > 0 && CmbAyFiltre.SelectedItem is string seciliAy)
        {
            var dt = DateTime.Parse(seciliAy);
            filtreli = filtreli.Where(x => x.IslemTarihi.Month == dt.Month && x.IslemTarihi.Year == dt.Year);
        }

        string arama = TxtArama.Text?.ToLowerInvariant() ?? "";
        if (!string.IsNullOrWhiteSpace(arama))
        {
            filtreli = filtreli.Where(x => 
                (x.Aciklama?.ToLowerInvariant().Contains(arama) == true) ||
                (x.Kasa?.Ad?.ToLowerInvariant().Contains(arama) == true)
            );
        }

        IslemlerGrid.ItemsSource = filtreli.ToList();
    }

    private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
    {
        FiltreUygula();
    }

    private void CmbAyFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) FiltreUygula();
    }

    private void Kapat_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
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
}
