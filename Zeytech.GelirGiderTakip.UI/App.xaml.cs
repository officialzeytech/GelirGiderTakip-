using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Windows;
using Serilog;
using MaterialDesignThemes.Wpf;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI;

public partial class App : Application
{
    public IServiceProvider? ServiceProvider { get; private set; }

    public App()
    {
        // Serilog Logger Başlatma
        var logFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Zeytech.GelirGiderTakip",
            "logs"
        );
        try
        {
            Directory.CreateDirectory(logFolder);
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    path: Path.Combine(logFolder, "error-.txt"),
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
                )
                .CreateLogger();
        }
        catch
        {
            // Log klasörü oluşturulamazsa veya logger başlatılamazsa hata vermesin
        }

        // Hata yakalama
        this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Beklenmeyen UI Hatası");
        MessageBox.Show("Beklenmeyen bir hata oluştu. Hata detayları log dosyasına kaydedildi.", 
                        "Beklenmeyen Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true; // Uygulamanın kapanmasını engellemeye çalış
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var ex = e.ExceptionObject as Exception;
        if (ex != null)
        {
            Log.Fatal(ex, "Kritik Sistem Hatası");
        }
        else
        {
            Log.Fatal("Kritik Sistem Hatası: {ExceptionObject}", e.ExceptionObject);
        }
        MessageBox.Show("Kritik bir sistem hatası oluştu. Hata detayları log dosyasına kaydedildi.", 
                        "Kritik Hata", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            // Set Culture for UI and DatePickers to Turkish
            var culture = new System.Globalization.CultureInfo("tr-TR");
            System.Threading.Thread.CurrentThread.CurrentCulture = culture;
            System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

            // Tema ayarı oku
            try
            {
                var themeCfg = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Zeytech.GelirGiderTakip", "theme.cfg");
                if (System.IO.File.Exists(themeCfg))
                {
                    var icerik = System.IO.File.ReadAllText(themeCfg).Trim();
                    if (icerik == "Light")
                    {
                        var ph = new MaterialDesignThemes.Wpf.PaletteHelper();
                        var t = ph.GetTheme();
                        t.SetBaseTheme(BaseTheme.Light.GetBaseTheme());
                        ph.SetTheme(t);
                    }
                }
            }
            catch { }

            // Dependency Injection container'ı kur
            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);
            ServiceProvider = serviceCollection.BuildServiceProvider();



            // Veritabanını oluştur/güncelle
            using (var scope = ServiceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<FinansDbBaglami>();
                dbContext.Database.EnsureCreated(); // Migration yerine basit oluşturma

                // Yeni kolonları ekle (Zaten varsa try-catch ile yutulur)
                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Islemler ADD COLUMN MarkaLogoUrl TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "MarkaLogoUrl kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Islemler ADD COLUMN TaksitGrubuId TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "TaksitGrubuId kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Islemler ADD COLUMN TaksitBilgisi TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "TaksitBilgisi kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Hedefler ADD COLUMN BaslangicBakiye TEXT DEFAULT '0';");
                }
                catch (Exception ex) { Log.Information(ex, "BaslangicBakiye kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Hedefler ADD COLUMN Emoji TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "Emoji kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Hedefler ADD COLUMN GorselYolu TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "GorselYolu kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN Turu TEXT NOT NULL DEFAULT 'Vadesiz';");
                }
                catch (Exception ex) { Log.Information(ex, "Turu kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kullanicilar ADD COLUMN ProfilResmiYolu TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "ProfilResmiYolu kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN KartNumarasi TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "KartNumarasi kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN Limit TEXT NOT NULL DEFAULT '0';");
                }
                catch (Exception ex) { Log.Information(ex, "Limit kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN KullanilabilirLimit TEXT NOT NULL DEFAULT '0';");
                }
                catch (Exception ex) { Log.Information(ex, "KullanilabilirLimit kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN NakitAvansLimiti TEXT NOT NULL DEFAULT '0';");
                }
                catch (Exception ex) { Log.Information(ex, "NakitAvansLimiti kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN KullanilabilirNakitAvans TEXT NOT NULL DEFAULT '0';");
                }
                catch (Exception ex) { Log.Information(ex, "KullanilabilirNakitAvans kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN HesapKesimTarihi TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "HesapKesimTarihi kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN SonOdemeTarihi TEXT;");
                }
                catch (Exception ex) { Log.Information(ex, "SonOdemeTarihi kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN KazanilanBankkartLira TEXT NOT NULL DEFAULT '0';");
                }
                catch (Exception ex) { Log.Information(ex, "KazanilanBankkartLira kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Kasalar ADD COLUMN ToplamBankkartLira TEXT NOT NULL DEFAULT '0';");
                }
                catch (Exception ex) { Log.Information(ex, "ToplamBankkartLira kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Islemler ADD COLUMN IsBankaKesintisi INTEGER NOT NULL DEFAULT 0;");
                }
                catch (Exception ex) { Log.Information(ex, "IsBankaKesintisi kolonu zaten var veya eklenemedi."); }

                try
                {
                    dbContext.Database.ExecuteSqlRaw(@"
                        CREATE TABLE IF NOT EXISTS Butceler (
                            Id INTEGER NOT NULL CONSTRAINT PK_Butceler PRIMARY KEY AUTOINCREMENT,
                            KategoriId INTEGER NOT NULL,
                            AylikLimit TEXT NOT NULL,
                            Aktifmi INTEGER NOT NULL,
                            OlusturanId INTEGER NOT NULL,
                            OlusturmaTarihi TEXT NOT NULL,
                            CONSTRAINT FK_Butceler_Kategoriler_KategoriId FOREIGN KEY (KategoriId) REFERENCES Kategoriler (Id) ON DELETE RESTRICT,
                            CONSTRAINT FK_Butceler_Kullanicilar_OlusturanId FOREIGN KEY (OlusturanId) REFERENCES Kullanicilar (Id) ON DELETE RESTRICT
                        );");

                    dbContext.Database.ExecuteSqlRaw(@"
                        CREATE TABLE IF NOT EXISTS Abonelikler (
                            Id INTEGER NOT NULL CONSTRAINT PK_Abonelikler PRIMARY KEY AUTOINCREMENT,
                            Ad TEXT NOT NULL,
                            Tutar TEXT NOT NULL,
                            ParaBirimiId INTEGER NOT NULL,
                            KategoriId INTEGER NOT NULL,
                            KasaId INTEGER NOT NULL,
                            SonrakiOdemeTarihi TEXT NOT NULL,
                            PeriyotGun INTEGER NOT NULL,
                            Aktifmi INTEGER NOT NULL,
                            OlusturanId INTEGER NOT NULL,
                            OlusturmaTarihi TEXT NOT NULL,
                            CONSTRAINT FK_Abonelikler_ParaBirimleri_ParaBirimiId FOREIGN KEY (ParaBirimiId) REFERENCES ParaBirimleri (Id) ON DELETE RESTRICT,
                            CONSTRAINT FK_Abonelikler_Kategoriler_KategoriId FOREIGN KEY (KategoriId) REFERENCES Kategoriler (Id) ON DELETE RESTRICT,
                            CONSTRAINT FK_Abonelikler_Kasalar_KasaId FOREIGN KEY (KasaId) REFERENCES Kasalar (Id) ON DELETE RESTRICT,
                            CONSTRAINT FK_Abonelikler_Kullanicilar_OlusturanId FOREIGN KEY (OlusturanId) REFERENCES Kullanicilar (Id) ON DELETE RESTRICT
                        );");

                    dbContext.Database.ExecuteSqlRaw(@"
                        CREATE TABLE IF NOT EXISTS Hedefler (
                            Id INTEGER NOT NULL CONSTRAINT PK_Hedefler PRIMARY KEY AUTOINCREMENT,
                            Ad TEXT NOT NULL,
                            HedefTutar TEXT NOT NULL,
                            ParaBirimiId INTEGER NOT NULL,
                            SonTarih TEXT NOT NULL,
                            KasaId INTEGER NOT NULL,
                            Aktifmi INTEGER NOT NULL,
                            OlusturanId INTEGER NOT NULL,
                            OlusturmaTarihi TEXT NOT NULL,
                            CONSTRAINT FK_Hedefler_ParaBirimleri_ParaBirimiId FOREIGN KEY (ParaBirimiId) REFERENCES ParaBirimleri (Id) ON DELETE RESTRICT,
                            CONSTRAINT FK_Hedefler_Kasalar_KasaId FOREIGN KEY (KasaId) REFERENCES Kasalar (Id) ON DELETE RESTRICT
                        );");


                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Yeni tablolar oluşturulurken hata meydana geldi.");
                }

                // Abonelikler tablosuna Ikon kolonu ekle (Migration)
                try
                {
                    dbContext.Database.ExecuteSqlRaw("ALTER TABLE Abonelikler ADD COLUMN Ikon TEXT;");
                }
                catch
                {
                    // Kolon zaten varsa hata verecektir, yoksay
                }

                try
                {
                    dbContext.Database.ExecuteSqlRaw(@"
                        CREATE TABLE IF NOT EXISTS AktiviteLoglari (
                            Id INTEGER NOT NULL CONSTRAINT PK_AktiviteLoglari PRIMARY KEY AUTOINCREMENT,
                            KullaniciId INTEGER NOT NULL,
                            IslemTipi TEXT NOT NULL,
                            Detay TEXT,
                            Tarih TEXT NOT NULL,
                            CONSTRAINT FK_AktiviteLoglari_Kullanicilar_KullaniciId FOREIGN KEY (KullaniciId) REFERENCES Kullanicilar (Id) ON DELETE CASCADE
                        );");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "AktiviteLoglari tablosu oluşturulurken hata meydana geldi.");
                }



                // 1. Varsayılan Yönetici (Admin) Seed
                if (!dbContext.Kullanicilar.Any(k => k.Rol == "Admin" || k.Rol == "Yonetici"))
                {
                    if (!dbContext.Kullanicilar.Any(k => k.KullaniciAdi == "admin"))
                    {
                        dbContext.Kullanicilar.Add(new Kullanici
                        {
                            TamAd = "Sistem Yöneticisi",
                            KullaniciAdi = "admin",
                            SifreHash = SifrelemeYardimcisi.HashSifre("admin"), 
                            Eposta = "admin@zeytech.com",
                            Rol = "Admin",
                            Aktifmi = true,
                            OlusturmaTarihi = DateTime.Now
                        });
                        dbContext.SaveChanges();
                    }
                    else
                    {
                        var mevcutAdmin = dbContext.Kullanicilar.First(k => k.KullaniciAdi == "admin");
                        mevcutAdmin.Rol = "Admin";
                        dbContext.SaveChanges();
                    }
                }

                // 2. Para Birimleri Seed
                if (!dbContext.ParaBirimleri.Any())
                {
                    dbContext.ParaBirimleri.AddRange(
                        new ParaBirimi { Kod = "TRY", Sembol = "₺", Aktifmi = true },
                        new ParaBirimi { Kod = "USD", Sembol = "$", Aktifmi = true },
                        new ParaBirimi { Kod = "EUR", Sembol = "€", Aktifmi = true },
                        new ParaBirimi { Kod = "GRA", Sembol = "gr", Aktifmi = true } // Altın
                    );
                    dbContext.SaveChanges();
                }
                else
                {
                    // Sonradan eklenen para birimlerini kontrol et
                    if (!dbContext.ParaBirimleri.Any(p => p.Kod == "GRA"))
                    {
                        dbContext.ParaBirimleri.Add(new ParaBirimi { Kod = "GRA", Sembol = "gr", Aktifmi = true });
                        dbContext.SaveChanges();
                    }
                    if (!dbContext.ParaBirimleri.Any(p => p.Kod == "XAG"))
                    {
                        dbContext.ParaBirimleri.Add(new ParaBirimi { Kod = "XAG", Sembol = "g", Aktifmi = true });
                        dbContext.SaveChanges();
                    }
                    if (!dbContext.ParaBirimleri.Any(p => p.Kod == "BTC"))
                    {
                        dbContext.ParaBirimleri.Add(new ParaBirimi { Kod = "BTC", Sembol = "₿", Aktifmi = true });
                        dbContext.SaveChanges();
                    }
                }


                // 3. Kasalar Seed
                if (!dbContext.Kasalar.Any())
                {
                    var adminId = dbContext.Kullanicilar.FirstOrDefault()?.Id ?? 1;
                    dbContext.Kasalar.AddRange(
                        new Kasa { Ad = "Nakit Cüzdan", Turu = "Nakit / Cüzdan", OlusturanId = adminId },
                        new Kasa { Ad = "Banka Hesabı", Turu = "Vadesiz Banka Hesabı", OlusturanId = adminId },
                        new Kasa { Ad = "Kredi Kartı", Turu = "Kredi Kartı", OlusturanId = adminId },
                        new Kasa { Ad = "Altın Kasası", Turu = "Altın Hesabı", OlusturanId = adminId } // Altın Kasası
                    );
                    dbContext.SaveChanges();
                }
                else
                {
                    // Altın Kasası kontrolü
                    if (!dbContext.Kasalar.Any(k => k.Ad == "Altın Kasası"))
                    {
                        var adminId = dbContext.Kullanicilar.FirstOrDefault()?.Id ?? 1;
                        dbContext.Kasalar.Add(new Kasa { Ad = "Altın Kasası", Turu = "Altın Hesabı", OlusturanId = adminId });
                        dbContext.SaveChanges();
                    }
                }

                // 4. Kategoriler Seed (Varsayılan yoksa)
                if (!dbContext.Kategoriler.Any())
                {
                    var adminId = dbContext.Kullanicilar.FirstOrDefault()?.Id ?? 1;
                    dbContext.Kategoriler.AddRange(
                        new Kategori { Ad = "Maaş", Tur = "Gelir", OlusturanId = adminId },
                        new Kategori { Ad = "Ek Gelir", Tur = "Gelir", OlusturanId = adminId },
                        new Kategori { Ad = "Market", Tur = "Gider", OlusturanId = adminId },
                        new Kategori { Ad = "Kira", Tur = "Gider", OlusturanId = adminId },
                        new Kategori { Ad = "Faturalar", Tur = "Gider", OlusturanId = adminId },
                        new Kategori { Ad = "Ulaşım", Tur = "Gider", OlusturanId = adminId },
                        new Kategori { Ad = "Eğlence", Tur = "Gider", OlusturanId = adminId },
                        new Kategori { Ad = "Sağlık", Tur = "Gider", OlusturanId = adminId },
                        new Kategori { Ad = "Banka Kesintileri", Tur = "Gider", OlusturanId = adminId },
                        new Kategori { Ad = "Yatırım", Tur = "Gider", OlusturanId = adminId } // Altın alımı için
                    );
                    dbContext.SaveChanges();
                }
                // Abonelik Servisini Çalıştır (Abonelikler artık bilgi ekranı olarak çalıştığı için otomatik işlem oluşturma kapatıldı)
                // var abonelikServisi = ServiceProvider.GetRequiredService<Zeytech.GelirGiderTakip.UI.Servisler.AbonelikServisi>();
                // abonelikServisi.OtomatikAbonelikIslemleriniCalistir();
            }

            base.OnStartup(e);

            // Giriş penceresini aç
            var girisPenceresi = new Gorunumler.GirisPenceresi();
            girisPenceresi.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Başlangıç Hatası: {ex.Message}\n\n{ex.InnerException?.Message}\n\n{ex.StackTrace}", 
                            "Kritik Başlangıç Hatası", MessageBoxButton.OK, MessageBoxImage.Stop);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            Log.CloseAndFlush();
        }
        catch { }

        try
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip",
                "Finans.db"
            );

            if (System.IO.File.Exists(dbPath))
            {
                var yedekKlasor = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Zeytech_Yedekler"
                );

                if (!System.IO.Directory.Exists(yedekKlasor))
                {
                    System.IO.Directory.CreateDirectory(yedekKlasor);
                }

                var tarihStr = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var yedekDosyaYolu = System.IO.Path.Combine(yedekKlasor, $"Finans_Yedek_{tarihStr}.db");

                // Güvenli yedekleme: Canlı veritabanı kilitlerini aşan ve WAL verilerini birleştiren VACUUM INTO komutunu çalıştır
                using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}"))
                {
                    connection.Open();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = $"VACUUM INTO '{yedekDosyaYolu.Replace("'", "''")}'";
                        command.ExecuteNonQuery();
                    }
                }
                
                // Son 10 yedeği tut, eskileri sil
                var mevcutYedekler = new System.IO.DirectoryInfo(yedekKlasor)
                                        .GetFiles("Finans_Yedek_*.db")
                                        .OrderByDescending(f => f.CreationTime)
                                        .ToList();
                                        
                if(mevcutYedekler.Count > 10)
                {
                    for(int i = 10; i < mevcutYedekler.Count; i++)
                    {
                        try { mevcutYedekler[i].Delete(); } catch { }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Otomatik yerel yedekleme sırasında hata oluştu.");
        }

        // Otomatik bulut yedekleme (ayar varsa)
        try
        {
            var cloudCfg = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip", "cloud_backup.cfg");
            
            if (System.IO.File.Exists(cloudCfg))
            {
                var ayarlar = System.IO.File.ReadAllLines(cloudCfg);
                var yedeklemeServisi = new Zeytech.GelirGiderTakip.UI.Servisler.YedeklemeServisi();
                
                if (System.Array.Exists(ayarlar, a => a.Trim() == "onedrive"))
                    yedeklemeServisi.OneDriveYedekle();
                
                if (System.Array.Exists(ayarlar, a => a.Trim() == "googledrive"))
                    yedeklemeServisi.GoogleDriveYedekle();
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Otomatik bulut yedekleme sırasında hata oluştu.");
        }

        base.OnExit(e);
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // DbContext'i kaydet
        services.AddDbContext<FinansDbBaglami>(options =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Zeytech.GelirGiderTakip",
                "Finans.db"
            );

            // Klasörü oluştur
            var directory = System.IO.Path.GetDirectoryName(dbPath);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory!);
            }

            options.UseSqlite($"Data Source={dbPath}");
        }, ServiceLifetime.Singleton);

        // Servisler
        services.AddHttpClient<Zeytech.GelirGiderTakip.UI.Servisler.DovizServisi>();
        services.AddHttpClient<Zeytech.GelirGiderTakip.UI.Servisler.BinServisi>();
        services.AddSingleton<Zeytech.GelirGiderTakip.UI.Servisler.ZenginlestirmeServisi>();
        services.AddSingleton<Zeytech.GelirGiderTakip.UI.Servisler.AbonelikServisi>();

    }
}

