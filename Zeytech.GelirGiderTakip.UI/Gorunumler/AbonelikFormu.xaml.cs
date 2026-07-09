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

public partial class AbonelikFormu : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly Action? _yenilemeCallback;
    private readonly Abonelik? _duzenlenecekAbonelik;

    public AbonelikFormu(int kullaniciId, Action? yenilemeCallback = null, Abonelik? duzenlenecekAbonelik = null)
    {
        InitializeComponent();
        
        _kullaniciId = kullaniciId;
        _yenilemeCallback = yenilemeCallback;
        _duzenlenecekAbonelik = duzenlenecekAbonelik;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
        
        if (_duzenlenecekAbonelik == null)
        {
            SonrakiOdemeDatePicker.SelectedDate = DateTime.Now;
        }
        else
        {
            this.Title = "Abonelik Düzenle";
            BaslikTextBlock.Text = "Abonelik Düzenle";
        }
        
        VerileriYukle();
    }

    private void VerileriYukle()
    {
        try
        {
            var sablonlar = new[] { "Netflix", "Spotify", "YouTube Premium", "Disney+", "Amazon Prime", "iCloud", "Microsoft 365", "Ev Kirası", "İnternet Faturası", "Elektrik Faturası", "Su Faturası", "Doğalgaz Faturası", "Aidat", "Cep Telefonu", "GAİN", "Exxen", "TOD (beIN)", "S Sport Plus", "BluTV", "ChatGPT Plus", "Storytel", "Duolingo", "Canva", "Adobe Creative Cloud", "GitHub Copilot", "PlayStation Plus", "Xbox Game Pass" };
            AdComboBox.ItemsSource = sablonlar;

            ParaBirimiComboBox.ItemsSource = _dbContext.ParaBirimleri.Where(p => p.Aktifmi).ToList();
            KasaComboBox.ItemsSource = _dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToList();
            var adminId = _dbContext.Kullanicilar.Any() ? _dbContext.Kullanicilar.Min(u => u.Id) : 1;
            KategoriComboBox.ItemsSource = _dbContext.Kategoriler.Where(k => k.Tur == "Gider" && k.Aktifmi && (k.OlusturanId == _kullaniciId || k.OlusturanId == adminId)).ToList();

            if (_duzenlenecekAbonelik != null)
            {
                AdComboBox.Text = _duzenlenecekAbonelik.Ad;
                ParaBirimiComboBox.SelectedValue = _duzenlenecekAbonelik.ParaBirimiId;
                TutarTextBox.Text = _duzenlenecekAbonelik.Tutar.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace(".", ",");
                KategoriComboBox.SelectedValue = _duzenlenecekAbonelik.KategoriId;
                KasaComboBox.SelectedValue = _duzenlenecekAbonelik.KasaId;
                SonrakiOdemeDatePicker.SelectedDate = _duzenlenecekAbonelik.SonrakiOdemeTarihi;
                AktifmiCheckBox.IsChecked = _duzenlenecekAbonelik.Aktifmi;

                foreach (ComboBoxItem item in PeriyotComboBox.Items)
                {
                    if (item.Tag.ToString() == _duzenlenecekAbonelik.PeriyotGun.ToString())
                    {
                        PeriyotComboBox.SelectedItem = item;
                        break;
                    }
                }
            }
            else
            {
                ParaBirimiComboBox.SelectedIndex = 0;
                if (KasaComboBox.Items.Count > 0) KasaComboBox.SelectedIndex = 0;
                if (KategoriComboBox.Items.Count > 0) KategoriComboBox.SelectedIndex = 0;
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

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        HataMesajiTextBlock.Visibility = Visibility.Collapsed;

        try
        {
            if (string.IsNullOrWhiteSpace(AdComboBox.Text))
            {
                HataGoster("Lütfen abonelik adını girin!");
                return;
            }

            if (ParaBirimiComboBox.SelectedValue == null || KategoriComboBox.SelectedValue == null || KasaComboBox.SelectedValue == null)
            {
                HataGoster("Lütfen seçimleri (Para Birimi, Kategori, Kasa) eksiksiz yapın!");
                return;
            }

            if (string.IsNullOrWhiteSpace(TutarTextBox.Text) || 
                !UIYardimcisi.KulturBagimsizDecimalParse(TutarTextBox.Text, out decimal tutar) || 
                tutar <= 0)
            {
                HataGoster("Geçerli bir tutar girin!");
                return;
            }

            if (SonrakiOdemeDatePicker.SelectedDate == null)
            {
                HataGoster("Lütfen ödeme tarihini seçin!");
                return;
            }



            var abonelik = _duzenlenecekAbonelik ?? new Abonelik();
            
            abonelik.Ad = AdComboBox.Text.Trim();
            abonelik.Tutar = tutar;
            abonelik.ParaBirimiId = (int)ParaBirimiComboBox.SelectedValue;
            abonelik.KategoriId = (int)KategoriComboBox.SelectedValue;
            abonelik.KasaId = (int)KasaComboBox.SelectedValue;
            abonelik.SonrakiOdemeTarihi = SonrakiOdemeDatePicker.SelectedDate.Value;
            abonelik.Aktifmi = AktifmiCheckBox.IsChecked ?? true;
            
            int periyot = 30;
            if (PeriyotComboBox.SelectedItem is ComboBoxItem seciliPeriyot && seciliPeriyot.Tag != null)
            {
                int.TryParse(seciliPeriyot.Tag.ToString(), out periyot);
            }
            abonelik.PeriyotGun = periyot;

            if (_duzenlenecekAbonelik == null)
            {
                abonelik.OlusturanId = _kullaniciId;
                abonelik.OlusturmaTarihi = DateTime.Now;
                _dbContext.Abonelikler.Add(abonelik);
            }
            else
            {
                var trackedEntity = _dbContext.ChangeTracker.Entries<Abonelik>().FirstOrDefault(e => e.Entity.Id == abonelik.Id);
                if (trackedEntity != null && trackedEntity.Entity != abonelik)
                {
                    trackedEntity.State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                }
                _dbContext.Abonelikler.Update(abonelik);
            }
            
            _dbContext.SaveChanges();
            
            string logTipi = _duzenlenecekAbonelik == null ? "Abonelik Ekleme" : "Abonelik Güncelleme";
            AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, logTipi, $"'{abonelik.Ad}' aboneliği (Tutar: {tutar:N2}) işlemi yapıldı.");
            
            UIYardimcisi.BasariGoster("Abonelik başarıyla kaydedildi!");
            
            _yenilemeCallback?.Invoke();
            this.DialogResult = true;
            this.Close();
        }
        catch (Exception ex)
        {
            HataGoster($"Kaydedilirken hata: {ex.Message}");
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

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            this.Close();
        }
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}
