using System;
using System.Security.Cryptography;

namespace Zeytech.GelirGiderTakip.Cekirdek.Yardimcilar;

public static class SifrelemeYardimcisi
{
    private const int SaltBoyutu = 16;
    private const int HashBoyutu = 32;
    private const int IterasyonSayisi = 10000;

    public static string HashSifre(string sifre)
    {
        byte[] salt = new byte[SaltBoyutu];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }

        using (var pbkdf2 = new Rfc2898DeriveBytes(sifre, salt, IterasyonSayisi, HashAlgorithmName.SHA256))
        {
            byte[] hash = pbkdf2.GetBytes(HashBoyutu);

            byte[] hashBytes = new byte[SaltBoyutu + HashBoyutu];
            Array.Copy(salt, 0, hashBytes, 0, SaltBoyutu);
            Array.Copy(hash, 0, hashBytes, SaltBoyutu, HashBoyutu);

            return Convert.ToBase64String(hashBytes);
        }
    }

    public static bool SifreDogrula(string girilenSifre, string hashliSifre)
    {
        try
        {
            byte[] hashBytes = Convert.FromBase64String(hashliSifre);

            if (hashBytes.Length != SaltBoyutu + HashBoyutu) return false;

            byte[] salt = new byte[SaltBoyutu];
            Array.Copy(hashBytes, 0, salt, 0, SaltBoyutu);

            using (var pbkdf2 = new Rfc2898DeriveBytes(girilenSifre, salt, IterasyonSayisi, HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(HashBoyutu);

                for (int i = 0; i < HashBoyutu; i++)
                {
                    if (hashBytes[i + SaltBoyutu] != hash[i])
                        return false;
                }

                return true;
            }
        }
        catch
        {
            // Eğer Base64 parse hatası olursa (eski düz metin şifre)
            return false;
        }
    }
}

