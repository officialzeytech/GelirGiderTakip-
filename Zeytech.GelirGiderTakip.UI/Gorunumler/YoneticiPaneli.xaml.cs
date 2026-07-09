using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;
using Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class YoneticiPaneli : UserControl
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _adminKullaniciId;
    
    private List<Kullanici> _tumKullanicilar = new();
    private List<AktiviteLog> _tumLoglar = new();

    public YoneticiPaneli(int kullaniciId)
    {
        InitializeComponent();
        _adminKullaniciId = kullaniciId;

        // DB Context'i al
        var app = (App)Application.Current;
        _dbContext = app.ServiceProvider!.GetRequiredService<FinansDbBaglami>();

        Loaded += async (s, e) => await VerileriYukleAsync();
    }

    private async Task VerileriYukleAsync()
    {
        try
        {
            // Kullanıcıları asenkron yükle
            _tumKullanicilar = await _dbContext.Kullanicilar.AsNoTracking().ToListAsync();
            
            // Aktivite Loglarını asenkron yükle
            _tumLoglar = await _dbContext.AktiviteLoglari
                .Include(a => a.Kullanici)
                .AsNoTracking()
                .OrderByDescending(a => a.Tarih)
                .ToListAsync();

            // İstatistikleri güncelle
            ToplamKullaniciText.Text = _tumKullanicilar.Count.ToString();
            AktifKullaniciText.Text = _tumKullanicilar.Count(k => k.Aktifmi).ToString();
            
            var toplamIslem = await _dbContext.Islemler.CountAsync();
            SistemIslemText.Text = toplamIslem.ToString();

            // Veritabanı boyutunu hesapla
            var dbPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip",
                "Finans.db"
            );
            if (File.Exists(dbPath))
            {
                var fileInfo = new FileInfo(dbPath);
                double sizeInMb = (double)fileInfo.Length / (1024 * 1024);
                DbSizeText.Text = $"{sizeInMb:N2} MB";
            }
            else
            {
                DbSizeText.Text = "N/A";
            }

            // Filtreleri uygula ve listele
            FiltreleKullanicilar();
            FiltreleLoglar();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler yüklenirken hata oluştu: {ex.Message}");
        }
    }

    private void FiltreleKullanicilar()
    {
        if (KullanicilarDataGrid == null) return;

        var arama = TxtUserSearch.Text.Trim().ToLower();
        var sonuc = _tumKullanicilar.AsEnumerable();

        if (!string.IsNullOrEmpty(arama))
        {
            sonuc = sonuc.Where(k => 
                (k.KullaniciAdi != null && k.KullaniciAdi.ToLower().Contains(arama)) ||
                (k.TamAd != null && k.TamAd.ToLower().Contains(arama)) ||
                (k.Eposta != null && k.Eposta.ToLower().Contains(arama)) ||
                (k.Rol != null && k.Rol.ToLower().Contains(arama))
            );
        }

        KullanicilarDataGrid.ItemsSource = sonuc.ToList();
    }

    private void FiltreleLoglar()
    {
        if (AktiviteLoglariDataGrid == null) return;

        var arama = TxtLogSearch.Text.Trim().ToLower();
        var sonuc = _tumLoglar.AsEnumerable();

        // İşlem Tipi Filtresi
        if (CmbLogFilter.SelectedItem is ComboBoxItem selectedItem)
        {
            var filterText = selectedItem.Content.ToString();
            if (filterText != "Tüm İşlemler")
            {
                string mapping = filterText switch
                {
                    "Giriş İşlemleri" => "Giriş",
                    "Kullanıcı İşlemleri" => "Kullanıcı",
                    "Şifre İşlemleri" => "Şifre",
                    "Veritabanı İşlemleri" => "Veritabanı",
                    _ => string.Empty
                };

                if (!string.IsNullOrEmpty(mapping))
                {
                    sonuc = sonuc.Where(l => l.IslemTipi != null && l.IslemTipi.Contains(mapping, StringComparison.OrdinalIgnoreCase));
                }
            }
        }

        // Arama Kelimesi Filtresi
        if (!string.IsNullOrEmpty(arama))
        {
            sonuc = sonuc.Where(l => 
                (l.Detay != null && l.Detay.ToLower().Contains(arama)) ||
                (l.IslemTipi != null && l.IslemTipi.ToLower().Contains(arama)) ||
                (l.Kullanici != null && l.Kullanici.KullaniciAdi != null && l.Kullanici.KullaniciAdi.ToLower().Contains(arama))
            );
        }

        AktiviteLoglariDataGrid.ItemsSource = sonuc.ToList();
    }

    private void SearchUser_Changed(object sender, TextChangedEventArgs e)
    {
        FiltreleKullanicilar();
    }

    private void SearchLog_Changed(object sender, RoutedEventArgs e)
    {
        FiltreleLoglar();
    }

    private async void YeniKullanici_Click(object sender, RoutedEventArgs e)
    {
        var form = new KullaniciYonetimFormu(0, _adminKullaniciId); // 0 id = yeni
        form.Owner = Window.GetWindow(this);
        if (form.ShowDialog() == true)
        {
            await VerileriYukleAsync();
        }
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (KullanicilarDataGrid.SelectedItem is Kullanici seciliKullanici)
        {
            var form = new KullaniciYonetimFormu(seciliKullanici.Id, _adminKullaniciId);
            form.Owner = Window.GetWindow(this);
            if (form.ShowDialog() == true)
            {
                await VerileriYukleAsync();
            }
        }
        else
        {
            UIYardimcisi.UyariGoster("Lütfen düzenlemek için bir kullanıcı seçin.");
        }
    }

    private async void SifreSifirla_Click(object sender, RoutedEventArgs e)
    {
        if (KullanicilarDataGrid.SelectedItem is Kullanici seciliKullanici)
        {
            if (UIYardimcisi.SoruSor($"{seciliKullanici.KullaniciAdi} kullanıcısının şifresi '123456' olarak sıfırlanacaktır. Onaylıyor musunuz?", "Şifre Sıfırlama"))
            {
                try
                {
                    var userToUpdate = _dbContext.Kullanicilar.Find(seciliKullanici.Id);
                    if (userToUpdate != null)
                    {
                        userToUpdate.SifreHash = SifrelemeYardimcisi.HashSifre("123456");
                        await _dbContext.SaveChangesAsync();
                        AktiviteLogYardimcisi.LogEkle(_dbContext, _adminKullaniciId, "Şifre Sıfırlama", $"{seciliKullanici.KullaniciAdi} kullanıcısının şifresi sıfırlandı.");
                        UIYardimcisi.BasariGoster("Kullanıcı şifresi başarıyla '123456' olarak sıfırlandı.");
                        await VerileriYukleAsync();
                    }
                }
                catch (Exception ex)
                {
                    UIYardimcisi.HataGoster($"Şifre sıfırlanırken hata oluştu: {ex.Message}");
                }
            }
        }
        else
        {
            UIYardimcisi.UyariGoster("Lütfen şifresini sıfırlamak için bir kullanıcı seçin.");
        }
    }

    private async void DurumDegistir_Click(object sender, RoutedEventArgs e)
    {
        if (KullanicilarDataGrid.SelectedItem is Kullanici seciliKullanici)
        {
            if (seciliKullanici.Id == _adminKullaniciId)
            {
                UIYardimcisi.UyariGoster("Kendi hesabınızı pasife alamazsınız!");
                return;
            }

            string eylem = seciliKullanici.Aktifmi ? "pasife alınacaktır" : "aktifleştirilecektir";
            if (UIYardimcisi.SoruSor($"{seciliKullanici.KullaniciAdi} kullanıcısı {eylem}. Onaylıyor musunuz?", "Durum Değiştir"))
            {
                try
                {
                    var userToUpdate = _dbContext.Kullanicilar.Find(seciliKullanici.Id);
                    if (userToUpdate != null)
                    {
                        userToUpdate.Aktifmi = !userToUpdate.Aktifmi;
                        await _dbContext.SaveChangesAsync();
                        AktiviteLogYardimcisi.LogEkle(_dbContext, _adminKullaniciId, "Kullanıcı Durumu Değiştirme", $"{seciliKullanici.KullaniciAdi} kullanıcısı {(userToUpdate.Aktifmi ? "Aktif" : "Pasif")} yapıldı.");
                        await VerileriYukleAsync();
                    }
                }
                catch (Exception ex)
                {
                    UIYardimcisi.HataGoster($"İşlem sırasında hata oluştu: {ex.Message}");
                }
            }
        }
        else
        {
            UIYardimcisi.UyariGoster("Lütfen durumunu değiştirmek için bir kullanıcı seçin.");
        }
    }

    private async void BtnBackupDb_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "SQLite Veritabanı Dosyası (*.db)|*.db",
                FileName = $"Finans_Yedek_{DateTime.Now:yyyyMMdd_HHmmss}.db",
                Title = "Veritabanını Yedekle"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                var dbPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Zeytech.GelirGiderTakip",
                    "Finans.db"
                );

                if (File.Exists(dbPath))
                {
                    // Güvenli yedekleme: Canlı veritabanı kilitlerini aşan ve WAL verilerini birleştiren VACUUM INTO komutunu çalıştır
                    using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}"))
                    {
                        connection.Open();
                        using (var command = connection.CreateCommand())
                        {
                            command.CommandText = $"VACUUM INTO '{saveFileDialog.FileName.Replace("'", "''")}'";
                            command.ExecuteNonQuery();
                        }
                    }

                    AktiviteLogYardimcisi.LogEkle(_dbContext, _adminKullaniciId, "Veritabanı İşlemleri", $"Veritabanı yedeklemesi yapıldı: {Path.GetFileName(saveFileDialog.FileName)}");
                    UIYardimcisi.BasariGoster("Veritabanı başarıyla yedeklendi.");
                    await VerileriYukleAsync(); // Boyutu güncellemek için
                }
                else
                {
                    UIYardimcisi.HataGoster("Veritabanı dosyası bulunamadı.");
                }
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Yedekleme sırasında hata oluştu: {ex.Message}");
        }
    }

    private async void BtnResetDb_Click(object sender, RoutedEventArgs e)
    {
        bool onay = UIYardimcisi.SoruSor(
            "⚠️ DİKKAT!\n\nSistemdeki tüm işlemler, kasalar ve kategoriler kalıcı olarak SİLİNECEKTİR.\n\nBu işlem geri alınamaz! Devam etmek istiyor musunuz?", 
            "Kritik Sistem Sıfırlama");

        if (!onay) return;

        // Admin şifre doğrulaması al
        bool sifreDogrulandi = SifreOnayPenceresi.SifreOnayiAl(Window.GetWindow(this), _adminKullaniciId, "Tüm Sistem Verilerini Sıfırla");
        if (!sifreDogrulandi) return;

        try
        {
            // Önce bağımlı tabloları sil
            var tumButceler = _dbContext.Butceler.ToList();
            _dbContext.Butceler.RemoveRange(tumButceler);
            
            var tumAbonelikler = _dbContext.Abonelikler.ToList();
            _dbContext.Abonelikler.RemoveRange(tumAbonelikler);
            
            var tumHedefler = _dbContext.Hedefler.ToList();
            _dbContext.Hedefler.RemoveRange(tumHedefler);
            _dbContext.SaveChanges();

            // İşlemleri sil
            var tumIslemler = _dbContext.Islemler.ToList();
            _dbContext.Islemler.RemoveRange(tumIslemler);
            _dbContext.SaveChanges();

            // Döviz kurları
            var tumKurlar = _dbContext.DovizKurlari.ToList();
            _dbContext.DovizKurlari.RemoveRange(tumKurlar);
            _dbContext.SaveChanges();

            // Kasaları sil
            var tumKasalar = _dbContext.Kasalar.ToList();
            _dbContext.Kasalar.RemoveRange(tumKasalar);
            _dbContext.SaveChanges();

            // Kategorileri sil
            var tumKategoriler = _dbContext.Kategoriler.ToList();
            _dbContext.Kategoriler.RemoveRange(tumKategoriler);
            _dbContext.SaveChanges();

            // Default Kasaları yeniden ekle
            _dbContext.Kasalar.AddRange(
                new Kasa { Ad = "Nakit Cüzdan", Turu = "Nakit / Cüzdan", OlusturanId = _adminKullaniciId, OlusturmaTarihi = DateTime.Now, Aktifmi = true },
                new Kasa { Ad = "Banka Hesabı", Turu = "Vadesiz Banka Hesabı", OlusturanId = _adminKullaniciId, OlusturmaTarihi = DateTime.Now, Aktifmi = true },
                new Kasa { Ad = "Kredi Kartı", Turu = "Kredi Kartı", OlusturanId = _adminKullaniciId, OlusturmaTarihi = DateTime.Now, Aktifmi = true },
                new Kasa { Ad = "Altın Kasası", Turu = "Altın Hesabı", OlusturanId = _adminKullaniciId, OlusturmaTarihi = DateTime.Now, Aktifmi = true }
            );
            _dbContext.SaveChanges();

            // Default Kategorileri yeniden ekle
            _dbContext.Kategoriler.AddRange(
                new Kategori { Ad = "Maaş", Tur = "Gelir", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Ek Gelir", Tur = "Gelir", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Market", Tur = "Gider", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Kira", Tur = "Gider", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Faturalar", Tur = "Gider", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Ulaşım", Tur = "Gider", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Eğlence", Tur = "Gider", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Sağlık", Tur = "Gider", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now },
                new Kategori { Ad = "Yatırım", Tur = "Gider", OlusturanId = _adminKullaniciId, Aktifmi = true, OlusturmaTarihi = DateTime.Now }
            );
            _dbContext.SaveChanges();

            AktiviteLogYardimcisi.LogEkle(_dbContext, _adminKullaniciId, "Veritabanı İşlemleri", "Yönetici tüm sistem verilerini sıfırladı.");
            
            UIYardimcisi.BasariGoster("Tüm sistem verileri başarıyla silindi ve varsayılan değerlere sıfırlandı.");
            
            await VerileriYukleAsync();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Veriler sıfırlanırken hata oluştu:\n{ex.Message}");
        }
    }

    private void BtnExportLogs_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var logsToExport = AktiviteLoglariDataGrid.ItemsSource as List<AktiviteLog>;
            if (logsToExport == null || !logsToExport.Any())
            {
                UIYardimcisi.UyariGoster("Dışa aktarılacak günlük kaydı bulunamadı.");
                return;
            }

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Metin Belgesi (*.txt)|*.txt|CSV Dosyası (*.csv)|*.csv",
                FileName = $"Sistem_Aktiviteleri_{DateTime.Now:yyyyMMdd_HHmmss}.txt",
                Title = "Günlükleri Dışa Aktar"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                using (var writer = new StreamWriter(saveFileDialog.FileName, false, System.Text.Encoding.UTF8))
                {
                    bool isCsv = Path.GetExtension(saveFileDialog.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase);
                    
                    if (isCsv)
                    {
                        writer.WriteLine("Tarih,Kullanici,IslemTipi,Detay");
                        foreach (var log in logsToExport)
                        {
                            var kullanici = log.Kullanici?.KullaniciAdi ?? "Bilinmiyor";
                            writer.WriteLine($"\"{log.Tarih:dd.MM.yyyy HH:mm:ss}\",\"{kullanici}\",\"{log.IslemTipi}\",\"{log.Detay?.Replace("\"", "\"\"")}\"");
                        }
                    }
                    else
                    {
                        writer.WriteLine("=========================================================================");
                        writer.WriteLine($" ZEYTECH FINANCE PRO - SİSTEM GÜNLÜKLERİ ({DateTime.Now:dd.MM.yyyy HH:mm:ss})");
                        writer.WriteLine("=========================================================================");
                        writer.WriteLine();
                        
                        foreach (var log in logsToExport)
                        {
                            var kullanici = log.Kullanici?.KullaniciAdi ?? "Bilinmiyor";
                            writer.WriteLine($"[{log.Tarih:dd.MM.yyyy HH:mm:ss}] [{kullanici}] [{log.IslemTipi}] {log.Detay}");
                        }
                    }
                }

                UIYardimcisi.BasariGoster("Sistem günlükleri başarıyla dışa aktarıldı.");
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Günlükler dışa aktarılırken hata oluştu: {ex.Message}");
        }
    }

    private void Kapat_Click(object sender, RoutedEventArgs e)
    {
        var parentWindow = Window.GetWindow(this) as AnaPencere;
        if (parentWindow != null)
        {
            parentWindow.YonetimPaneliContainer.Visibility = Visibility.Collapsed;
            parentWindow.AnaDashboardPaneli.Visibility = Visibility.Visible;
        }
    }


}
