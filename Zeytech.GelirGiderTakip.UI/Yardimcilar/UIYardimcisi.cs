using System;
using System.Linq;
using System.Windows;
using MaterialDesignThemes.Wpf;

namespace Zeytech.GelirGiderTakip.UI.Yardimcilar
{
    public static class UIYardimcisi
    {
        // Global Snackbar Mesaj Kuyruğu
        public static SnackbarMessageQueue GlobalMessageQueue { get; } = new SnackbarMessageQueue(TimeSpan.FromSeconds(3));

        /// <summary>
        /// Alt kısımdan çıkan zarif yeşil başarılı bildirimini gösterir
        /// </summary>
        public static void BasariGoster(string mesaj)
        {
            GlobalMessageQueue.Enqueue($"✅ {mesaj}");
        }

        /// <summary>
        /// Alt kısımdan çıkan zarif mavi bilgi bildirimini gösterir
        /// </summary>
        public static void BilgiGoster(string mesaj)
        {
            GlobalMessageQueue.Enqueue($"ℹ️ {mesaj}");
        }

        /// <summary>
        /// Alt kısımdan çıkan zarif sarı uyarı bildirimini gösterir
        /// </summary>
        public static void UyariGoster(string mesaj)
        {
            GlobalMessageQueue.Enqueue($"⚠️ {mesaj}");
        }

        /// <summary>
        /// Kullanıcıya klasik hata penceresi (MessageBox) gösterir. Kritik hatalar için idealdir.
        /// </summary>
        public static void HataGoster(string mesaj, string baslik = "Hata")
        {
            // Eğer aktif pencere yoksa varsayılan olarak null geçilir
            Window aktifPencere = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive) 
                                  ?? Application.Current.MainWindow;

            Gorunumler.ModernMesajKutusu.Show(aktifPencere, mesaj, baslik, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        /// <summary>
        /// Kullanıcıdan Evet/Hayır türünde onay alır.
        /// </summary>
        public static bool SoruSor(string mesaj, string baslik = "Onay")
        {
            Window aktifPencere = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive) 
                                  ?? Application.Current.MainWindow;

            var sonuc = Gorunumler.ModernMesajKutusu.Show(aktifPencere, mesaj, baslik, MessageBoxButton.YesNo, MessageBoxImage.Question);
            return sonuc == MessageBoxResult.Yes;
        }

        /// <summary>
        /// Kültür ayarlarından (dil/bölge) bağımsız olarak ondalıklı sayıları güvenle parse eder.
        /// Kullanıcı nokta veya virgül kullansa bile doğru ondalık değeri döndürür.
        /// </summary>
        public static bool KulturBagimsizDecimalParse(string girdi, out decimal sonuc)
        {
            sonuc = 0;
            if (string.IsNullOrWhiteSpace(girdi)) return false;

            girdi = girdi.Trim().Replace(" ", "");

            // Hem nokta hem virgül içeriyorsa (örn: 1.234,56 veya 1,234.56)
            if (girdi.Contains(".") && girdi.Contains(","))
            {
                int sonNokta = girdi.LastIndexOf('.');
                int sonVirgul = girdi.LastIndexOf(',');

                if (sonNokta > sonVirgul)
                {
                    // Nokta ondalık ayracıdır (Amerikan stili: 1,234.56)
                    girdi = girdi.Replace(",", "");
                }
                else
                {
                    // Virgül ondalık ayracıdır (Türkçe stili: 1.234,56)
                    girdi = girdi.Replace(".", "").Replace(",", ".");
                }
            }
            else if (girdi.Contains(","))
            {
                // Sadece virgül varsa ondalık ayracı virgüldür (10,50 -> 10.50)
                girdi = girdi.Replace(",", ".");
            }
            // Sadece nokta varsa ondalık ayracı noktadır, dokunma (10.50 -> 10.50)

            return decimal.TryParse(girdi, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out sonuc);
        }
    }
}
