using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class SifreOnayPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    public bool SifreDogrulandi { get; private set; } = false;

    public SifreOnayPenceresi(int kullaniciId, string eylemAdi)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
        _dbContext = ((App)Application.Current).ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        EylemBaslikText.Text = eylemAdi;
        AciklamaText.Text = $"\"{eylemAdi}\" işlemini onaylamak için lütfen şifrenizi girin:";
        OnaySifreBox.Focus();
    }

    public static bool SifreOnayiAl(Window owner, int kullaniciId, string eylemAdi)
    {
        var pencere = new SifreOnayPenceresi(kullaniciId, eylemAdi);
        pencere.Owner = owner;
        pencere.ShowDialog();
        return pencere.SifreDogrulandi;
    }

    private void DogrulaButonu_Click(object sender, RoutedEventArgs e)
    {
        SifreyiKontrolEt();
    }

    private void OnaySifreBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            SifreyiKontrolEt();
        }
    }

    private void SifreyiKontrolEt()
    {
        var girilenSifre = OnaySifreBox.Password;
        if (string.IsNullOrEmpty(girilenSifre))
        {
            Zeytech.GelirGiderTakip.UI.Yardimcilar.UIYardimcisi.UyariGoster("Lütfen şifrenizi girin.");
            return;
        }

        try
        {
            var kullanici = _dbContext.Kullanicilar.Find(_kullaniciId);
            if (kullanici == null)
            {
                Zeytech.GelirGiderTakip.UI.Yardimcilar.UIYardimcisi.HataGoster("Kullanıcı bulunamadı.");
                this.DialogResult = false;
                Close();
                return;
            }

            bool isCorrect = SifrelemeYardimcisi.SifreDogrula(girilenSifre, kullanici.SifreHash);
            if (!isCorrect && kullanici.SifreHash == girilenSifre)
            {
                isCorrect = true;
                try
                {
                    kullanici.SifreHash = SifrelemeYardimcisi.HashSifre(girilenSifre);
                    _dbContext.SaveChanges();
                }
                catch { }
            }

            if (isCorrect)
            {
                SifreDogrulandi = true;
                this.DialogResult = true;
                Close();
            }
            else
            {
                Zeytech.GelirGiderTakip.UI.Yardimcilar.UIYardimcisi.HataGoster("Hatalı şifre! Lütfen tekrar deneyin.", "Hatalı Şifre");
                OnaySifreBox.Clear();
                OnaySifreBox.Focus();
            }
        }
        catch (Exception ex)
        {
            Zeytech.GelirGiderTakip.UI.Yardimcilar.UIYardimcisi.HataGoster($"Doğrulama sırasında hata oluştu: {ex.Message}");
        }
    }

    private void IptalButonu_Click(object sender, RoutedEventArgs e)
    {
        this.DialogResult = false;
        Close();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            this.DialogResult = false;
            this.Close();
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            this.DragMove();
        }
    }
}
