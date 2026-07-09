using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.UI.Servisler
{
    public class RaporlamaServisi
    {
        public string AylikOzetRaporuUret(string dosyaYolu, string kullaniciAdi, int yil, int ay, List<Islem> islemler, string logoYolu)
        {
            try
            {
                // PDF oluşturma özelliği kaldırılmıştır.
                throw new NotImplementedException("PDF rapor oluşturma özelliği kaldırılmıştır.");
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "PDF Raporu uretilirken hata olustu.");
                throw;
            }
        }
    }
}
