using System;
using System.Linq;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class KayitPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;

    /// <summary>Başarılı kayıt sonrası yeni kullanıcının adı. Giriş penceresini doldurmak için kullanılır.</summary>
    public string YeniKullaniciAdi { get; private set; } = "";

    public KayitPenceresi()
    {
        InitializeComponent();
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();
    }

    private void KaydetButonu_Click(object sender, RoutedEventArgs e)
    {
        var kullaniciAdi = KullaniciAdiTextBox.Text.Trim();
        var tamAd = TamAdTextBox.Text.Trim();
        var eposta = EpostaTextBox.Text.Trim();
        var sifre = SifrePasswordBox.Password;
        var sifreTekrar = SifreTekrarPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(kullaniciAdi))
        {
            UIYardimcisi.UyariGoster("Kullanıcı adı boş olamaz.");
            return;
        }

        if (kullaniciAdi.Length < 3)
        {
            UIYardimcisi.UyariGoster("Kullanıcı adı en az 3 karakter olmalıdır.");
            return;
        }

        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 6)
        {
            UIYardimcisi.UyariGoster("Şifre en az 6 karakter olmalıdır.");
            return;
        }

        if (sifre != sifreTekrar)
        {
            UIYardimcisi.UyariGoster("Şifreler eşleşmiyor.");
            return;
        }

        try
        {
            if (_dbContext.Kullanicilar.Any(k => k.KullaniciAdi == kullaniciAdi))
            {
                UIYardimcisi.UyariGoster("Bu kullanıcı adı zaten kullanılıyor.");
                return;
            }

            var yeniKullanici = new Kullanici
            {
                KullaniciAdi = kullaniciAdi,
                TamAd = string.IsNullOrWhiteSpace(tamAd) ? kullaniciAdi : tamAd,
                Eposta = eposta,
                SifreHash = SifrelemeYardimcisi.HashSifre(sifre),
                Rol = "Kullanici",
                Aktifmi = true,
                OlusturmaTarihi = DateTime.Now
            };

            _dbContext.Kullanicilar.Add(yeniKullanici);
            _dbContext.SaveChanges();

            // Yeni kullanıcı için varsayılan kategoriler seed et
            YeniKullaniciKategorileriniSeed(yeniKullanici.Id);

            // Yeni kullanıcı için varsayılan kasa oluştur
            var varsayilanKasa = new Kasa
            {
                Ad = "Nakit Cüzdan",
                Turu = "Nakit / Cüzdan",
                OlusturanId = yeniKullanici.Id,
                OlusturmaTarihi = DateTime.Now,
                Aktifmi = true
            };
            _dbContext.Kasalar.Add(varsayilanKasa);
            _dbContext.SaveChanges();

            YeniKullaniciAdi = kullaniciAdi;
            var adGosterim = string.IsNullOrWhiteSpace(tamAd) ? kullaniciAdi : tamAd;
            UIYardimcisi.BasariGoster($"Hesap başarıyla oluşturuldu! Hoş geldiniz, {adGosterim}!");
            this.Close();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Kayıt sırasında hata: {ex.Message}");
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

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }
}
