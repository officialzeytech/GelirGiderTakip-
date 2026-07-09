using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Zeytech.GelirGiderTakip.Veri.Baglam;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;
using Zeytech.GelirGiderTakip.Raporlar.Servisler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Zeytech.GelirGiderTakip.UI.Yardimcilar;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler;

public partial class ExcelAktarimPenceresi : Window
{
    private readonly FinansDbBaglami _dbContext;
    private readonly int _kullaniciId;
    private readonly ExcelAktarimServisi _aktarimServisi;
    private readonly Action? _yenilemeCallback;

    private List<AktarimSatiri> _oncekiOkumaSatirlari = new();

    public ExcelAktarimPenceresi(int kullaniciId, Action? yenilemeCallback = null)
    {
        InitializeComponent();
        _kullaniciId      = kullaniciId;
        _yenilemeCallback = yenilemeCallback;
        _dbContext        = ((App)Application.Current).ServiceProvider!
                                .GetRequiredService<FinansDbBaglami>();
        _aktarimServisi   = new ExcelAktarimServisi();
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  DOSYA SEÇ
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void DosyaSec_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title  = "İçe Aktarılacak Excel Dosyasını Seçin",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        if (dialog.ShowDialog() != true) return;

        DosyaYoluTextBlock.Text = dialog.FileName;
        OnizlemeyiHazirla(dialog.FileName);
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  ÖNİZLEME
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void OnizlemeyiHazirla(string dosyaYolu)
    {
        try
        {
            var sonuc = _aktarimServisi.DosyadanOku(dosyaYolu);

            if (!sonuc.Basarili && sonuc.Satirlar.Count == 0)
            {
                UIYardimcisi.HataGoster(string.Join("\n", sonuc.Hatalar), "Dosya Okunamadı");
                return;
            }

            // Zaten mevcut işlemleri bul (daha katı eşleştirme: id veya tarih + tutar + tür + kategori + kasa + aciklama)
            var mevcutIslemler = _dbContext.Islemler
                .Where(i => i.OlusturanId == _kullaniciId)
                .Include(i => i.Kategori)
                .Include(i => i.Kasa)
                .Select(i => new { 
                    i.Id,
                    i.IslemTarihi, 
                    i.Tutar, 
                    i.Tur, 
                    KategoriAdi = i.Kategori.Ad, 
                    KasaAdi = i.Kasa.Ad,
                    i.Aciklama
                })
                .ToList();

            // Excel içindeki mükerrer satırları gruplayarak tekilleştir
            var tekilSatirlar = sonuc.Satirlar
                .GroupBy(s => new { s.IslemId, s.IslemTarihi.Date, s.Tutar, s.Tur, s.KategoriAdi, s.KasaAdi, s.Aciklama })
                .Select(g => g.First())
                .ToList();

            var yeniSatirlar = tekilSatirlar
                .Where(s => 
                {
                    if (s.IslemId.HasValue)
                    {
                        return !mevcutIslemler.Any(m => m.Id == s.IslemId.Value);
                    }
                    else
                    {
                        return !mevcutIslemler.Any(m =>
                            m.IslemTarihi.Date == s.IslemTarihi.Date &&
                            m.Tutar == s.Tutar &&
                            m.Tur   == s.Tur &&
                            m.KategoriAdi == s.KategoriAdi &&
                            m.KasaAdi == s.KasaAdi &&
                            m.Aciklama == s.Aciklama);
                    }
                })
                .ToList();

            int atlananSayisi = sonuc.Satirlar.Count - yeniSatirlar.Count;
            _oncekiOkumaSatirlari = yeniSatirlar;

            // Özet güncelle
            ToplamIslemSayisiText.Text = yeniSatirlar.Count.ToString();
            HataSayisiText.Text        = sonuc.Hatalar.Count.ToString();
            AtlananSayisiText.Text     = atlananSayisi.ToString();

            // Hata listesi
            if (sonuc.Hatalar.Any())
            {
                HatalarListesi.ItemsSource = sonuc.Hatalar;
                HatalarBorder.Visibility   = Visibility.Visible;
            }
            else
            {
                HatalarBorder.Visibility = Visibility.Collapsed;
            }

            // Önizleme tablosu
            OnizlemeDataGrid.ItemsSource = yeniSatirlar;

            // Bölümleri göster
            OnizlemeBorder.Visibility   = Visibility.Visible;
            AktarimButonBorder.Visibility = yeniSatirlar.Count > 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (yeniSatirlar.Count == 0)
            {
                UIYardimcisi.BilgiGoster($"Dosyadaki {sonuc.Satirlar.Count} işlem zaten veritabanında mevcut. Aktarılacak yeni kayıt bulunamadı.");
            }
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Dosya okunurken hata oluştu:\n{ex.Message}");
        }
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  AKTARıM
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private async void AktarButonu_Click(object sender, RoutedEventArgs e)
    {
        if (_oncekiOkumaSatirlari.Count == 0) return;

        bool onay = UIYardimcisi.SoruSor($"{_oncekiOkumaSatirlari.Count} işlem veritabanına aktarılacak.\nDevam etmek istiyor musunuz?", "Aktarımı Onayla");

        if (!onay) return;

        try
        {
            AktarButonu.IsEnabled = false;
            YukleniyorKatmani.Visibility = Visibility.Visible;

            int basarili = 0, hatali = 0;
            var satirSonuclari = new List<string>();

            var islemler = _oncekiOkumaSatirlari.ToList();

            await Task.Run(async () =>
            {
                using var scope = ((App)Application.Current).ServiceProvider!.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<FinansDbBaglami>();

                // Kategorileri, kasaları ve para birimlerini önbellekle (sorgu sayısını azaltmak için)
                var adminId = dbContext.Kullanicilar.Any() ? dbContext.Kullanicilar.Min(u => u.Id) : 1;
                var kategorilerCache = await dbContext.Kategoriler.Where(k => k.OlusturanId == _kullaniciId || k.OlusturanId == adminId).ToListAsync();
                var kasalarCache = await dbContext.Kasalar.Where(k => k.Aktifmi && k.OlusturanId == _kullaniciId).ToListAsync();
                var paraBirimleriCache = await dbContext.ParaBirimleri.ToListAsync();

                using var transaction = await dbContext.Database.BeginTransactionAsync();
                try
                {
                    foreach (var satir in islemler)
                    {
                        try
                        {
                            bool isKesinti = false;
                            string upperDesc = satir.Aciklama?.ToUpperInvariant() ?? "";
                            if (upperDesc.Contains("FAİZ") || upperDesc.Contains("FAIZ") || 
                                upperDesc.Contains("GECİKME") || upperDesc.Contains("GECIKME") ||
                                upperDesc.Contains("KKDF") || upperDesc.Contains("BSMV") || 
                                upperDesc.Contains("HAVALE") || upperDesc.Contains("EFT") || 
                                upperDesc.Contains("İŞLETİM") || upperDesc.Contains("ISLETIM") || 
                                upperDesc.Contains("ÜCRET") || upperDesc.Contains("UCRET") ||
                                upperDesc.Contains("VERGİ") || upperDesc.Contains("VERGI"))
                            {
                                isKesinti = true;
                            }

                            string kategoriAdi = isKesinti ? "Banka Kesintileri" : satir.KategoriAdi;

                            // Kategori bul veya oluştur
                            var kategori = kategorilerCache
                                .FirstOrDefault(k => k.Ad == kategoriAdi && k.Tur == satir.Tur);

                            if (kategori == null)
                            {
                                kategori = new Kategori
                                {
                                    Ad          = kategoriAdi,
                                    Tur         = satir.Tur,
                                    Aktifmi     = true,
                                    OlusturanId = _kullaniciId,
                                    OlusturmaTarihi = DateTime.Now
                                };
                                dbContext.Kategoriler.Add(kategori);
                                await dbContext.SaveChangesAsync(); // ID üretilmesi için kaydet
                                kategorilerCache.Add(kategori);     // Önbelleğe ekle
                            }

                            // Kasa bul veya oluştur
                            var kasa = kasalarCache
                                .FirstOrDefault(k => k.Ad == satir.KasaAdi);

                            if (kasa == null)
                            {
                                string tahminEdilenTur = "Vadesiz Banka Hesabı";
                                string lowerAd = satir.KasaAdi.ToLower();
                                if (lowerAd.Contains("nakit") || lowerAd.Contains("cüzdan") || lowerAd.Contains("cep"))
                                    tahminEdilenTur = "Nakit / Cüzdan";
                                else if (lowerAd.Contains("kart") || lowerAd.Contains("kredi"))
                                    tahminEdilenTur = "Kredi Kartı";
                                else if (lowerAd.Contains("mevduat") || lowerAd.Contains("vadeli"))
                                    tahminEdilenTur = "Vadeli Mevduat Hesabı";
                                else if (lowerAd.Contains("yatırım"))
                                    tahminEdilenTur = "Yatırım Hesabı";
                                else if (lowerAd.Contains("altın") || lowerAd.Contains("sarraf"))
                                    tahminEdilenTur = "Altın Hesabı";
                                else if (lowerAd.Contains("kripto") || lowerAd.Contains("binance") || lowerAd.Contains("btc") || lowerAd.Contains("eth"))
                                    tahminEdilenTur = "Kripto Cüzdan";
                                else if (lowerAd.Contains("kumbar"))
                                    tahminEdilenTur = "Kumbara";

                                kasa = new Kasa
                                {
                                    Ad          = satir.KasaAdi,
                                    Turu        = tahminEdilenTur,
                                    Aktifmi     = true,
                                    OlusturanId = _kullaniciId,
                                    OlusturmaTarihi = DateTime.Now
                                };
                                dbContext.Kasalar.Add(kasa);
                                await dbContext.SaveChangesAsync(); // ID üretilmesi için kaydet
                                kasalarCache.Add(kasa);             // Önbelleğe ekle
                            }

                            // Para birimi bul
                            var paraBirimi = paraBirimleriCache
                                .FirstOrDefault(p => p.Kod == satir.ParaBirimiKodu)
                                ?? paraBirimleriCache.FirstOrDefault(p => p.Kod == "TRY")
                                ?? paraBirimleriCache.First();

                            decimal tutarTL = satir.TutarTL;
                            if (tutarTL == 0 || paraBirimi.Kod == "TRY")
                                tutarTL = satir.Tutar;

                            var islem = new Islem
                            {
                                Tur            = satir.Tur,
                                KategoriId     = kategori.Id,
                                KasaId         = kasa.Id,
                                ParaBirimiId   = paraBirimi.Id,
                                Tutar          = satir.Tutar,
                                TutarTL        = tutarTL,
                                IslemTarihi    = satir.IslemTarihi,
                                Aciklama       = satir.Aciklama,
                                IsBankaKesintisi = isKesinti,
                                OlusturanId    = _kullaniciId,
                                OlusturmaTarihi = DateTime.Now
                            };

                            dbContext.Islemler.Add(islem);
                            basarili++;
                        }
                        catch (Exception ex)
                        {
                            hatali++;
                            satirSonuclari.Add($"Satır {satir.ExcelSatirNo}: {ex.Message}");
                        }
                    }

                    // Tüm işlemleri tek bir veritabanı işleminde (batch) kaydet!
                    if (basarili > 0)
                    {
                        await dbContext.SaveChangesAsync();
                    }
                    await transaction.CommitAsync();
                }
                catch (Exception txEx)
                {
                    await transaction.RollbackAsync();
                    basarili = 0;
                    hatali = islemler.Count;
                    satirSonuclari.Add($"Veritabanı tranzaksiyon hatası: {txEx.Message}");
                }
            });

            // Sonuç
            string mesaj = $"✅ {basarili} işlem başarıyla aktarıldı.";
            if (hatali > 0)
                mesaj += $"\n⚠️ {hatali} işlem aktarılamadı:\n" + string.Join("\n", satirSonuclari);

            if (hatali == 0)
            {
                UIYardimcisi.BasariGoster(mesaj);
            }
            else
            {
                UIYardimcisi.HataGoster(mesaj, "Aktarım Kısmen Tamamlandı");
            }

            // Ana pencereyi yenile
            _yenilemeCallback?.Invoke();

            if (hatali == 0) this.Close();
        }
        catch (Exception ex)
        {
            UIYardimcisi.HataGoster($"Aktarım sırasında hata oluştu:\n{ex.Message}");
        }
        finally
        {
            AktarButonu.IsEnabled = true;
            YukleniyorKatmani.Visibility = Visibility.Collapsed;
        }
    }

    private void GeriButonu_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void TamEkranButonu_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            this.DragMove();
    }
}

