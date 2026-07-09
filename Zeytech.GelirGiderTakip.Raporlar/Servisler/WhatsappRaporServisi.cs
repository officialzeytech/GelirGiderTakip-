using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.Raporlar.Servisler;

public class WhatsappRaporServisi
{
    public string IslemRaporuOlustur(
        List<Islem> islemler,
        string raporlayanAdi,
        DateTime? baslangicTarihi,
        DateTime? bitisTarihi)
    {
        // Yalnızca Gelir ve Gider olan, Transfer olmayan işlemleri alıyoruz
        var ozetIslemler = islemler
            .Where(i => i.Tur != "Transfer" && (i.Kategori == null || i.Kategori.Ad != "Kasa Transferi"))
            .ToList();

        var toplamGelir = ozetIslemler.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL);
        var toplamGider = ozetIslemler.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL);
        var netBakiye = toplamGelir - toplamGider;

        // Tarih Aralığı Belirleme
        string donem = "Tüm Zamanlar";
        if (baslangicTarihi.HasValue && bitisTarihi.HasValue)
        {
            donem = $"{baslangicTarihi.Value:dd.MM.yyyy} - {bitisTarihi.Value:dd.MM.yyyy}";
        }
        else if (baslangicTarihi.HasValue)
        {
            donem = $"{baslangicTarihi.Value:dd.MM.yyyy} sonrası";
        }
        else if (bitisTarihi.HasValue)
        {
            donem = $"{bitisTarihi.Value:dd.MM.yyyy} öncesi";
        }

        var sb = new StringBuilder();
        
        // Üst Başlık Bannerı
        sb.AppendLine("╔═════════════════════════╗");
        sb.AppendLine("  📊 *ZEYTECH FİNANS RAPOR ÖZETİ*");
        sb.AppendLine("╚═════════════════════════╝");
        sb.AppendLine($"👤 *Raporlayan:* _{raporlayanAdi}_");
        sb.AppendLine($"📅 *Dönem:* _{donem}_");
        sb.AppendLine($"⏱️ *Tarih:* _{DateTime.Now:dd.MM.yyyy HH:mm}_");
        sb.AppendLine("─────────────────────────");

        // Bölüm 1: Genel Bakış
        sb.AppendLine("📉 *GENEL BAKIŞ*");
        sb.AppendLine($"🔹 *Toplam İşlem:* {ozetIslemler.Count} Adet");
        sb.AppendLine($"🟢 *Toplam Gelir:*  {toplamGelir:N2} ₺");
        sb.AppendLine($"🔴 *Toplam Gider:* {toplamGider:N2} ₺");
        
        if (netBakiye >= 0)
        {
            sb.AppendLine($"🟢 *Net Bakiye:*    +{netBakiye:N2} ₺");
        }
        else
        {
            sb.AppendLine($"🔴 *Net Bakiye:*    {netBakiye:N2} ₺");
        }
        sb.AppendLine("─────────────────────────");

        // Bölüm 2: Tasarruf Oranı ve İlerleme Çubuğu
        sb.AppendLine("📈 *TASARRUF ORANI*");
        decimal tasarrufOrani = 0;
        if (toplamGelir > 0)
        {
            tasarrufOrani = (netBakiye / toplamGelir) * 100;
        }

        string progressPercentText = tasarrufOrani >= 0 ? $"%{tasarrufOrani:N1}" : "%0.0 (Açık Var)";
        
        // Progress bar çizimi (10 blok)
        int greenBlocks = 0;
        if (tasarrufOrani > 0)
        {
            greenBlocks = (int)Math.Round(tasarrufOrani / 10);
            if (greenBlocks > 10) greenBlocks = 10;
        }
        int redBlocks = 10 - greenBlocks;

        var barBuilder = new StringBuilder();
        for (int i = 0; i < greenBlocks; i++) barBuilder.Append("🟩");
        for (int i = 0; i < redBlocks; i++) barBuilder.Append("⬜"); // Nötr beyaz kare

        sb.AppendLine($"{barBuilder} {progressPercentText}");
        sb.AppendLine("─────────────────────────");

        // Bölüm 3: En Çok Harcanan Kategoriler
        var enYuksekGiderler = ozetIslemler
            .Where(i => i.Tur == "Gider")
            .GroupBy(i => i.Kategori?.Ad ?? "Diğer")
            .Select(g => new { Kategori = g.Key, Toplam = g.Sum(i => i.TutarTL) })
            .OrderByDescending(g => g.Toplam)
            .Take(3)
            .ToList();

        if (enYuksekGiderler.Any())
        {
            sb.AppendLine("🏷️ *EN ÇOK HARCANAN SEKTÖRLER*");
            int rank = 1;
            foreach (var g in enYuksekGiderler)
            {
                string medal = rank == 1 ? "🥇" : (rank == 2 ? "🥈" : "🥉");
                decimal pay = toplamGider > 0 ? (g.Toplam / toplamGider) * 100 : 0;
                sb.AppendLine($"{medal} *{g.Kategori}:* {g.Toplam:N2} ₺ _(%{pay:N1})_");
                rank++;
            }
            sb.AppendLine("─────────────────────────");
        }

        // Bölüm 4: Akıllı Finansal Analiz & Uyarılar
        sb.AppendLine("💡 *AKILLI FİNANSAL ANALİZ*");
        if (toplamGelir == 0 && toplamGider > 0)
        {
            sb.AppendLine("⚠️ *UYARI:* Bu dönemde hiçbir gelir girişi tespit edilmedi. Birikimlerinizden harcıyorsunuz.");
        }
        else if (netBakiye < 0)
        {
            decimal kayipOrani = (Math.Abs(netBakiye) / toplamGelir) * 100;
            sb.AppendLine($"⚠️ *DİKKAT:* Giderleriniz gelirlerinizi *%{kayipOrani:N1}* aştı. Acil olarak harcamalarınızı gözden geçirmelisiniz!");
        }
        else if (tasarrufOrani >= 50)
        {
            sb.AppendLine("🎉 *TEBRİKLER:* Mükemmel bir tasarruf oranı (%50+)! Bütçenizi harika yönetiyorsunuz.");
        }
        else if (tasarrufOrani >= 20)
        {
            sb.AppendLine("👍 *BAŞARILI:* Sağlıklı finansal hedeflerdesiniz (Tasarruf %20+). Birikimlerinizi yatırımlarla değerlendirebilirsiniz.");
        }
        else
        {
            sb.AppendLine("ℹ️ *TAVSİYE:* Tasarruf oranınız %20'nin altında kalmış. İsteklerinizi azaltıp ihtiyaçlarınıza odaklanabilirsiniz.");
        }

        // Kasa bakiye dağılımı (Önemli kasalardaki son durumlar)
        var kasalar = ozetIslemler
            .GroupBy(i => i.Kasa?.Ad ?? "Bilinmeyen Kasa")
            .Select(g => new
            {
                Kasa = g.Key,
                Net = g.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL) - g.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL)
            })
            .Where(k => Math.Abs(k.Net) > 0)
            .OrderByDescending(k => k.Net)
            .Take(3)
            .ToList();

        if (kasalar.Any())
        {
            sb.AppendLine("");
            sb.AppendLine("💳 *Kasa İşlem Dengeleri (Top 3):*");
            foreach (var k in kasalar)
            {
                string icon = k.Net >= 0 ? "📈" : "📉";
                sb.AppendLine($"{icon} _{k.Kasa}:_ {k.Net:N2} ₺");
            }
        }

        sb.AppendLine("─────────────────────────");
        sb.Append("💼 _Zeytech Gelir Gider Takip Sistemi_");

        return sb.ToString();
    }
}
