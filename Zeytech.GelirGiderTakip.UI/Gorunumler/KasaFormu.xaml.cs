using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class KasaFormu : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly int? _kasaId;
    private readonly string? _varsayilanTur;
    private Kasa? _duzenlenecekKasa;

    public bool IslemBasarili { get; private set; } = false;

    public KasaFormu(int kullaniciId, int? kasaId = null, string? varsayilanTur = null)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _kasaId = kasaId;
        _varsayilanTur = varsayilanTur;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        VerileriYukle();
    }

    private void VerileriYukle()
    {
        try
        {
            if (_kasaId.HasValue)
            {
                _duzenlenecekKasa = _dbContext.Kasalar.FirstOrDefault(k => k.Id == _kasaId.Value && k.Aktifmi);
                if (_duzenlenecekKasa == null)
                {
                    UIYardimcisi.HataGoster("Düzenlenecek kasa bulunamadı.");
                    Close();
                    return;
                }

                this.Title = "Kasayı Düzenle";
                BaslikText.Text = "Kasayı Düzenle";
                BaslikIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.Pencil;
                KaydetButon.Content = "GÜNCELLE";

                KasaAdiTextBox.Text = _duzenlenecekKasa.Ad;
                KasaAciklamaTextBox.Text = _duzenlenecekKasa.Aciklama;

                // ComboBox'tan seç
                foreach (ComboBoxItem item in KasaTuruComboBox.Items)
                {
                    if (item.Content.ToString() == _duzenlenecekKasa.Turu)
                    {
                        KasaTuruComboBox.SelectedItem = item;
                        break;
                    }
                }
            }
            else
            {
                this.Title = "Yeni Kasa Ekle";
                BaslikText.Text = "Yeni Kasa Ekle";
                BaslikIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.Plus;
                KaydetButon.Content = "KAYDET";

                if (!string.IsNullOrEmpty(_varsayilanTur))
                {
                    foreach (ComboBoxItem item in KasaTuruComboBox.Items)
                    {
                        if (item.Content.ToString() == _varsayilanTur)
                        {
                            KasaTuruComboBox.SelectedItem = item;
                            break;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veri yüklenirken hata oluştu: {ex.Message}");
        }
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        var ad = KasaAdiTextBox.Text.Trim();
        if (string.IsNullOrEmpty(ad))
        {
            UIYardimcisi.UyariGoster("Lütfen bir kasa adı giriniz.");
            return;
        }

        var turComboBoxItem = KasaTuruComboBox.SelectedItem as ComboBoxItem;
        string turu = turComboBoxItem?.Content.ToString() ?? "Vadesiz Banka Hesabı";
        string aciklama = KasaAciklamaTextBox.Text.Trim();



        try
        {
            if (_kasaId.HasValue && _duzenlenecekKasa != null)
            {
                // Düzenleme
                if (_duzenlenecekKasa.Ad != ad && _dbContext.Kasalar.Any(k => k.Ad == ad && k.Aktifmi && k.OlusturanId == _kullaniciId))
                {
                    UIYardimcisi.UyariGoster("Bu isimde başka bir kasa zaten var.");
                    return;
                }

                _duzenlenecekKasa.Ad = ad;
                _duzenlenecekKasa.Turu = turu;
                _duzenlenecekKasa.Aciklama = aciklama;
                _dbContext.SaveChanges();
                AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Kasa Düzenleme", $"'{ad}' kasası güncellendi.");

                UIYardimcisi.BasariGoster("Kasa başarıyla güncellendi.");
                IslemBasarili = true;
                Close();
            }
            else
            {
                // Ekleme
                if (_dbContext.Kasalar.Any(k => k.Ad == ad && k.Aktifmi && k.OlusturanId == _kullaniciId))
                {
                    UIYardimcisi.UyariGoster("Bu isimde bir kasa zaten var.");
                    return;
                }

                var yeniKasa = new Kasa
                {
                    Ad = ad,
                    Turu = turu,
                    Aciklama = aciklama,
                    OlusturmaTarihi = DateTime.Now,
                    Aktifmi = true,
                    OlusturanId = _kullaniciId
                };

                _dbContext.Kasalar.Add(yeniKasa);
                _dbContext.SaveChanges();
                AktiviteLogYardimcisi.LogEkle(_dbContext, _kullaniciId, "Kasa Ekleme", $"'{ad}' kasası eklendi.");

                UIYardimcisi.BasariGoster("Kasa başarıyla eklendi.");
                IslemBasarili = true;
                Close();
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Kasa kaydedilirken hata oluştu: {ex.Message}");
        }
    }

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            this.Close();
        }
    }

    private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left && e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
        {
            try { this.DragMove(); } catch { }
        }
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}
