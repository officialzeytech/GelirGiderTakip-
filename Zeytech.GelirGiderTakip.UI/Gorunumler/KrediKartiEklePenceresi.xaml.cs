using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.UI.Servisler;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler
{
    public partial class KrediKartiEklePenceresi : Window
    {
        private readonly BinServisi _binServisi;
        private readonly FinansDbBaglami _dbContext;
        private readonly int _kullaniciId;
        public bool KasaEklendi { get; private set; } = false;

        private string _bulunanBanka = "";
        private string _bulunanKartTuru = "";

        public KrediKartiEklePenceresi(int kullaniciId)
        {
            InitializeComponent();
            _kullaniciId = kullaniciId;
            
            var serviceProvider = ((App)Application.Current).ServiceProvider!;
            _binServisi = serviceProvider.GetRequiredService<BinServisi>();
            _dbContext = serviceProvider.GetRequiredService<FinansDbBaglami>();
        }

        private void IptalButonu_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        private async void SorgulaButonu_Click(object sender, RoutedEventArgs e)
        {
            if (BinTextBox.Text.Length < 6)
            {
                UIYardimcisi.HataGoster("Lütfen en az 6 haneli BIN numarasını giriniz.", "Uyarı");
                return;
            }

            YukleniyorBar.Visibility = Visibility.Visible;
            SorgulaButon.IsEnabled = false;
            SonucPanel.Visibility = Visibility.Collapsed;
            KaydetButon.IsEnabled = false;

            var sonuc = await _binServisi.SorgulaAsync(BinTextBox.Text);

            YukleniyorBar.Visibility = Visibility.Collapsed;
            SorgulaButon.IsEnabled = true;

            if (sonuc != null)
            {
                _bulunanBanka = sonuc.BankaAdi;
                _bulunanKartTuru = sonuc.Sema + " " + sonuc.Tur; // Örn: Visa Kredi Kartı

                BankaAdiText.Text = $"Banka: {sonuc.BankaAdi}";
                KartTuruText.Text = $"Tür: {sonuc.Sema} ({sonuc.Tur})";

                TxtPreviewBanka.Text = sonuc.BankaAdi.ToUpper();
                TxtPreviewKartTuru.Text = sonuc.Tur;
                TxtPreviewSema.Text = sonuc.Sema.ToUpper();
                
                SonucPanel.Visibility = Visibility.Visible;
                KaydetButon.IsEnabled = true;
            }
            else
            {
                UIYardimcisi.HataGoster("Kart bilgisi bulunamadı veya ağ hatası oluştu.", "Bulunamadı");
            }
        }

        private void KaydetButonu_Click(object sender, RoutedEventArgs e)
        {
            string bin = BinTextBox.Text.Trim();
            string son4 = Son4HaneTextBox.Text.Trim();

            if (bin.Length < 6)
            {
                UIYardimcisi.HataGoster("Lütfen en az 6 haneli BIN numarasını giriniz.", "Uyarı");
                return;
            }
            if (son4.Length != 4)
            {
                UIYardimcisi.HataGoster("Lütfen kartın son 4 hanesini giriniz.", "Uyarı");
                return;
            }

            string ilk4 = bin.Substring(0, 4);
            string maskeliNo = $"{ilk4}-####-####-{son4}";
            string kasaAdi = $"{_bulunanBanka} {_bulunanKartTuru} ({maskeliNo})";

            // Aynı isimde kasa var mı?
            if (_dbContext.Kasalar.Any(k => k.Ad == kasaAdi && k.Aktifmi))
            {
                UIYardimcisi.HataGoster("Bu isimde bir kasa zaten mevcut.", "Uyarı");
                return;
            }

            try
            {
                var yeniKasa = new Kasa
                {
                    Ad = kasaAdi,
                    Turu = "Kredi Kartı",
                    Aciklama = $"Kart No: {maskeliNo}, BIN: {bin}",
                    OlusturmaTarihi = DateTime.Now,
                    Aktifmi = true,
                    OlusturanId = _kullaniciId
                };

                _dbContext.Kasalar.Add(yeniKasa);
                _dbContext.SaveChanges();

                KasaEklendi = true;
                UIYardimcisi.BasariGoster($"{kasaAdi} başarıyla eklendi.");
                this.Close();
            }
            catch (Exception ex)
            {
                UIYardimcisi.HataGoster($"Kasa eklenirken hata: {ex.Message}");
            }
        }

        private void BinTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateCardPreview();
        }

        private void Son4HaneTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateCardPreview();
        }

        private void UpdateCardPreview()
        {
            if (TxtPreviewKartNo == null) return;

            string bin = BinTextBox.Text.Trim();
            string son4 = Son4HaneTextBox.Text.Trim();

            string ilk4 = "####";
            if (bin.Length >= 4)
            {
                ilk4 = bin.Substring(0, 4);
            }
            else if (bin.Length > 0)
            {
                ilk4 = bin.PadRight(4, '#');
            }

            string son4Formatted = "####";
            if (son4.Length >= 4)
            {
                son4Formatted = son4;
            }
            else if (son4.Length > 0)
            {
                son4Formatted = son4.PadRight(4, '#');
            }

            TxtPreviewKartNo.Text = $"{ilk4}-####-####-{son4Formatted}";
        }

        private void SayisalGirisKontrolu(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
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

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                this.Close();
            }
        }
    }
}
