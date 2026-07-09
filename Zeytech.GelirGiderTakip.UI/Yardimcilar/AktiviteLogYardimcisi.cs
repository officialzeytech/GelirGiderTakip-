using System;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Yardimcilar;

public static class AktiviteLogYardimcisi
{
    public static void LogEkle(FinansDbBaglami dbContext, int kullaniciId, string islemTipi, string detay)
    {
        try
        {
            var log = new AktiviteLog
            {
                KullaniciId = kullaniciId,
                IslemTipi = islemTipi,
                Detay = detay,
                Tarih = DateTime.Now
            };
            dbContext.AktiviteLoglari.Add(log);
            dbContext.SaveChanges();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Log eklenirken hata oluştu: {ex.Message}");
        }
    }
}
