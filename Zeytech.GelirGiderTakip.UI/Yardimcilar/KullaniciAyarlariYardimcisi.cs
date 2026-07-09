using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;

namespace Zeytech.GelirGiderTakip.UI.Yardimcilar;

public static class KullaniciAyarlariYardimcisi
{
    private static string GetConfigPath(int kullaniciId)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zeytech.GelirGiderTakip");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"user_settings_{kullaniciId}.json");
    }

    private static Dictionary<string, string> Yukle(int kullaniciId)
    {
        var path = GetConfigPath(kullaniciId);
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
            }
        }
        catch { }
        return new Dictionary<string, string>();
    }

    private static void Kaydet(int kullaniciId, Dictionary<string, string> ayarlar)
    {
        var path = GetConfigPath(kullaniciId);
        try
        {
            var json = JsonSerializer.Serialize(ayarlar);
            File.WriteAllText(path, json);
        }
        catch { }
    }

    public static string AyarOku(int kullaniciId, string anahtar, string varsayilanDeger)
    {
        var ayarlar = Yukle(kullaniciId);
        if (ayarlar.TryGetValue(anahtar, out var deger))
        {
            return deger;
        }
        return varsayilanDeger;
    }

    public static void AyarYaz(int kullaniciId, string anahtar, string deger)
    {
        var ayarlar = Yukle(kullaniciId);
        ayarlar[anahtar] = deger;
        Kaydet(kullaniciId, ayarlar);
    }
}
