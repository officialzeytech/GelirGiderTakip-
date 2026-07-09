using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class WidgetPaneliPenceresi : Window
{
    private readonly int _kullaniciId;
    
    private string ConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
        "Zeytech.GelirGiderTakip", $"widgets_{_kullaniciId}.cfg");

    public WidgetPaneliPenceresi(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        Loaded += (s, e) => WidgetlariYukle();
    }

    private void WidgetlariYukle()
    {
        WidgetContainer.Children.Clear();
        
        bool gosterAbonelik = true;
        bool gosterHedefler = true;
        bool gosterSonIslemler = true;
        bool gosterButce = true;

        if (File.Exists(ConfigPath))
        {
            try
            {
                var ayarlar = File.ReadAllText(ConfigPath).Split(',');
                if (ayarlar.Length >= 4)
                {
                    gosterAbonelik = bool.Parse(ayarlar[0]);
                    gosterHedefler = bool.Parse(ayarlar[1]);
                    gosterSonIslemler = bool.Parse(ayarlar[2]);
                    gosterButce = bool.Parse(ayarlar[3]);
                }
            }
            catch { }
        }

        if (gosterSonIslemler) WidgetContainer.Children.Add(new SonIslemlerWidget(_kullaniciId) { Width = 330, Height = 330 });
        if (gosterHedefler) WidgetContainer.Children.Add(new HedeflerWidget(_kullaniciId) { Width = 330, Height = 330 });
        if (gosterAbonelik) WidgetContainer.Children.Add(new AboneliklerWidget(_kullaniciId) { Width = 330, Height = 330 });
        if (gosterButce) WidgetContainer.Children.Add(new ButceDurumWidget(_kullaniciId) { Width = 330, Height = 330 });

        if (WidgetContainer.Children.Count == 0)
        {
            BosPanelMesaji.Visibility = Visibility.Visible;
            WidgetContainer.Visibility = Visibility.Collapsed;
        }
        else
        {
            BosPanelMesaji.Visibility = Visibility.Collapsed;
            WidgetContainer.Visibility = Visibility.Visible;
        }
    }

    private void AyarlarButonu_Click(object sender, RoutedEventArgs e)
    {
        var ayarPenceresi = new WidgetAyarlariPenceresi(_kullaniciId);
        ayarPenceresi.Owner = this;
        if (ayarPenceresi.ShowDialog() == true)
        {
            WidgetlariYukle();
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            try { this.DragMove(); } catch { }
        }
    }

    private void GeriButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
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
