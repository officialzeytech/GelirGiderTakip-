using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class KullaniciYonetimFormu : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly int _islemYapanKullaniciId;
    private Kullanici? _kullanici;

    public KullaniciYonetimFormu(int duzenlenecekKullaniciId, int islemYapanKullaniciId = 1)
    {
        InitializeComponent();
        _kullaniciId = duzenlenecekKullaniciId;
        _islemYapanKullaniciId = islemYapanKullaniciId;

        var app = (App)Application.Current;
        _dbContext = app.ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        Loaded += KullaniciYonetimFormu_Loaded;
    }

    private void KullaniciYonetimFormu_Loaded(object sender, RoutedEventArgs e)
    {
        if (_kullaniciId > 0)
        {
            BaslikText.Text = "Kullanıcı Düzenle";
            _kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);

            if (_kullanici != null)
            {
                TxtKullaniciAdi.Text = _kullanici.KullaniciAdi;
                TxtKullaniciAdi.IsReadOnly = true; // Kullanıcı adı değiştirilemez
                TxtTamAd.Text = _kullanici.TamAd;
                TxtEposta.Text = _kullanici.Eposta;
                ChkAktif.IsChecked = _kullanici.Aktifmi;
                ChkAktif_Click(null, null); // Trigger DurumText update
                
                // Şifre alanı boş bırakılır, girilirse güncellenir.
                TxtSifre.ToolTip = "Sıfırlamak için yeni şifre girin. Boş bırakırsanız değişmez.";

                foreach (ComboBoxItem item in CmbRol.Items)
                {
                    if (item.Content.ToString() == _kullanici.Rol)
                    {
                        CmbRol.SelectedItem = item;
                        break;
                    }
                }
            }
        }
    }

    private void Iptal_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    private void ChkAktif_Click(object sender, RoutedEventArgs e)
    {
        if (ChkAktif.IsChecked == true)
        {
            DurumText.Text = "Aktif";
            DurumText.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#10B981"));
        }
        else
        {
            DurumText.Text = "Pasif";
            DurumText.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#EF4444"));
        }
    }

    private void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(TxtKullaniciAdi.Text))
            {
                MessageBox.Show("Kullanıcı adı boş olamaz.", "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_kullaniciId == 0 && string.IsNullOrWhiteSpace(TxtSifre.Password))
            {
                MessageBox.Show("Yeni kullanıcı için şifre belirlemelisiniz.", "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_kullaniciId == 0) // Yeni Kayıt
            {
                // Aynı kullanıcı adı var mı kontrolü
                if (_dbContext.Kullanicilar.Any(k => k.KullaniciAdi == TxtKullaniciAdi.Text.Trim()))
                {
                    MessageBox.Show("Bu kullanıcı adı zaten sistemde kayıtlı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var seciliRol = ((ComboBoxItem)CmbRol.SelectedItem).Content.ToString() ?? "Kullanici";
                if (seciliRol == "Admin")
                {
                    if (_dbContext.Kullanicilar.Any(k => k.Rol == "Admin"))
                    {
                        ModernMesajKutusu.Show(this, "Sistemde zaten bir Yönetici (Admin) var. Başka bir yönetici eklenemez.", "Yetki Hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                _kullanici = new Kullanici
                {
                    KullaniciAdi = TxtKullaniciAdi.Text.Trim(),
                    SifreHash = SifrelemeYardimcisi.HashSifre(TxtSifre.Password),
                    TamAd = TxtTamAd.Text.Trim(),
                    Eposta = TxtEposta.Text.Trim(),
                    Rol = seciliRol,
                    Aktifmi = ChkAktif.IsChecked ?? true,
                    OlusturmaTarihi = DateTime.Now
                };
                _dbContext.Kullanicilar.Add(_kullanici);
            }
            else // Güncelleme
            {
                if (_kullanici == null) return;

                var guncelSeciliRol = ((ComboBoxItem)CmbRol.SelectedItem).Content.ToString() ?? "Kullanici";
                if (guncelSeciliRol == "Admin" && _kullanici.Rol != "Admin")
                {
                    if (_dbContext.Kullanicilar.Any(k => k.Rol == "Admin"))
                    {
                        ModernMesajKutusu.Show(this, "Sistemde zaten bir Yönetici (Admin) var. Başka bir yönetici eklenemez.", "Yetki Hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                _kullanici.TamAd = TxtTamAd.Text.Trim();
                _kullanici.Eposta = TxtEposta.Text.Trim();
                _kullanici.Rol = guncelSeciliRol;
                _kullanici.Aktifmi = ChkAktif.IsChecked ?? true;

                if (!string.IsNullOrWhiteSpace(TxtSifre.Password))
                {
                    _kullanici.SifreHash = SifrelemeYardimcisi.HashSifre(TxtSifre.Password);
                }
            }
            _dbContext.SaveChanges();

            if (_kullaniciId == 0 && _kullanici != null)
            {
                // Yeni kullanıcı için varsayılan kategoriler seed et
                YeniKullaniciKategorileriniSeed(_kullanici.Id);

                // Yeni kullanıcı için varsayılan kasa oluştur
                var varsayilanKasa = new Kasa
                {
                    Ad = "Nakit Cüzdan",
                    Turu = "Nakit / Cüzdan",
                    OlusturanId = _kullanici.Id,
                    OlusturmaTarihi = DateTime.Now,
                    Aktifmi = true
                };
                _dbContext.Kasalar.Add(varsayilanKasa);
                _dbContext.SaveChanges();
            }

            string logTipi = _kullaniciId == 0 ? "Kullanıcı Ekleme" : "Kullanıcı Düzenleme";
            Zeytech.GelirGiderTakip.UI.Yardimcilar.AktiviteLogYardimcisi.LogEkle(_dbContext, _islemYapanKullaniciId, logTipi, $"{_kullanici.KullaniciAdi} ({_kullanici.Rol}) işlemi yapıldı.");

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Kayıt sırasında hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void YeniKullaniciKategorileriniSeed(int kullaniciId)
    {
        var varsayilanKategoriler = new[]
        {
            ("Maaş", "Gelir", "#4CAF50"),
            ("Ek Gelir", "Gelir", "#8BC34A"),
            ("Market", "Gider", "#FF9800"),
            ("Kira", "Gider", "#F44336"),
            ("Faturalar", "Gider", "#E91E63"),
            ("Ulaşım", "Gider", "#9C27B0"),
            ("Eğlence", "Gider", "#3F51B5"),
            ("Sağlık", "Gider", "#00BCD4"),
            ("Yatırım", "Gelir", "#009688"),
            ("Eğitim", "Gider", "#795548"),
            ("Yemek", "Gider", "#FF5722"),
        };

        foreach (var (ad, tur, renk) in varsayilanKategoriler)
        {
            if (!_dbContext.Kategoriler.Any(k => k.Ad == ad && k.OlusturanId == kullaniciId))
            {
                _dbContext.Kategoriler.Add(new Kategori
                {
                    Ad = ad,
                    Tur = tur,
                    RenkKodu = renk,
                    Aktifmi = true,
                    OlusturanId = kullaniciId,
                    OlusturmaTarihi = DateTime.Now
                });
            }
        }
        _dbContext.SaveChanges();
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}
