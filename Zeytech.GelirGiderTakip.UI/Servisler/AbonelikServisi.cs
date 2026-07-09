using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Microsoft.EntityFrameworkCore;

namespace Zeytech.GelirGiderTakip.UI.Servisler;

public class AbonelikServisi
{
    private readonly IServiceProvider _serviceProvider;

    public AbonelikServisi(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void OtomatikAbonelikIslemleriniCalistir()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<FinansDbBaglami>();

            var bugun = DateTime.Now.Date;

            // Vadesi gelmiş veya geçmiş aktif abonelikleri bul
            var abonelikler = dbContext.Abonelikler
                .Where(a => a.Aktifmi && a.SonrakiOdemeTarihi.Date <= bugun)
                .ToList();

            if (!abonelikler.Any()) return;

            Log.Information($"{abonelikler.Count} adet vadesi gelmiş abonelik işlemi çalıştırılacak.");

            // Para birimlerini ve en son kurları hafızaya alarak N+1 sorgu problemini engelliyoruz.
            var paraBirimleriDict = dbContext.ParaBirimleri.AsNoTracking().ToDictionary(p => p.Id, p => p);
            var sonKurlarDict = dbContext.DovizKurlari
                .AsNoTracking()
                .ToList()
                .GroupBy(k => k.ParaBirimiKodu)
                .Select(g => g.OrderByDescending(k => k.Tarih).FirstOrDefault())
                .Where(k => k != null)
                .ToDictionary(k => k!.ParaBirimiKodu, k => k);

            foreach (var abonelik in abonelikler)
            {
                if (abonelik.PeriyotGun <= 0)
                {
                    Log.Warning($"Abonelik '{abonelik.Ad}' geçersiz periyot gününe sahip ({abonelik.PeriyotGun}). Atlanıyor.");
                    continue;
                }

                // Döviz kurunu bul (eğer TRY değilse)
                decimal tutarTL = abonelik.Tutar;
                paraBirimleriDict.TryGetValue(abonelik.ParaBirimiId, out var paraBirimi);
                
                if (paraBirimi != null && paraBirimi.Kod != "TRY")
                {
                    if (sonKurlarDict.TryGetValue(paraBirimi.Kod, out var sonKur))
                    {
                        tutarTL = abonelik.Tutar * sonKur.Kur;
                    }
                }

                // Kaç periyot geçtiğini hesapla (geçmiş ödemeleri de oluşturmak için)
                while (abonelik.SonrakiOdemeTarihi.Date <= bugun)
                {
                    var yeniIslem = new Islem
                    {
                        Tur = "Gider",
                        Tutar = abonelik.Tutar,
                        TutarTL = tutarTL,
                        ParaBirimiId = abonelik.ParaBirimiId,
                        KategoriId = abonelik.KategoriId,
                        KasaId = abonelik.KasaId,
                        IslemTarihi = abonelik.SonrakiOdemeTarihi, // İşlemin ait olduğu gün
                        OlusturmaTarihi = DateTime.Now,
                        Aciklama = $"Abonelik Ödemesi: {abonelik.Ad}",
                        OlusturanId = abonelik.OlusturanId
                    };

                    dbContext.Islemler.Add(yeniIslem);
                    Log.Information($"Abonelik işlemi eklendi: {abonelik.Ad} ({yeniIslem.IslemTarihi:dd.MM.yyyy})");

                    // Sonraki ödeme tarihini periyot kadar ileri al
                    abonelik.SonrakiOdemeTarihi = abonelik.SonrakiOdemeTarihi.AddDays(abonelik.PeriyotGun);
                }
                
                dbContext.Abonelikler.Update(abonelik);
            }

            dbContext.SaveChanges();
            Log.Information("Otomatik abonelik işlemleri başarıyla tamamlandı.");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Otomatik abonelik işlemleri çalıştırılırken hata oluştu.");
        }
    }
}
