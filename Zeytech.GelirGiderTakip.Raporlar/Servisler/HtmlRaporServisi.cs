using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.Raporlar.Servisler;

public class HtmlRaporServisi
{
    public void IslemRaporuOlustur(
        List<Islem> islemler,
        string dosyaYolu,
        string? logoYolu = null,
        string raporlayanKullanici = "Bilinmiyor",
        DateTime? baslangicTarihi = null,
        DateTime? bitisTarihi = null,
        string sablonAdi = "Modern Kurumsal")
    {
        // Temiz veriler (Transferler hariç)
        var ozetIslemler = islemler
            .Where(i => i.Tur != "Transfer" && (i.Kategori == null || i.Kategori.Ad != "Kasa Transferi"))
            .ToList();

        var toplamGelir = ozetIslemler.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL);
        var toplamGider = ozetIslemler.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL);
        var netTutar = toplamGelir - toplamGider;

        var tarihBilgisi = "Tüm Zamanlar";
        if (baslangicTarihi.HasValue && bitisTarihi.HasValue)
            tarihBilgisi = $"{baslangicTarihi.Value:dd.MM.yyyy} - {bitisTarihi.Value:dd.MM.yyyy}";
        else if (baslangicTarihi.HasValue)
            tarihBilgisi = $"{baslangicTarihi.Value:dd.MM.yyyy} ve sonrası";
        else if (bitisTarihi.HasValue)
            tarihBilgisi = $"{bitisTarihi.Value:dd.MM.yyyy} ve öncesi";

        var logoBase64 = "";
        if (!string.IsNullOrEmpty(logoYolu) && File.Exists(logoYolu))
        {
            try
            {
                var bytes = File.ReadAllBytes(logoYolu);
                logoBase64 = "data:image/" + Path.GetExtension(logoYolu).Replace(".", "") + ";base64," + Convert.ToBase64String(bytes);
            }
            catch { }
        }

        var kultur = new System.Globalization.CultureInfo("tr-TR");
        var tarihMetni = DateTime.Now.ToString("dd.MM.yyyy HH:mm", kultur);

        // İşlem Satırları Hazırlama
        var islemSatirlariBuilder = new StringBuilder();
        foreach (var islem in islemler.OrderByDescending(i => i.IslemTarihi).ThenByDescending(i => i.OlusturmaTarihi))
        {
            var badgeClass = islem.Tur == "Gelir" ? "inc" : (islem.Tur == "Gider" ? "exp" : "trn");
            var sembol = islem.ParaBirimi?.Sembol ?? islem.ParaBirimi?.Kod ?? "₺";

            islemSatirlariBuilder.Append($@"
            <tr>
                <td>{islem.IslemTarihi:dd.MM.yyyy}</td>
                <td><span class=""badge {badgeClass}"">{islem.Tur}</span></td>
                <td><b>{islem.Kategori?.Ad ?? "-"}</b></td>
                <td>{islem.Kasa?.Ad ?? "-"}</td>
                <td class=""tr"">{islem.Tutar:N2} {sembol}</td>
                <td class=""tr fw"">{islem.TutarTL:N2} ₺</td>
                <td class=""dim"">{islem.Aciklama ?? "-"}</td>
            </tr>");
        }

        // Akıllı İstatistikler
        decimal tasarrufOrani = 0;
        if (toplamGelir > 0)
        {
            tasarrufOrani = (netTutar / toplamGelir) * 100;
        }
        if (tasarrufOrani < 0) tasarrufOrani = 0;

        double gunSayisi = 1;
        if (islemler.Count > 0)
        {
            var minTarih = islemler.Min(i => i.IslemTarihi);
            var maxTarih = islemler.Max(i => i.IslemTarihi);
            gunSayisi = Math.Max(1, (maxTarih.Date - minTarih.Date).TotalDays + 1);
        }
        decimal gunlukOrtalamaGider = toplamGider / (decimal)gunSayisi;

        // Kategori bazlı en yüksek giderler & progress barlar
        var enYuksekGiderler = ozetIslemler
            .Where(i => i.Tur == "Gider")
            .GroupBy(i => i.Kategori?.Ad ?? "Diğer")
            .Select(g => new { Kategori = g.Key, Toplam = g.Sum(i => i.TutarTL) })
            .OrderByDescending(g => g.Toplam)
            .Take(5)
            .ToList();

        var kategoriSatirlariBuilder = new StringBuilder();
        int rank = 1;
        foreach (var g in enYuksekGiderler)
        {
            decimal pay = toplamGider > 0 ? (g.Toplam / toplamGider) * 100 : 0;
            int cIndex = rank > 5 ? 5 : rank;
            kategoriSatirlariBuilder.Append($@"
                <div class=""cat-item"">
                    <div class=""cat-meta""><span class=""cat-name"">{g.Kategori}</span><span class=""cat-val"">{g.Toplam:N0} ₺ (%{pay:N0})</span></div>
                    <div class=""cat-track""><div class=""cat-fill c{cIndex}"" style=""width:{pay:F1}%;""></div></div>
                </div>");
            rank++;
        }

        var logoImgTag = !string.IsNullOrEmpty(logoBase64)
            ? $"<img src=\"{logoBase64}\" class=\"logo-img\" />"
            : "<div class=\"logo-box\">💼</div>";

        var html = GetSablon()
            .Replace("{{LogoImgTag}}", logoImgTag)
            .Replace("{{TarihBilgisi}}", tarihBilgisi)
            .Replace("{{RaporlayanKullanici}}", raporlayanKullanici)
            .Replace("{{RaporTarihi}}", tarihMetni)
            .Replace("{{ToplamKayit}}", islemler.Count.ToString())
            .Replace("{{ToplamGelir}}", toplamGelir.ToString("N2"))
            .Replace("{{ToplamGider}}", toplamGider.ToString("N2"))
            .Replace("{{NetBakiye}}", Math.Abs(netTutar).ToString("N2"))
            .Replace("{{NetBakiyeRenkCode}}", netTutar >= 0 ? "#059669" : "#dc2626")
            .Replace("{{NetBakiyeRenk}}", netTutar >= 0 ? "card-green" : "card-red")
            .Replace("{{NetBakiyeIsaret}}", netTutar >= 0 ? "+" : "-")
            .Replace("{{TasarrufOrani}}", tasarrufOrani.ToString("N1"))
            .Replace("{{TasarrufOraniBarWidth}}", tasarrufOrani.ToString("F1", System.Globalization.CultureInfo.InvariantCulture))
            .Replace("{{GunlukOrtalamaGider}}", gunlukOrtalamaGider.ToString("N2"))
            .Replace("{{CategoryProgressList}}", kategoriSatirlariBuilder.ToString())
            .Replace("{{IslemSatirlari}}", islemSatirlariBuilder.ToString());

        File.WriteAllText(dosyaYolu, html, Encoding.UTF8);
    }

    private string GetSablon()
    {
        return """
<!DOCTYPE html>
<html lang="tr">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width">
<title>ZEYTECH — Finansal Rapor</title>
<style>
/* ── FONT ─────────────────────────────────────────────────── */
@import url('https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700;800;900&display=swap');

/* ── BASKIDA SAYFA BOYUTU: kenar boşluksuz tam A4 ─────────── */
@page { size: A4 portrait; margin: 0; }

/* ── EKRAN: kağıt görünümü ────────────────────────────────── */
html { background: #8090a0; min-height: 100%; }
body {
    margin: 0;
    padding: 20px 0 40px;
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 20px;
    background: transparent;
    font-family: 'Inter', Arial, Helvetica, sans-serif;
}

/* ── A4 SAYFA KABI ──────────────────────────────────────── */
.page {
    width: 21cm;
    min-height: 29.7cm;
    background: #fff;
    box-shadow: 0 3px 6px rgba(0,0,0,.14), 0 12px 40px rgba(0,0,0,.22);
    display: flex;
    flex-direction: column;
    box-sizing: border-box;
    -webkit-print-color-adjust: exact;
    print-color-adjust: exact;
}

/* ── YAZDIR BUTONU ─────────────────────────────────────────── */
.btn-print {
    position: fixed; bottom: 24px; right: 24px; z-index: 9999;
    background: #10b981; color: #fff; border: none;
    padding: 11px 22px; border-radius: 10px;
    font-family: inherit; font-size: 13px; font-weight: 700; cursor: pointer;
    box-shadow: 0 4px 14px rgba(16,185,129,.45);
}
.btn-print:hover { background: #059669; }

/* ── BASKI MODU ──────────────────────────────────────────── */
@media print {
    html    { background: #fff !important; padding: 0; margin: 0; }
    body    { padding: 0; margin: 0; display: block; background: #fff !important; }
    .page   { box-shadow: none; width: 21cm; min-height: 29.7cm; }
    .btn-print { display: none !important; }
    * {
        -webkit-print-color-adjust: exact !important;
        print-color-adjust: exact !important;
        color-adjust: exact !important;
    }
    .hdr, .logo-box, .kpi::before, .kpi,
    .badge, .bar-fill, .cat-fill, .panel-dot,
    thead th, .footer, .period-chip {
        -webkit-print-color-adjust: exact !important;
        print-color-adjust: exact !important;
    }
    .kpi-grid, .analytics-row { page-break-inside: avoid; }
    tbody tr { page-break-inside: avoid; }
}

/* ── HEADER ─────────────────────────────────────────────────── */
.hdr {
    background: linear-gradient(130deg, #0f172a 0%, #1e3a5f 60%, #0f4c75 100%);
    -webkit-print-color-adjust: exact;
    print-color-adjust: exact;
    padding: .7cm 1.2cm .7cm 1.2cm;
    display: flex;
    justify-content: space-between;
    align-items: center;
    flex-shrink: 0;
}
.logo-zone { display: flex; align-items: center; gap: .4cm; }
.logo-box {
    width: 1.6cm; height: 1.6cm; border-radius: .35cm;
    background: linear-gradient(135deg, #10b981, #059669);
    -webkit-print-color-adjust: exact; print-color-adjust: exact;
    display: flex; align-items: center; justify-content: center;
    font-size: 22px; flex-shrink: 0;
    box-shadow: 0 4px 12px rgba(16,185,129,.40);
}
.logo-img { max-height: 1.6cm; max-width: 5.5cm; border-radius: .3cm; }
.hdr-title { font-size: 17pt; font-weight: 900; color: #fff; letter-spacing: -.3px; line-height: 1.1; }
.hdr-sub   { font-size: 7pt; font-weight: 500; color: #94a3b8; text-transform: uppercase; letter-spacing: 1.6px; margin-top: .08cm; }
.hdr-right { text-align: right; }
.period-chip {
    display: inline-block;
    background: rgba(16,185,129,.18);
    -webkit-print-color-adjust: exact; print-color-adjust: exact;
    border: 1px solid rgba(16,185,129,.45);
    color: #6ee7b7; padding: .1cm .38cm; border-radius: 99px;
    font-size: 8pt; font-weight: 700; margin-bottom: .18cm;
}
.meta { font-size: 7.5pt; color: #64748b; line-height: 1.6; }
.meta b { color: #94a3b8; font-weight: 600; }

/* ── GÖVDE ──────────────────────────────────────────────────── */
.body {
    padding: .5cm 1.2cm .6cm 1.2cm;
    flex: 1;
    display: flex;
    flex-direction: column;
    gap: .35cm;
}

/* ── BÖLÜM BAŞLIĞI ──────────────────────────────────────────── */
.sec-ttl {
    font-size: 7.5pt; font-weight: 800; color: #0f172a;
    text-transform: uppercase; letter-spacing: .7px;
    display: flex; align-items: center; gap: .25cm;
    margin-bottom: -.1cm;
}
.sec-ttl::after { content:''; flex:1; height:1px; background:#e2e8f0; }

/* ── KPI KARTLARI ───────────────────────────────────────────── */
.kpi-grid {
    display: grid;
    grid-template-columns: repeat(4,1fr);
    gap: .28cm;
}
.kpi {
    border: 1px solid #e2e8f0; border-radius: .28cm;
    padding: .35cm .4cm .3cm;
    background: #fff;
    position: relative; overflow: hidden;
    -webkit-print-color-adjust: exact; print-color-adjust: exact;
}
.kpi::before {
    content:''; position:absolute; top:0; left:0; right:0; height:.18cm;
    -webkit-print-color-adjust: exact; print-color-adjust: exact;
}
.kpi.blue::before   { background: linear-gradient(90deg,#3b82f6,#60a5fa); }
.kpi.green::before  { background: linear-gradient(90deg,#10b981,#34d399); }
.kpi.red::before    { background: linear-gradient(90deg,#ef4444,#f87171); }
.kpi.purple::before { background: linear-gradient(90deg,#8b5cf6,#a78bfa); }
.kpi-ico  { font-size: 16px; display:block; margin-bottom:.15cm; }
.kpi-lbl  { font-size: 6.5pt; font-weight: 700; color: #64748b; text-transform: uppercase; letter-spacing: .5px; }
.kpi-val  { font-size: 13pt; font-weight: 900; color: #0f172a; margin-top: .1cm; letter-spacing: -.3px; line-height:1.1; }
.kpi.green .kpi-val { color: #059669; }
.kpi.red   .kpi-val { color: #dc2626; }
.kpi.purple .kpi-val{ color: #7c3aed; }
.kpi-hint { font-size: 6.5pt; color: #94a3b8; margin-top: .1cm; }

/* ── PANEL ──────────────────────────────────────────────────── */
.panel {
    background: #f8fafc;
    -webkit-print-color-adjust: exact; print-color-adjust: exact;
    border: 1px solid #e2e8f0; border-radius: .28cm;
    padding: .38cm .42cm;
}
.panel-hdr { display:flex; align-items:center; gap:.22cm; margin-bottom:.25cm; }
.panel-dot {
    width:.22cm; height:.22cm; border-radius:50%; flex-shrink:0;
    -webkit-print-color-adjust: exact; print-color-adjust: exact;
}
.panel-ttl { font-size:7pt; font-weight:800; color:#0f172a; text-transform:uppercase; letter-spacing:.5px; }

/* ── ANALİTİK SATIRI ────────────────────────────────────────── */
.analytics-row {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: .28cm;
}

/* ── TASARRUF ───────────────────────────────────────────────── */
.sav-row   { display:flex; justify-content:space-between; align-items:baseline; margin-bottom:.2cm; }
.sav-lbl   { font-size:8.5pt; font-weight:600; color:#334155; }
.sav-pct   { font-size:16pt; font-weight:900; color:#10b981; }
.bar-track {
    height:.28cm; background:#e2e8f0; border-radius:99px; overflow:hidden; margin-bottom:.18cm;
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
}
.bar-fill  {
    height:100%; border-radius:99px;
    background: linear-gradient(90deg,#3b82f6,#10b981);
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
}
.bar-hint  { font-size:7pt; color:#94a3b8; }

.stat-pair { display:flex; gap:.2cm; margin-top:.22cm; }
.stat-box {
    flex:1; display:flex; align-items:center; gap:.22cm;
    background:#fff; border:1px solid #e2e8f0; border-radius:.22cm;
    padding:.22cm .28cm;
}
.stat-ico  { font-size:16px; }
.stat-lbl  { font-size:6.5pt; color:#64748b; font-weight:500; }
.stat-val  { font-size:8.5pt; font-weight:800; color:#0f172a; }

/* ── KATEGORİ BARLARI ───────────────────────────────────────── */
.cat-item  { margin-bottom:.24cm; }
.cat-item:last-child { margin-bottom:0; }
.cat-meta  { display:flex; justify-content:space-between; font-size:7pt; margin-bottom:.1cm; }
.cat-name  { font-weight:600; color:#334155; }
.cat-val   { font-weight:700; color:#0f172a; }
.cat-track {
    height:.18cm; background:#e2e8f0; border-radius:99px;
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
}
.cat-fill  {
    height:100%; border-radius:99px;
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
}
.c1{background:linear-gradient(90deg,#ef4444,#f87171);}
.c2{background:linear-gradient(90deg,#f59e0b,#fbbf24);}
.c3{background:linear-gradient(90deg,#8b5cf6,#a78bfa);}
.c4{background:linear-gradient(90deg,#3b82f6,#60a5fa);}
.c5{background:linear-gradient(90deg,#ec4899,#f9a8d4);}

/* ── TABLO ──────────────────────────────────────────────────── */
.tbl-wrap { border:1px solid #e2e8f0; border-radius:.28cm; overflow:hidden; }
table { width:100%; border-collapse:collapse; font-size:7.5pt; }
thead th {
    background:#f1f5f9;
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
    color:#475569; font-weight:700;
    padding:.22cm .25cm;
    border-bottom:1.5px solid #e2e8f0;
    text-transform:uppercase; font-size:6.5pt; letter-spacing:.5px;
    white-space:nowrap;
}
tbody td {
    padding:.18cm .25cm;
    border-bottom:1px solid #f1f5f9;
    color:#334155; vertical-align:middle;
}
tbody tr:last-child td { border-bottom:none; }
tbody tr:nth-child(even) td {
    background:#fafbfc;
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
}
.tr  { text-align:right; }
.fw  { font-weight:700; color:#0f172a; }
.dim { color:#94a3b8; font-size:7pt; }

.badge {
    display:inline-flex; align-items:center; gap:.1cm;
    padding:.07cm .22cm; border-radius:99px;
    font-size:6.5pt; font-weight:700; text-transform:uppercase; letter-spacing:.3px;
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
}
.badge::before { content:'●'; font-size:5px; }
.inc { background:#dcfce7; color:#15803d; }
.inc::before { color:#22c55e; }
.exp { background:#fee2e2; color:#b91c1c; }
.exp::before { color:#ef4444; }
.trn { background:#fef3c7; color:#b45309; }
.trn::before { color:#f59e0b; }

/* ── RAPOR FOOTER ────────────────────────────────────────────── */
.footer {
    border-top:1px solid #e2e8f0;
    background:#f8fafc;
    -webkit-print-color-adjust:exact; print-color-adjust:exact;
    padding:.28cm 1.2cm;
    display:flex; justify-content:space-between; align-items:center;
    font-size:7pt; color:#94a3b8;
    flex-shrink:0;
}
.footer-brand { font-weight:800; color:#475569; font-size:8.5pt; }
</style>
</head>
<body>

<button class="btn-print" onclick="window.print()">🖨️ Raporu Yazdır</button>

<!-- ═══════════ A4 SAYFA ═══════════ -->
<div class="page">

    <!-- HEADER -->
    <div class="hdr">
        <div class="logo-zone">
            {{LogoImgTag}}
            <div>
                <div class="hdr-title">FİNANSAL RAPOR</div>
                <div class="hdr-sub">Zeytech Gelir &amp; Gider Analiz Sistemi</div>
            </div>
        </div>
        <div class="hdr-right">
            <div class="period-chip">📅 &nbsp;{{TarihBilgisi}}</div>
            <div class="meta">Hazırlayan: <b>{{RaporlayanKullanici}}</b></div>
            <div class="meta">Oluşturulma: <b>{{RaporTarihi}}</b></div>
        </div>
    </div>

    <!-- GÖVDE -->
    <div class="body">

        <!-- KPI KARTLARI -->
        <div class="kpi-grid">
            <div class="kpi blue">
                <span class="kpi-ico">📊</span>
                <div class="kpi-lbl">Toplam İşlem</div>
                <div class="kpi-val">{{ToplamKayit}}</div>
                <div class="kpi-hint">Dönem içi kayıt adedi</div>
            </div>
            <div class="kpi green">
                <span class="kpi-ico">📈</span>
                <div class="kpi-lbl">Toplam Gelir</div>
                <div class="kpi-val">+{{ToplamGelir}} ₺</div>
                <div class="kpi-hint">Dönem geliri</div>
            </div>
            <div class="kpi red">
                <span class="kpi-ico">📉</span>
                <div class="kpi-lbl">Toplam Gider</div>
                <div class="kpi-val">−{{ToplamGider}} ₺</div>
                <div class="kpi-hint">Toplam harcama</div>
            </div>
            <div class="kpi purple">
                <span class="kpi-ico">💰</span>
                <div class="kpi-lbl">Net Bakiye</div>
                <div class="kpi-val" style="color:{{NetBakiyeRenkCode}};">{{NetBakiyeIsaret}}{{NetBakiye}} ₺</div>
                <div class="kpi-hint">Dönem birikimi</div>
            </div>
        </div>

        <!-- ANALİTİK SATIR -->
        <div class="analytics-row">

            <!-- TASARRUF -->
            <div class="panel">
                <div class="panel-hdr">
                    <div class="panel-dot" style="background:#3b82f6;"></div>
                    <div class="panel-ttl">Tasarruf Performansı</div>
                </div>
                <div class="sav-row">
                    <div class="sav-lbl">Tasarruf Oranı</div>
                    <div class="sav-pct">%{{TasarrufOrani}}</div>
                </div>
                <div class="bar-track"><div class="bar-fill" style="width:{{TasarrufOraniBarWidth}};"></div></div>
                <div class="bar-hint">Tasarruf oranınız</div>
                <div class="stat-pair">
                    <div class="stat-box">
                        <div class="stat-ico">📆</div>
                        <div>
                            <div class="stat-lbl">Günlük Ort. Gider</div>
                            <div class="stat-val">{{GunlukOrtalamaGider}} ₺</div>
                        </div>
                    </div>
                    <div class="stat-box">
                        <div class="stat-ico">🏦</div>
                        <div>
                            <div class="stat-lbl">Net Bakiye</div>
                            <div class="stat-val" style="color:{{NetBakiyeRenkCode}};">{{NetBakiyeIsaret}}{{NetBakiye}} ₺</div>
                        </div>
                    </div>
                </div>
            </div>

            <!-- KATEGORİ BARLARI -->
            <div class="panel">
                <div class="panel-hdr">
                    <div class="panel-dot" style="background:#f59e0b;"></div>
                    <div class="panel-ttl">Harcama Dağılım Analizi</div>
                </div>
                {{CategoryProgressList}}
            </div>

        </div><!-- /analytics-row -->

        <!-- TABLO -->
        <div class="sec-ttl">İşlem Detayları</div>
        <div class="tbl-wrap">
            <table>
                <thead>
                    <tr>
                        <th>Tarih</th>
                        <th>Tür</th>
                        <th>Kategori</th>
                        <th>Kasa / Hesap</th>
                        <th class="tr">Tutar</th>
                        <th class="tr">TRY Karşılığı</th>
                        <th>Açıklama</th>
                    </tr>
                </thead>
                <tbody>
                    {{IslemSatirlari}}
                </tbody>
            </table>
        </div>

    </div><!-- /body -->

    <!-- FOOTER -->
    <div class="footer">
        <div>
            <div class="footer-brand">💼 Zeytech Gelir Gider Takip Sistemi</div>
            <div style="margin-top:2px;">Hazırlayan: <b style="color:#334155;">{{RaporlayanKullanici}}</b></div>
        </div>
        <div style="text-align:right;">
            <div>Rapor Tarihi: <b style="color:#334155;">{{RaporTarihi}}</b></div>
            <div style="margin-top:2px;">Aksi belirtilmedikçe tüm tutarlar TRY (₺) cinsindendir.</div>
        </div>
    </div>

</div><!-- /page -->

</body>
</html>
""";
    }
}
