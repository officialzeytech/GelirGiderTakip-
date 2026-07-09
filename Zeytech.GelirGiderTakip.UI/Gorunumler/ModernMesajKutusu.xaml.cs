using System;
using System.Windows;
using System.Windows.Media;
using System.Linq;
using MaterialDesignThemes.Wpf;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class ModernMesajKutusu : Window
{
    public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

    public ModernMesajKutusu()
    {
        InitializeComponent();
    }

    private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    public static MessageBoxResult Show(string mesaj, string baslik = "Bildirim", MessageBoxButton butonlar = MessageBoxButton.OK, MessageBoxImage ikon = MessageBoxImage.Information)
    {
        var activeWindow = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) 
                           ?? Application.Current.MainWindow;
        
        return Show(activeWindow, mesaj, baslik, butonlar, ikon);
    }

    public static MessageBoxResult Show(Window? owner, string mesaj, string baslik = "Bildirim", MessageBoxButton butonlar = MessageBoxButton.OK, MessageBoxImage ikon = MessageBoxImage.Information)
    {
        var dialog = new ModernMesajKutusu();
        if (owner != null && owner.IsVisible)
        {
            dialog.Owner = owner;
        }
        
        dialog.MesajText.Text = mesaj;
        dialog.BaslikText.Text = baslik;
        
        // İkon ve renk şemasını ayarla
        switch (ikon)
        {
            case MessageBoxImage.Information:
                dialog.MesajIkon.Kind = PackIconKind.InformationOutline;
                dialog.MesajIkon.Foreground = new SolidColorBrush(Color.FromRgb(37, 99, 235)); // Blue
                dialog.BaslikIkon.Kind = PackIconKind.InformationOutline;
                dialog.BaslikIkon.Foreground = dialog.MesajIkon.Foreground;
                break;
            case MessageBoxImage.Warning:
                dialog.MesajIkon.Kind = PackIconKind.AlertOutline;
                dialog.MesajIkon.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11)); // Amber
                dialog.BaslikIkon.Kind = PackIconKind.AlertOutline;
                dialog.BaslikIkon.Foreground = dialog.MesajIkon.Foreground;
                break;
            case MessageBoxImage.Error:
                dialog.MesajIkon.Kind = PackIconKind.CloseCircleOutline;
                dialog.MesajIkon.Foreground = new SolidColorBrush(Color.FromRgb(220, 38, 38)); // Red
                dialog.BaslikIkon.Kind = PackIconKind.CloseCircleOutline;
                dialog.BaslikIkon.Foreground = dialog.MesajIkon.Foreground;
                break;
            case MessageBoxImage.Question:
                dialog.MesajIkon.Kind = PackIconKind.HelpCircleOutline;
                dialog.MesajIkon.Foreground = new SolidColorBrush(Color.FromRgb(124, 58, 237)); // Purple
                dialog.BaslikIkon.Kind = PackIconKind.HelpCircleOutline;
                dialog.BaslikIkon.Foreground = dialog.MesajIkon.Foreground;
                break;
            default:
                dialog.MesajIkon.Kind = PackIconKind.BellOutline;
                dialog.MesajIkon.Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)); // Slate
                dialog.BaslikIkon.Kind = PackIconKind.BellOutline;
                dialog.BaslikIkon.Foreground = dialog.MesajIkon.Foreground;
                break;
        }

        // Buton konfigürasyonunu ayarla
        if (butonlar == MessageBoxButton.OK)
        {
            dialog.IptalButonu.Visibility = Visibility.Collapsed;
            dialog.HayirButonu.Visibility = Visibility.Collapsed;
            dialog.TamamEvetButonu.Content = "TAMAM";
            dialog.TamamEvetButonu.Background = dialog.MesajIkon.Foreground;
            dialog.TamamEvetButonu.BorderBrush = dialog.MesajIkon.Foreground;
        }
        else if (butonlar == MessageBoxButton.YesNo)
        {
            dialog.IptalButonu.Visibility = Visibility.Collapsed;
            dialog.HayirButonu.Visibility = Visibility.Visible;
            dialog.HayirButonu.Content = "HAYIR";
            dialog.TamamEvetButonu.Content = "EVET";
            dialog.TamamEvetButonu.Background = dialog.MesajIkon.Foreground;
            dialog.TamamEvetButonu.BorderBrush = dialog.MesajIkon.Foreground;
        }
        else if (butonlar == MessageBoxButton.OKCancel)
        {
            dialog.IptalButonu.Visibility = Visibility.Visible;
            dialog.IptalButonu.Content = "İPTAL";
            dialog.HayirButonu.Visibility = Visibility.Collapsed;
            dialog.TamamEvetButonu.Content = "TAMAM";
            dialog.TamamEvetButonu.Background = dialog.MesajIkon.Foreground;
            dialog.TamamEvetButonu.BorderBrush = dialog.MesajIkon.Foreground;
        }
        else if (butonlar == MessageBoxButton.YesNoCancel)
        {
            dialog.IptalButonu.Visibility = Visibility.Visible;
            dialog.IptalButonu.Content = "İPTAL";
            dialog.HayirButonu.Visibility = Visibility.Visible;
            dialog.HayirButonu.Content = "HAYIR";
            dialog.TamamEvetButonu.Content = "EVET";
            dialog.TamamEvetButonu.Background = dialog.MesajIkon.Foreground;
            dialog.TamamEvetButonu.BorderBrush = dialog.MesajIkon.Foreground;
        }

        dialog.ShowDialog();
        return dialog.Result;
    }

    private void Kapat_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.Cancel;
        Close();
    }

    private void Iptal_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.Cancel;
        Close();
    }

    private void Hayir_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.No;
        Close();
    }

    private void TamamEvet_Click(object sender, RoutedEventArgs e)
    {
        if (HayirButonu.Visibility == Visibility.Visible)
        {
            Result = MessageBoxResult.Yes;
        }
        else
        {
            Result = MessageBoxResult.OK;
        }
        Close();
    }
}

