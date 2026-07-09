using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using OfficeOpenXml.Drawing.Chart;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.Raporlar.Servisler;

public class ExcelRaporServisi
{
    private readonly Color _navyBlue = Color.FromArgb(31, 78, 121);      // #1F4E79
    private readonly Color _darkSlate = Color.FromArgb(47, 53, 66);     // #2F3542
    private readonly Color _lightGray = Color.FromArgb(248, 249, 250);   // #F8F9FA
    private readonly Color _borderGray = Color.FromArgb(226, 232, 240);  // #E2E8F0
    
    private readonly Color _softGreenBg = Color.FromArgb(226, 239, 218); // #E2EFDA
    private readonly Color _darkGreenText = Color.FromArgb(55, 86, 35);   // #375623
    
    private readonly Color _softRedBg = Color.FromArgb(252, 228, 214);   // #FCE4D6
    private readonly Color _darkRedText = Color.FromArgb(192, 0, 0);     // #C00000
    
    private readonly Color _softYellowBg = Color.FromArgb(255, 242, 204); // #FFF2CC
    private readonly Color _darkYellowText = Color.FromArgb(127, 96, 0); // #7F6000

    public ExcelRaporServisi()
    {
        // EPPlus lisans ayarı (Non-Commercial kullanım için)
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    public void IslemRaporuOlustur(
        List<Islem> islemler,
        string dosyaYolu,
        string raporlayanKullanici = "Bilinmiyor",
        DateTime? baslangicTarihi = null,
        DateTime? bitisTarihi = null)
    {
        using var package = new ExcelPackage();
        
        // Özet sayfası
        var ozetSayfa = package.Workbook.Worksheets.Add("Finansal Özet");
        ozetSayfa.View.ShowGridLines = true;
        OzetSayfasiOlustur(ozetSayfa, islemler, baslangicTarihi, bitisTarihi, raporlayanKullanici);

        // İşlemler sayfası
        var islemlerSayfa = package.Workbook.Worksheets.Add("Tüm İşlemler");
        islemlerSayfa.View.ShowGridLines = true;
        IslemlerSayfasiOlustur(islemlerSayfa, islemler);

        // Dosyayı kaydet
        var file = new FileInfo(dosyaYolu);
        package.SaveAs(file);
    }

    private void OzetSayfasiOlustur(
        ExcelWorksheet sayfa,
        List<Islem> islemler,
        DateTime? baslangicTarihi,
        DateTime? bitisTarihi,
        string raporlayanKullanici)
    {
        // Yalnızca Transfer olmayan işlemleri alıyoruz özet için
        var ozetIslemler = islemler
            .Where(i => i.Tur != "Transfer" && (i.Kategori == null || i.Kategori.Ad != "Kasa Transferi"))
            .ToList();

        var toplamGelir = ozetIslemler.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL);
        var toplamGider = ozetIslemler.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL);
        var netTutar = toplamGelir - toplamGider;

