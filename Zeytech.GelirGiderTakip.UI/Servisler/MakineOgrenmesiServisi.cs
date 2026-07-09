using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.ML;
using Microsoft.ML.Data;
using Serilog;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Servisler;

public class IslemEgitimVerisi
{
    public string Aciklama { get; set; } = string.Empty;
    public string KategoriId { get; set; } = string.Empty;
}

public class KategoriTahmini
{
    [ColumnName("PredictedLabel")]
    public string PredictedKategoriId { get; set; } = string.Empty;
    public float[] Score { get; set; } = Array.Empty<float>();
}

public class MakineOgrenmesiServisi
{
    private static readonly Lazy<MakineOgrenmesiServisi> _instance = new(() => new MakineOgrenmesiServisi());
    public static MakineOgrenmesiServisi Instance => _instance.Value;

    private readonly string _modelPath;
    private ITransformer? _trainedModel;
    private readonly MLContext _mlContext;

    private MakineOgrenmesiServisi()
    {
        _mlContext = new MLContext(seed: 1);
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zeytech.GelirGiderTakip");
        Directory.CreateDirectory(folder);
        _modelPath = Path.Combine(folder, "kategori_modeli.zip");
        
        LoadModel();
    }

    private void LoadModel()
    {
        try
        {
            if (File.Exists(_modelPath))
            {
                _trainedModel = _mlContext.Model.Load(_modelPath, out _);
                Log.Information("ML.NET kategori tahmin modeli başarıyla yüklendi.");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ML.NET kategori tahmin modeli yüklenirken hata oluştu.");
            _trainedModel = null;
        }
    }

    public async Task ModeliEgitAsync(FinansDbBaglami dbContext, int kullaniciId)
    {
        await Task.Run(() =>
        {
            try
            {
                Log.Information("ML.NET kategori modeli eğitimi başlatılıyor...");

                // Veritabanından işlem geçmişini çek
                var islemler = dbContext.Islemler
                    .Where(i => i.OlusturanId == kullaniciId && !string.IsNullOrWhiteSpace(i.Aciklama))
                    .ToList();

                var egitimVerileri = islemler.Select(i => new IslemEgitimVerisi
                {
                    Aciklama = NormalizasyonTemizligi(i.Aciklama),
                    KategoriId = i.KategoriId.ToString()
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Aciklama))
                .ToList();

                if (egitimVerileri.Count < 10)
                {
                    Log.Warning($"Modeli eğitmek için yetersiz veri var (Gerekli: >=10, Mevcut: {egitimVerileri.Count}). Eğitim iptal edildi.");
                    return;
                }

                // pipeline
                var dataView = _mlContext.Data.LoadFromEnumerable(egitimVerileri);
                var pipeline = _mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(IslemEgitimVerisi.KategoriId))
                    .Append(_mlContext.Transforms.Text.FeaturizeText("Features", nameof(IslemEgitimVerisi.Aciklama)))
                    .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features"))
                    .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

                _trainedModel = pipeline.Fit(dataView);

                // Modeli diske kaydet
                _mlContext.Model.Save(_trainedModel, dataView.Schema, _modelPath);
                Log.Information("ML.NET kategori modeli eğitimi başarıyla tamamlandı ve kaydedildi.");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "ML.NET model eğitimi sırasında beklenmeyen bir hata oluştu.");
            }
        });
    }

    public int? KategoriTahminEt(string aciklama)
    {
        try
        {
            if (_trainedModel == null)
            {
                LoadModel();
            }

            if (_trainedModel == null)
            {
                return null;
            }

            string temizlenmis = NormalizasyonTemizligi(aciklama);
            if (string.IsNullOrWhiteSpace(temizlenmis)) return null;

            var predictionEngine = _mlContext.Model.CreatePredictionEngine<IslemEgitimVerisi, KategoriTahmini>(_trainedModel);
            var tahmini = predictionEngine.Predict(new IslemEgitimVerisi { Aciklama = temizlenmis });

            if (int.TryParse(tahmini.PredictedKategoriId, out int kategoriId))
            {
                // En yüksek skoru/olasılığı kontrol et (Multiclass modelde Skorlar toplamı 1'dir)
                if (tahmini.Score != null && tahmini.Score.Length > 0)
                {
                    float maxScore = tahmini.Score.Max();
                    Log.Information($"ML.NET Tahmini KategoriId: {kategoriId}, Güven Skoru: {maxScore:P2}");
                    
                    // Güven oranı %30'un üzerindeyse kabul et
                    if (maxScore >= 0.30f)
                    {
                        return kategoriId;
                    }
                }
                else
                {
                    return kategoriId;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ML.NET kategori tahmini sırasında hata oluştu.");
        }
        return null;
    }

    private static string NormalizasyonTemizligi(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) return string.Empty;

        // Akıllı ekleme ön ekini veya benzer gürültüleri kaldır
        if (metin.StartsWith("Akıllı Ekle: ", StringComparison.OrdinalIgnoreCase))
        {
            metin = metin.Substring(13);
        }

        metin = metin.ToLowerInvariant();

        // Sayıları temizle (çünkü tutar kelime tahminini bozmamalıdır)
        metin = Regex.Replace(metin, @"\d+", " ");

        // Özel karakterleri temizle
        metin = Regex.Replace(metin, @"[^\w\s]", " ");

        // Fazla boşlukları temizle
        metin = Regex.Replace(metin, @"\s+", " ").Trim();

        return metin;
    }
}
