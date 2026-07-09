using OfficeOpenXml;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using System.IO;

namespace Zeytech.GelirGiderTakip.Raporlar.Servisler;

/// <summary>
/// Zeytech formatındaki Excel raporunu okuyup işlem listesine dönüştürür.
/// </summary>
public class ExcelAktarimServisi
{
    public ExcelAktarimServisi()
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    /// <summary>
    /// Excel dosyasından işlem satırlarını okur.
    /// Döndürülen listede Kategori.Ad, Kasa.Ad, ParaBirimi.Kod bilgileri dolu,
    /// ID alanları ise 0'dır. Çağıran taraf bunları veritabanı ile eşleştirmelidir.
    /// </summary>
    public ExcelAktarimSonucu DosyadanOku(string dosyaYolu)
    {
        var sonuc = new ExcelAktarimSonucu();

        if (!File.Exists(dosyaYolu))
        {
            sonuc.Hatalar.Add("Dosya bulunamadı: " + dosyaYolu);
            return sonuc;
        }

        using var package = new ExcelPackage(new FileInfo(dosyaYolu));

        // "İşlemler" sayfasını bul
        var sayfa = package.Workbook.Worksheets["İşlemler"]
                 ?? package.Workbook.Worksheets.FirstOrDefault();

        if (sayfa == null)
        {
            sonuc.Hatalar.Add("Excel dosyasında 'İşlemler' sayfası bulunamadı.");
            return sonuc;
        }

        int satirSayisi = sayfa.Dimension?.Rows ?? 0;
        if (satirSayisi < 2)
        {
            sonuc.Hatalar.Add("İşlemler sayfası boş veya sadece başlık satırı içeriyor.");
            return sonuc;
        }

        // "İşlem No" sütununun olup olmadığını kontrol et (Geriye dönük uyumluluk)
        bool islemNoVar = sayfa.Cells[1, 1].Text.Trim() == "İşlem No";
        int offset = islemNoVar ? 1 : 0;

        for (int s = 2; s <= satirSayisi; s++)
        {
            var islemNoDeger = islemNoVar ? sayfa.Cells[s, 1].Text.Trim() : null;
            var tarihDeger   = sayfa.Cells[s, 1 + offset].Text.Trim();
            var tur          = sayfa.Cells[s, 2 + offset].Text.Trim();
            var kategori     = sayfa.Cells[s, 3 + offset].Text.Trim();
            var kasa         = sayfa.Cells[s, 4 + offset].Text.Trim();
            var tutarText    = sayfa.Cells[s, 5 + offset].Text.Trim();
            var paraBirimi   = sayfa.Cells[s, 6 + offset].Text.Trim();
            var tutarTLText  = sayfa.Cells[s, 7 + offset].Text.Trim();
            var aciklama     = sayfa.Cells[s, 8 + offset].Text.Trim();

            // Boş satır kontrolü
            if (string.IsNullOrWhiteSpace(tarihDeger) && string.IsNullOrWhiteSpace(tur))
                continue;

            // Tarih parse
            if (!DateTime.TryParseExact(tarihDeger, "dd.MM.yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateTime islemTarihi))
            {
                // Alternatif formatları dene
                if (!DateTime.TryParse(tarihDeger, out islemTarihi))
                {
                    sonuc.Hatalar.Add($"Satır {s}: Tarih okunamadı ({tarihDeger}), satır atlandı.");
                    continue;
                }
            }

            // Tür kontrolü
            if (tur != "Gelir" && tur != "Gider")
            {
                sonuc.Hatalar.Add($"Satır {s}: Geçersiz tür ({tur}), satır atlandı.");
                continue;
            }

            // Tutar parse (Metinsel temizlik yerine doğrudan EPPlus sayısal hücresi okunur)
            decimal tutar = GetCellValueAsDecimal(sayfa, s, 5 + offset);
            if (tutar <= 0)
            {
                sonuc.Hatalar.Add($"Satır {s}: Tutar okunamadı veya sıfırdan küçük ({tutarText}), satır atlandı.");
                continue;
            }

            // TRY karşılığı parse (Metinsel temizlik yerine doğrudan EPPlus sayısal hücresi okunur)
            decimal tutarTL = GetCellValueAsDecimal(sayfa, s, 7 + offset);

            // Para birimi varsayılan
            if (string.IsNullOrWhiteSpace(paraBirimi))
                paraBirimi = "TRY";

            int? parsedIslemId = null;
            if (!string.IsNullOrWhiteSpace(islemNoDeger) && int.TryParse(islemNoDeger, out int id))
            {
                parsedIslemId = id;
            }

            // Kredi Kartı Limiti Koruması - Excel dosyasında limit satırı varsa atla
            string upperAciklama = aciklama.ToUpperInvariant();
            if (upperAciklama.Contains("LİMİT") || upperAciklama.Contains("LIMIT") ||
                upperAciklama.Contains("KULLANILABİLİR") || upperAciklama.Contains("KULLANILABILIR"))
            {
                sonuc.Hatalar.Add($"Satır {s}: Limit bilgisi işlem olarak eklenemez, satır atlandı.");
                continue;
            }

            // İşlem satırını oluştur
            var satir = new AktarimSatiri
            {
                IslemId        = parsedIslemId,
                IslemTarihi    = islemTarihi,
                Tur            = tur,
                KategoriAdi    = string.IsNullOrWhiteSpace(kategori) ? "Diğer" : kategori,
                KasaAdi        = string.IsNullOrWhiteSpace(kasa)     ? "Nakit Cüzdan" : kasa,
                ParaBirimiKodu = paraBirimi,
                Tutar          = tutar,
                TutarTL        = tutarTL,
                Aciklama       = aciklama == "-" ? "" : aciklama,
                ExcelSatirNo   = s
            };

            sonuc.Satirlar.Add(satir);
        }

        return sonuc;
    }

    private decimal GetCellValueAsDecimal(ExcelWorksheet sayfa, int row, int col)
    {
        var val = sayfa.Cells[row, col].Value;
        if (val == null) return 0;
        if (val is double d) return (decimal)d;
        if (val is decimal dec) return dec;
        if (val is float f) return (decimal)f;
        if (val is int i) return i;
        if (val is long l) return l;

        // Metinsel dönüştürme dene (Kültürden bağımsız olarak)
        var str = val.ToString()?.Trim() ?? "";
        if (string.IsNullOrEmpty(str)) return 0;

        str = str.Replace(" ", "").Replace("₺", "");
        
        // Ondalık ayracı belirleme
        if (str.Contains(".") && str.Contains(","))
        {
            int sonNokta = str.LastIndexOf('.');
            int sonVirgul = str.LastIndexOf(',');
            if (sonNokta > sonVirgul)
            {
                str = str.Replace(",", "");
            }
            else
            {
                str = str.Replace(".", "").Replace(",", ".");
            }
        }
        else if (str.Contains(","))
        {
            str = str.Replace(",", ".");
        }

        if (decimal.TryParse(str, System.Globalization.NumberStyles.Any, 
            System.Globalization.CultureInfo.InvariantCulture, out decimal result))
            return result;

        return 0;
    }
}

public class ExcelAktarimSonucu
{
    public List<AktarimSatiri> Satirlar { get; set; } = new();
    public List<string>        Hatalar  { get; set; } = new();
    public bool Basarili => Satirlar.Count > 0;
}

public class AktarimSatiri
{
    public int?     IslemId        { get; set; }
    public DateTime IslemTarihi    { get; set; }
    public string   Tur            { get; set; } = "";
    public string   KategoriAdi    { get; set; } = "";
    public string   KasaAdi        { get; set; } = "";
    public string   ParaBirimiKodu { get; set; } = "TRY";
    public decimal  Tutar          { get; set; }
    public decimal  TutarTL        { get; set; }
    public string   Aciklama       { get; set; } = "";
    public int      ExcelSatirNo   { get; set; }
}

