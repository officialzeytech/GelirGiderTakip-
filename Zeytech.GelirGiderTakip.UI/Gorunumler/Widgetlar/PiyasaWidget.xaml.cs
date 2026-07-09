using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using Zeytech.GelirGiderTakip.Veri.Baglam;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class PiyasaWidget : UserControl
{
    private readonly FinansDbBaglami? _dbContext;
    private readonly int _kullaniciId;
    private readonly List<Zeytech.GelirGiderTakip.UI.Servisler.DetayliKurBilgisi> _kurlarListesi = new();

    public PiyasaWidget()
    {
        InitializeComponent();
    }

    public PiyasaWidget(int kullaniciId)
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
            // DB'den son kurları çek
            var kodlar = _dbContext.DovizKurlari.Select(k => k.ParaBirimiKodu).Distinct().ToList();
            var sonKurlar = new List<Zeytech.GelirGiderTakip.Cekirdek.Modeller.DovizKuru>();
            foreach (var kod in kodlar)
            {
                var sonKur = _dbContext.DovizKurlari
                    .Where(k => k.ParaBirimiKodu == kod)
                    .OrderByDescending(k => k.Tarih)
                    .FirstOrDefault();
                if (sonKur != null) sonKurlar.Add(sonKur);
            }

            var list = new List<object>();
            _kurlarListesi.Clear();
            foreach (var k in sonKurlar)
            {
                if (k == null) continue;

                string ad = "";
                string simbol = "";
                string ikonRenk = "#3B82F6";
                string format = "N2";

                switch (k.ParaBirimiKodu)
                {
                    case "USD":
                        ad = "Amerikan Doları";
                        simbol = "$";
                        ikonRenk = "#10B981"; // Green
                        break;
                    case "EUR":
                        ad = "Euro";
                        simbol = "€";
                        ikonRenk = "#3B82F6"; // Blue
                        break;
                    case "GRA":
                        ad = "Gram Altın";
                        simbol = "Au";
                        ikonRenk = "#F59E0B"; // Gold
                        break;
                    case "XAG":
                        ad = "Gümüş";
                        simbol = "Ag";
                        ikonRenk = "#94A3B8"; // Silver/Slate
                        break;
                    case "BTC":
                        ad = "Bitcoin";
                        simbol = "₿";
                        ikonRenk = "#F97316"; // Orange
                        format = "N0";
                        break;
                    default:
                        continue; // Diğerlerini kokpitte göstermeye gerek yok
                }

                string degisimStr = "+0.24%";
                string yonIkon = "TrendingUp";
                SolidColorBrush degisimRenk = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));

                var detayli = new Zeytech.GelirGiderTakip.UI.Servisler.DetayliKurBilgisi
                {
                    Kod = k.ParaBirimiKodu,
                    Ad = ad,
                    Sembol = simbol,
                    Satis = k.Kur,
                    Alis = k.Kur,
                    Kapanis = k.Kur,
                    DegisimYuzdesi = 0.24m,
                    GuncellenmeZamani = k.Tarih,
                    Renk = ikonRenk
                };
                _kurlarListesi.Add(detayli);

                list.Add(new
                {
                    Ad = ad,
                    Kod = k.ParaBirimiKodu,
                    Simbol = simbol,
                    IkonArkaPlan = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ikonRenk)),
                    KurStr = $"{k.Kur.ToString(format)} ₺",
                    DegisimStr = degisimStr,
                    YonIkon = yonIkon,
                    DegisimRenk = degisimRenk
                });
            }

            KurlarItemsControl.ItemsSource = list;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "PiyasaWidget verileri yüklenirken hata oluştu.");
        }
    }

    private void Kur_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (sender is Border border && border.Tag is string kurKodu)
        {
            var kurBilgisi = _kurlarListesi.FirstOrDefault(k => k.Kod == kurKodu);
            if (kurBilgisi != null)
            {
                var parent = Window.GetWindow(this);
                var detayPencere = new PiyasaDetayPenceresi(kurBilgisi);
                detayPencere.Owner = parent;
                detayPencere.ShowDialog();
            }
        }
    }
}