        // --- ÜST BANNER (BAŞLIK) ---
        sayfa.Cells["A1:D1"].Merge = true;
        sayfa.Cells["A1"].Value = "ZEYTECH FİNANSAL RAPOR ÖZETİ";
        sayfa.Cells["A1"].Style.Font.Size = 16;
        sayfa.Cells["A1"].Style.Font.Bold = true;
        sayfa.Cells["A1"].Style.Font.Color.SetColor(Color.White);
        sayfa.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
        sayfa.Cells["A1"].Style.Fill.BackgroundColor.SetColor(_navyBlue);
        sayfa.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        sayfa.Cells["A1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        sayfa.Row(1).Height = 35;

        // Dönem Bilgisi
        var tarihBilgisi = "Tüm Zamanlar";
        if (baslangicTarihi.HasValue && bitisTarihi.HasValue)
            tarihBilgisi = $"{baslangicTarihi.Value:dd.MM.yyyy} - {bitisTarihi.Value:dd.MM.yyyy}";
        else if (baslangicTarihi.HasValue)
            tarihBilgisi = $"{baslangicTarihi.Value:dd.MM.yyyy} sonrası";
        else if (bitisTarihi.HasValue)
            tarihBilgisi = $"{bitisTarihi.Value:dd.MM.yyyy} öncesi";

        sayfa.Cells["A2:D2"].Merge = true;
        sayfa.Cells["A2"].Value = $"Rapor Dönemi: {tarihBilgisi}";
        sayfa.Cells["A2"].Style.Font.Size = 10;
        sayfa.Cells["A2"].Style.Font.Italic = true;
        sayfa.Cells["A2"].Style.Font.Color.SetColor(Color.White);
        sayfa.Cells["A2"].Style.Fill.PatternType = ExcelFillStyle.Solid;
        sayfa.Cells["A2"].Style.Fill.BackgroundColor.SetColor(_darkSlate);
        sayfa.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        sayfa.Cells["A2"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        sayfa.Row(2).Height = 22;

        // --- KPI KARTLARI ---
        // Kart 1: Toplam İşlem (A4:A5)
        KartStiliUygula(sayfa, "A4:A5", "TOPLAM İŞLEM", islemler.Count.ToString(), Color.FromArgb(242, 244, 247), Color.Black, false);

        // Kart 2: Toplam Gelir (B4:B5)
        KartStiliUygula(sayfa, "B4:B5", "TOPLAM GELİR", toplamGelir, _softGreenBg, _darkGreenText, true);

        // Kart 3: Toplam Gider (C4:C5)
        KartStiliUygula(sayfa, "C4:C5", "TOPLAM GİDER", toplamGider, _softRedBg, _darkRedText, true);

        // Kart 4: Net Durum (D4:D5)
        var netBg = netTutar >= 0 ? _softGreenBg : _softRedBg;
        var netColor = netTutar >= 0 ? _darkGreenText : _darkRedText;
        KartStiliUygula(sayfa, "D4:D5", "NET BAKİYE", netTutar, netBg, netColor, true);

        sayfa.Row(4).Height = 16;
        sayfa.Row(5).Height = 28;

        // --- SEKTÖREL HARCAMA DAĞILIMI TABLOSU ---
        sayfa.Cells["A7"].Value = "SEKTÖREL HARCAMA DAĞILIMI";
        sayfa.Cells["A7:D7"].Merge = true;
        sayfa.Cells["A7"].Style.Font.Bold = true;
        sayfa.Cells["A7"].Style.Font.Size = 12;
        sayfa.Cells["A7"].Style.Font.Color.SetColor(_navyBlue);
        sayfa.Cells["A7"].Style.Border.Bottom.Style = ExcelBorderStyle.Medium;
        sayfa.Cells["A7"].Style.Border.Bottom.Color.SetColor(_navyBlue);
        sayfa.Row(7).Height = 24;

        sayfa.Cells["A8"].Value = "Kategori";
        sayfa.Cells["B8"].Value = "İşlem Adedi";
        sayfa.Cells["C8"].Value = "Gider Toplamı";
        sayfa.Cells["D8"].Value = "Gider Payı";
        sayfa.Cells["A8:D8"].Style.Font.Bold = true;
        sayfa.Cells["A8:D8"].Style.Fill.PatternType = ExcelFillStyle.Solid;
        sayfa.Cells["A8:D8"].Style.Fill.BackgroundColor.SetColor(_navyBlue);
        sayfa.Cells["A8:D8"].Style.Font.Color.SetColor(Color.White);
        sayfa.Cells["A8:D8"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        sayfa.Row(8).Height = 20;

        var kategoriOzetler = ozetIslemler
            .Where(i => i.Tur == "Gider")
            .GroupBy(i => i.Kategori?.Ad ?? "Diğer")
            .Select(g => new
            {
                Kategori = g.Key,
                Adet = g.Count(),
                Toplam = g.Sum(i => i.TutarTL)
            })
            .OrderByDescending(x => x.Toplam)
            .ToList();

        int satir = 9;
        foreach (var ozet in kategoriOzetler)
        {
            sayfa.Cells[$"A{satir}"].Value = ozet.Kategori;
            sayfa.Cells[$"B{satir}"].Value = ozet.Adet;
            sayfa.Cells[$"B{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sayfa.Cells[$"C{satir}"].Value = ozet.Toplam;
            sayfa.Cells[$"C{satir}"].Style.Numberformat.Format = "#,##0.00\" ₺\"";

            // Yüzdesel pay formülü: =C9/SUM(C$9:C${sonSatir})
            sayfa.Cells[$"D{satir}"].Formula = $"=C{satir}/SUM(C$9:C${8 + kategoriOzetler.Count})";
            sayfa.Cells[$"D{satir}"].Style.Numberformat.Format = "0.0%";
            sayfa.Cells[$"D{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

            // Zebra Satır Renklendirme
            if (satir % 2 == 1)
            {
                sayfa.Cells[$"A{satir}:D{satir}"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                sayfa.Cells[$"A{satir}:D{satir}"].Style.Fill.BackgroundColor.SetColor(_lightGray);
            }

            // İnce alt çizgiler
            sayfa.Cells[$"A{satir}:D{satir}"].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            sayfa.Cells[$"A{satir}:D{satir}"].Style.Border.Bottom.Color.SetColor(_borderGray);

            sayfa.Row(satir).Height = 20;
            satir++;
        }

        // Toplam Satırı
        if (kategoriOzetler.Count > 0)
        {
            sayfa.Cells[$"A{satir}"].Value = "TOPLAM";
            sayfa.Cells[$"A{satir}"].Style.Font.Bold = true;
            sayfa.Cells[$"B{satir}"].Formula = $"=SUM(B9:B{satir - 1})";
            sayfa.Cells[$"B{satir}"].Style.Font.Bold = true;
            sayfa.Cells[$"B{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            sayfa.Cells[$"C{satir}"].Formula = $"=SUM(C9:C{satir - 1})";
            sayfa.Cells[$"C{satir}"].Style.Font.Bold = true;
            sayfa.Cells[$"C{satir}"].Style.Numberformat.Format = "#,##0.00\" ₺\"";
            sayfa.Cells[$"D{satir}"].Value = 1.0;
            sayfa.Cells[$"D{satir}"].Style.Font.Bold = true;
            sayfa.Cells[$"D{satir}"].Style.Numberformat.Format = "0.0%";
            sayfa.Cells[$"D{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

            var toplamRange = sayfa.Cells[$"A{satir}:D{satir}"];
            toplamRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            toplamRange.Style.Border.Bottom.Style = ExcelBorderStyle.Double;
            toplamRange.Style.Border.Top.Color.SetColor(Color.Black);
            toplamRange.Style.Border.Bottom.Color.SetColor(Color.Black);
            sayfa.Row(satir).Height = 22;
        }

        // --- GRAFİK EKLEME (DONUT CHART) ---
        if (kategoriOzetler.Count > 0)
        {
            try
            {
                var chart = sayfa.Drawings.AddChart("GiderDagitimGrafik", eChartType.Doughnut) as ExcelDoughnutChart;
                if (chart != null)
                {
                    chart.Title.Text = "Harcama Kategorileri Dağılımı";
                    chart.Title.Font.Bold = true;
                    chart.Title.Font.Size = 11;
                    
                    // Grafik konumu ve boyutu (E7 hücresinden başlar)
                    chart.SetPosition(6, 0, 5, 0); // Row 7, Col F (0-indexed: Row 6, Col 5)
                    chart.SetSize(480, 290);

                    // Değerler ve Etiketler
                    var valueRange = sayfa.Cells[$"C9:C{satir - 1}"];
                    var labelRange = sayfa.Cells[$"A9:A{satir - 1}"];
                    
                    var series = chart.Series.Add(valueRange, labelRange);
                    chart.DataLabel.ShowPercent = true;
                    chart.DataLabel.ShowValue = false;
                    chart.Legend.Position = eLegendPosition.Right;
                }
            }
            catch (Exception)
            {
                // Grafik oluşturma hatası durumunda uygulamayı bozmasın
            }
        }

        // Sütun genişlikleri
        sayfa.Column(1).Width = 24;
        sayfa.Column(2).Width = 14;
        sayfa.Column(3).Width = 18;
        sayfa.Column(4).Width = 12;
        sayfa.Column(5).Width = 3;  // Boşluk
        sayfa.Column(6).Width = 25; // Grafik alanı başlangıcı

        // Raporlama Dipnotu
        var kultur = new System.Globalization.CultureInfo("tr-TR");
        var tarihMetni = DateTime.Now.ToString("dd.MM.yyyy dddd HH:mm", kultur);

        int dipnotSatiri = Math.Max(satir + 3, 16);
        sayfa.Cells[$"A{dipnotSatiri}"].Value = $"Hazırlayan: {raporlayanKullanici}";
        sayfa.Cells[$"A{dipnotSatiri}:B{dipnotSatiri}"].Merge = true;
        sayfa.Cells[$"A{dipnotSatiri}"].Style.Font.Italic = true;
        sayfa.Cells[$"A{dipnotSatiri}"].Style.Font.Size = 9;
        sayfa.Cells[$"A{dipnotSatiri}"].Style.Font.Color.SetColor(Color.DimGray);

        sayfa.Cells[$"C{dipnotSatiri}"].Value = $"Oluşturma Tarihi: {tarihMetni}";
        sayfa.Cells[$"C{dipnotSatiri}:D{dipnotSatiri}"].Merge = true;
        sayfa.Cells[$"C{dipnotSatiri}"].Style.Font.Italic = true;
        sayfa.Cells[$"C{dipnotSatiri}"].Style.Font.Size = 9;
        sayfa.Cells[$"C{dipnotSatiri}"].Style.Font.Color.SetColor(Color.DimGray);
        sayfa.Cells[$"C{dipnotSatiri}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
    }

    private void IslemlerSayfasiOlustur(ExcelWorksheet sayfa, List<Islem> islemler)
    {
        // Başlıklar
        string[] headers = { "İşlem No", "İşlem Tarihi", "İşlem Türü", "Kategori", "Kasa / Hesap", "Tutar", "Para Birimi", "TRY Karşılığı", "Açıklama" };
        
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = sayfa.Cells[1, i + 1];
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(_navyBlue);
            cell.Style.Font.Color.SetColor(Color.White);
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        }
        sayfa.Row(1).Height = 24;

        // Veriler
        int satir = 2;
        foreach (var islem in islemler.OrderByDescending(i => i.IslemTarihi))
        {
            sayfa.Cells[$"A{satir}"].Value = islem.Id;
            sayfa.Cells[$"A{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            
            sayfa.Cells[$"B{satir}"].Value = islem.IslemTarihi;
            sayfa.Cells[$"B{satir}"].Style.Numberformat.Format = "dd.MM.yyyy";
            sayfa.Cells[$"B{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            
            sayfa.Cells[$"C{satir}"].Value = islem.Tur;
            sayfa.Cells[$"C{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Tür renklendirme (Soft arka plan + Koyu metin)
            if (islem.Tur == "Gelir")
            {
                sayfa.Cells[$"C{satir}"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                sayfa.Cells[$"C{satir}"].Style.Fill.BackgroundColor.SetColor(_softGreenBg);
                sayfa.Cells[$"C{satir}"].Style.Font.Color.SetColor(_darkGreenText);
                sayfa.Cells[$"C{satir}"].Style.Font.Bold = true;
            }
            else if (islem.Tur == "Gider")
            {
                sayfa.Cells[$"C{satir}"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                sayfa.Cells[$"C{satir}"].Style.Fill.BackgroundColor.SetColor(_softRedBg);
                sayfa.Cells[$"C{satir}"].Style.Font.Color.SetColor(_darkRedText);
                sayfa.Cells[$"C{satir}"].Style.Font.Bold = true;
            }
            else // Transfer
            {
                sayfa.Cells[$"C{satir}"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                sayfa.Cells[$"C{satir}"].Style.Fill.BackgroundColor.SetColor(_softYellowBg);
                sayfa.Cells[$"C{satir}"].Style.Font.Color.SetColor(_darkYellowText);
                sayfa.Cells[$"C{satir}"].Style.Font.Bold = true;
            }

            sayfa.Cells[$"D{satir}"].Value = islem.Kategori?.Ad ?? "-";
            sayfa.Cells[$"E{satir}"].Value = islem.Kasa?.Ad ?? "-";
            
            sayfa.Cells[$"F{satir}"].Value = islem.Tutar;
            sayfa.Cells[$"F{satir}"].Style.Numberformat.Format = "#,##0.00";
            sayfa.Cells[$"F{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            
            sayfa.Cells[$"G{satir}"].Value = islem.ParaBirimi?.Kod ?? "TL";
            sayfa.Cells[$"G{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            
            sayfa.Cells[$"H{satir}"].Value = islem.TutarTL;
            sayfa.Cells[$"H{satir}"].Style.Numberformat.Format = "#,##0.00\" ₺\"";
            sayfa.Cells[$"H{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            sayfa.Cells[$"H{satir}"].Style.Font.Bold = true;
            
            sayfa.Cells[$"I{satir}"].Value = islem.Aciklama ?? "-";

            // Zebra Satır Renklendirme (C sütunu hariç - çünkü C kendi rengini taşıyor)
            if (satir % 2 == 1)
            {
                foreach (var col in new[] { "A", "B", "D", "E", "F", "G", "H", "I" })
                {
                    sayfa.Cells[$"{col}{satir}"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    sayfa.Cells[$"{col}{satir}"].Style.Fill.BackgroundColor.SetColor(_lightGray);
                }
            }

            // Gridline sınır çizgileri
            for (int col = 1; col <= 9; col++)
            {
                sayfa.Cells[satir, col].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                sayfa.Cells[satir, col].Style.Border.Bottom.Color.SetColor(_borderGray);
            }

            sayfa.Row(satir).Height = 20;
            satir++;
        }

        // Toplam Satırı (Listenin En Altı)
        if (islemler.Count > 0)
        {
            sayfa.Cells[$"A{satir}"].Value = "TOPLAM";
            sayfa.Cells[$"A{satir}"].Style.Font.Bold = true;
            sayfa.Cells[$"A{satir}:G{satir}"].Merge = true;
            sayfa.Cells[$"A{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

            sayfa.Cells[$"H{satir}"].Formula = $"=SUM(H2:H{satir - 1})";
            sayfa.Cells[$"H{satir}"].Style.Font.Bold = true;
            sayfa.Cells[$"H{satir}"].Style.Numberformat.Format = "#,##0.00\" ₺\"";
            sayfa.Cells[$"H{satir}"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

            var totalsRange = sayfa.Cells[$"A{satir}:I{satir}"];
            totalsRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            totalsRange.Style.Border.Bottom.Style = ExcelBorderStyle.Double;
            totalsRange.Style.Border.Top.Color.SetColor(Color.Black);
            totalsRange.Style.Border.Bottom.Color.SetColor(Color.Black);
            sayfa.Row(satir).Height = 22;
        }

        // Genişlikleri Otomatik Ayarla
        for (int col = 1; col <= 9; col++)
        {
            sayfa.Column(col).AutoFit();
            // Güvenlik payı ekle
            sayfa.Column(col).Width = Math.Max(sayfa.Column(col).Width + 4, 12);
        }
        
        // Açıklama sütununa ekstra pay
        sayfa.Column(9).Width = Math.Min(sayfa.Column(9).Width + 10, 45);

        // AutoFilter uygula
        var autoFilterRange = sayfa.Cells[$"A1:I{satir - 1}"];
        autoFilterRange.AutoFilter = true;
    }

    private void KartStiliUygula(
        ExcelWorksheet sayfa,
        string rangeAddress,
        string baslik,
        object deger,
        Color backColor,
        Color textColor,
        bool paraFormatimi)
    {
        var parts = rangeAddress.Split(':');
        var topCell = parts[0];
        var bottomCell = parts[1];

        // Koordinatları bul
        var cell = sayfa.Cells[rangeAddress];
        cell.Merge = true;

        // Üst satır başlık metni
        var cellRef = sayfa.Cells[topCell];
        cellRef.Value = $"{baslik}\n" + (paraFormatimi ? (deger is decimal d ? d.ToString("N2") + " ₺" : deger.ToString()) : deger.ToString());
        cellRef.Style.WrapText = true;
        cellRef.Style.Font.Size = 9;
        cellRef.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        cellRef.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        cellRef.Style.Font.Bold = true;

        // İçeriği iki satırlı yapıp daha güzel gösterme
        var rows = rangeAddress.Split(':');
        var startCol = rangeAddress[0];
        
        // Kartın stili
        cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
        cell.Style.Fill.BackgroundColor.SetColor(backColor);
        cell.Style.Font.Color.SetColor(textColor);
        
        // Kenarlıklar
        cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
        cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
        cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
        cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
        var borderColor = Color.FromArgb(180, 180, 180);
        cell.Style.Border.Top.Color.SetColor(borderColor);
        cell.Style.Border.Bottom.Color.SetColor(borderColor);
        cell.Style.Border.Left.Color.SetColor(borderColor);
        cell.Style.Border.Right.Color.SetColor(borderColor);
    }
}
