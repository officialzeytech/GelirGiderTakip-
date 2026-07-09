using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class KasaSecimPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    public int? SecilenKasaId { get; private set; } = null;

    public KasaSecimPenceresi(int kullaniciId, int varsayilanKasaId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        VerileriYukle(varsayilanKasaId);
    }

    private void VerileriYukle(int varsayilanKasaId)
    {
        try
        {
            var kasalar = _dbContext.Kasalar
                .Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId)
                .ToList();

            KasaComboBox.ItemsSource = kasalar;

            if (kasalar.Any())
            {
                var varsayilanKasa = kasalar.FirstOrDefault(k => k.Id == varsayilanKasaId);
                if (varsayilanKasa != null)
                {
                    KasaComboBox.SelectedValue = varsayilanKasaId;
                }
                else
                {
                    KasaComboBox.SelectedIndex = 0;
                }
            }
        }
        catch (Exception ex)
        {
            Zeytech.GelirGiderTakip.UI.Yardimcilar.UIYardimcisi.HataGoster("Kasalar yüklenirken hata: " + ex.Message);
        }
    }

    public static int? KasaSec(Window owner, int kullaniciId, int varsayilanKasaId)
    {
        var pencere = new KasaSecimPenceresi(kullaniciId, varsayilanKasaId);
        pencere.Owner = owner;
        var result = pencere.ShowDialog();
        if (result == true)
        {
            return pencere.SecilenKasaId;
        }
        return null;
    }

    private void OnaylaButonu_Click(object sender, RoutedEventArgs e)
    {
        if (KasaComboBox.SelectedValue == null)
        {
            Zeytech.GelirGiderTakip.UI.Yardimcilar.UIYardimcisi.UyariGoster("Lütfen ödemenin yapılacağı kasayı seçin.");
            return;
        }

        SecilenKasaId = (int)KasaComboBox.SelectedValue;
        this.DialogResult = true;
        Close();
    }

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        this.DialogResult = false;
        Close();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            this.DialogResult = false;
            this.Close();
        }
        else if (e.Key == Key.Enter)
        {
            OnaylaButonu_Click(sender, e);
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try { this.DragMove(); } catch { }
        }
    }
}
