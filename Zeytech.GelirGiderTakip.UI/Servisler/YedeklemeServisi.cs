using System;
using System.IO;
using System.Linq;

namespace Zeytech.GelirGiderTakip.UI.Servisler;

public class YedeklemeServisi
{
    private readonly string _dbPath;

    public YedeklemeServisi()
    {
        _dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Zeytech.GelirGiderTakip",
            "Finans.db"
        );
    }

    private static readonly string CustomPathsCfgPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Zeytech.GelirGiderTakip", "custom_paths.cfg");

    private string? GetCustomPath(string key)
    {
        try
        {
            if (File.Exists(CustomPathsCfgPath))
            {
                var lines = File.ReadAllLines(CustomPathsCfgPath);
                foreach (var line in lines)
                {
                    var parts = line.Split('=', 2);
                    if (parts.Length == 2 && parts[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                    {
                        var path = parts[1].Trim();
                        if (Directory.Exists(path))
                        {
                            return path;
                        }
                    }
                }
            }
        }
        catch { }
        return null;
    }

    public string OneDriveYedekle()
    {
        string? oneDrivePath = GetCustomPath("onedrive");
        if (string.IsNullOrEmpty(oneDrivePath))
        {
            oneDrivePath = Environment.GetEnvironmentVariable("OneDriveConsumer") 
                                ?? Environment.GetEnvironmentVariable("OneDrive");
        }

        if (string.IsNullOrEmpty(oneDrivePath) || !Directory.Exists(oneDrivePath))
        {
            return "OneDrive bilgisayarınızda bulunamadı veya yapılandırılmamış.";
        }

        string yedekKlasoru = Path.Combine(oneDrivePath, "Zeytech_GelirGider_Yedekler");
        return KopyalaYedekle(yedekKlasoru, "OneDrive");
    }

    public string GoogleDriveYedekle()
    {
        string? drivePath = GetCustomPath("googledrive");
        bool isCustom = !string.IsNullOrEmpty(drivePath);

        if (!isCustom)
        {
            // Adım 1: Sürücüleri tarayalım (Disk okuma hatalarını yutarak)
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady) continue;
                    string label = "";
                    try { label = d.VolumeLabel; } catch { continue; } // Sürücü hazır olmayabilir veya erişilemez olabilir, hatayı yut ve devam et
                    
                    if (label.Contains("Google Drive", StringComparison.OrdinalIgnoreCase) || 
                        label.Contains("GoogleDrive", StringComparison.OrdinalIgnoreCase) ||
                        d.Name.Equals(@"G:\", StringComparison.OrdinalIgnoreCase)) // Varsayılan G: harfi
                    {
                        var possibleMyDrive = Path.Combine(d.RootDirectory.FullName, "My Drive");
                        if (Directory.Exists(possibleMyDrive))
                        {
                            drivePath = possibleMyDrive;
                            break;
                        }
                        else if (Directory.Exists(d.RootDirectory.FullName))
                        {
                            drivePath = d.RootDirectory.FullName;
                            break;
                        }
                    }
                }
            }
            catch { }

            // Adım 2: Registry kayıtlarını tarayalım (Google Drive Desktop mount point verileri)
            if (string.IsNullOrEmpty(drivePath))
            {
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Google\DriveFS\Share"))
                    {
                        var val = key?.GetValue("MountPointPath")?.ToString();
                        if (!string.IsNullOrEmpty(val) && Directory.Exists(val))
                        {
                            drivePath = val;
                        }
                    }
                }
                catch { }
            }

            if (string.IsNullOrEmpty(drivePath))
            {
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Google\DriveFS"))
                    {
                        var val = key?.GetValue("DefaultMountPoint")?.ToString();
                        if (!string.IsNullOrEmpty(val) && Directory.Exists(val))
                        {
                            drivePath = val;
                        }
                    }
                }
                catch { }
            }

            if (string.IsNullOrEmpty(drivePath))
            {
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Google\DriveFS\PerAccountPreferences"))
                    {
                        if (key != null)
                        {
                            foreach (var subkeyName in key.GetSubKeyNames())
                            {
                                using (var subkey = key.OpenSubKey(subkeyName))
                                {
                                    var mountPoint = subkey?.GetValue("mount_point_path")?.ToString();
                                    if (!string.IsNullOrEmpty(mountPoint) && Directory.Exists(mountPoint))
                                    {
                                        drivePath = mountPoint;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            // Adım 3: Kullanıcı klasöründeki olası aynalama (mirror) yolları
            if (string.IsNullOrEmpty(drivePath))
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string[] olasiYollar = {
                    Path.Combine(userProfile, "Google Drive"),
                    Path.Combine(userProfile, "My Drive"),
                    Path.Combine(userProfile, "Google Drive\\My Drive")
                };
                drivePath = olasiYollar.FirstOrDefault(Directory.Exists);
            }
        }

        if (string.IsNullOrEmpty(drivePath))
        {
            return "Google Drive bilgisayarınızda bulunamadı veya yapılandırılmamış.";
        }

        if (!isCustom)
        {
            // Google Drive sanal sürücü kök dizinine (örn. G:\) yazmak yerine bulut senkronizasyonu için My Drive / Drive'ım kontrolü yap
            string myDrivePath = Path.Combine(drivePath, "My Drive");
            string driveImPath = Path.Combine(drivePath, "Drive'ım");

            if (Directory.Exists(myDrivePath))
            {
                drivePath = myDrivePath;
            }
            else if (Directory.Exists(driveImPath))
            {
                drivePath = driveImPath;
            }
            else
            {
                // Eğer sanal sürücü içinde My Drive yoksa, sürücü içindeki ilk dizinlerden My Drive olanını arayalım
                try
                {
                    var subDirs = Directory.GetDirectories(drivePath);
                    var foundDir = subDirs.FirstOrDefault(d => 
                        Path.GetFileName(d).Equals("My Drive", StringComparison.OrdinalIgnoreCase) ||
                        Path.GetFileName(d).Equals("Drive'ım", StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrEmpty(foundDir))
                    {
                        drivePath = foundDir;
                    }
                }
                catch { }
            }
        }

        string yedekKlasoru = Path.Combine(drivePath, "Zeytech_GelirGider_Yedekler");
        return KopyalaYedekle(yedekKlasoru, "Google Drive");
    }

    private string KopyalaYedekle(string hedefKlasor, string servisAdi)
    {
        try
        {
            if (!File.Exists(_dbPath))
            {
                return "Veritabanı dosyası bulunamadı. Yedekleme yapılamıyor.";
            }

            if (!Directory.Exists(hedefKlasor))
            {
                Directory.CreateDirectory(hedefKlasor);
            }

            string tarih = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string hedefDosya = Path.Combine(hedefKlasor, $"finans_yedek_{tarih}.db");

            // Güvenli yedekleme: Canlı veritabanı kilitlerini aşan ve WAL senkronizasyonunu sağlayan VACUUM INTO komutunu kullan
            using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={_dbPath}"))
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = $"VACUUM INTO '{hedefDosya.Replace("'", "''")}'";
                    command.ExecuteNonQuery();
                }
            }

            return $"Yedekleme Başarılı! Dosya {servisAdi} içerisine kaydedildi:\n{hedefDosya}";
        }
        catch (Exception ex)
        {
            return $"Yedekleme sırasında bir hata oluştu: {ex.Message}";
        }
    }
}

