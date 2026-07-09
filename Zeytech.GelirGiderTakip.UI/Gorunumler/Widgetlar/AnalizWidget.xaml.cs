using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class AnalizWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;

    public AnalizWidget()
    {
        InitializeComponent();
    }

    public AnalizWidget(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;

        if (Application.Current is App app && app.ServiceProvider != null)
        {
            _dbContext = app.ServiceProvider.GetRequiredService<FinansDbBaglami>();
            VerileriYukle();
        }
    }

    public void VerileriYukle()
    {
        if (_dbContext == null) return;

        try
        {
            var bugun = DateTime.Today;
            var baslangic = new DateTime(bugun.Year, bugun.Month, 1);
            var bitis = baslangic.AddMonths(1).AddDays(-1);

            // Bu ayki tüm işlemler
            var buAykiIslemler = _dbContext.Islemler
                .Include(i => i.Kategori)
                .Where(i => i.OlusturanId == _kullaniciId && i.IslemTarihi >= baslangic && i.IslemTarihi <= bitis)
                .ToList();

            // Gelir & Gider Toplamları
            decimal gelir = buAykiIslemler.Where(i => i.Tur == "Gelir").Sum(i => i.TutarTL);
            decimal gider = buAykiIslemler.Where(i => i.Tur == "Gider").Sum(i => i.TutarTL);

            // 1. Tasarruf Oranı
            double tasarrufOrani = 0;
            if (gelir > 0)
            {
                tasarrufOrani = (double)((gelir - gider) / gelir) * 100;
                tasarrufOrani = Math.Max(0, Math.Min(100, tasarrufOrani)); // Sınırla
            }
            TasarrufOraniText.Text = $"%{tasarrufOrani:N0}";
            TasarrufProgress.Value = tasarrufOrani;

            // 2. En Çok Harcanan Kategori
            var enCokKategori = buAykiIslemler
                .Where(i => i.Tur == "Gider" && i.Kategori != null)
                .GroupBy(i => i.Kategori!.Ad)
                .Select(g => new { Kategori = g.Key, Toplam = g.Sum(i => i.TutarTL) })
                .OrderByDescending(x => x.Toplam)
                .FirstOrDefault();

            EnCokHarcananText.Text = enCokKategori != null 
                ? $"{enCokKategori.Kategori} ({enCokKategori.Toplam:N0} ₺)"
                : "-";

            // 3. Günlük Ortalama Gider
            int gunSayisi = bugun.Day;
            decimal gunlukOrtalama = gunSayisi > 0 ? gider / gunSayisi : 0;
            GunlukOrtalamaText.Text = $"{gunlukOrtalama:N0} ₺ / gün";

            // 4. En Büyük Gider
            var enBuyukGider = buAykiIslemler
                .Where(i => i.Tur == "Gider")
                .OrderByDescending(i => i.TutarTL)
                .FirstOrDefault();

            EnBuyukGiderText.Text = enBuyukGider != null 
                ? $"{enBuyukGider.TutarTL:N0} ₺ ({enBuyukGider.Kategori?.Ad ?? "Bilinmeyen"})"
                : "0 ₺";
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "AnalizWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Card_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            var parent = Window.GetWindow(this) as AnaPencere;
            parent?.Yonlendir("GelismisAnaliz");
        }
    }
}
