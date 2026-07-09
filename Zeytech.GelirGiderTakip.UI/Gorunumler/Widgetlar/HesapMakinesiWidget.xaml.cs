using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class HesapMakinesiWidget : UserControl
{
    private readonly int _kullaniciId;
    private string _calcMevcutSayi = "0";
    private string _calcOncekiSayi = "";
    private string _calcIslem = "";
    private bool _calcYeniSayiBasla = false;

    public HesapMakinesiWidget()
    {
        InitializeComponent();
    }

    public HesapMakinesiWidget(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
    }

    private void CalcRakam_Click(object sender, RoutedEventArgs e)
    {
        var btn = sender as Button;
        string rakam = btn?.Content.ToString() ?? "";

        if (CalcSonucText.Text == "0" || _calcYeniSayiBasla || CalcSonucText.Text == "Hata")
        {
            CalcSonucText.Text = rakam;
            _calcYeniSayiBasla = false;
        }
        else
        {
            CalcSonucText.Text += rakam;
        }
        _calcMevcutSayi = CalcSonucText.Text;
    }

    private void CalcIslem_Click(object sender, RoutedEventArgs e)
    {
        var btn = sender as Button;
        string islem = btn?.Content.ToString() ?? "";

        if (islem == "%")
        {
            if (double.TryParse(_calcMevcutSayi, out double sayi))
            {
                _calcMevcutSayi = (sayi / 100).ToString();
                CalcSonucText.Text = _calcMevcutSayi;
            }
            return;
        }

        if (!_calcYeniSayiBasla && !string.IsNullOrEmpty(_calcOncekiSayi))
        {
            CalcEsittir_Click(null, null);
        }

        _calcOncekiSayi = CalcSonucText.Text;
        _calcIslem = islem;
        _calcYeniSayiBasla = true;
        CalcIslemText.Text = $"{_calcOncekiSayi} {_calcIslem}";
    }

    private void CalcEsittir_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_calcOncekiSayi) || string.IsNullOrEmpty(_calcIslem))
            return;

        if (double.TryParse(_calcOncekiSayi, out double sayi1) && double.TryParse(_calcMevcutSayi, out double sayi2))
        {
            double sonuc = 0;
            switch (_calcIslem)
            {
                case "+": sonuc = sayi1 + sayi2; break;
                case "-": sonuc = sayi1 - sayi2; break;
                case "×": sonuc = sayi1 * sayi2; break;
                case "÷": 
                    if (sayi2 != 0) sonuc = sayi1 / sayi2; 
                    else { CalcSonucText.Text = "Hata"; return; }
                    break;
            }

            CalcSonucText.Text = sonuc.ToString();
            CalcIslemText.Text = "";
            _calcOncekiSayi = "";
            _calcMevcutSayi = sonuc.ToString();
            _calcYeniSayiBasla = true;
        }
    }

    private void CalcTemizle_Click(object sender, RoutedEventArgs e)
    {
        _calcMevcutSayi = "0";
        _calcOncekiSayi = "";
        _calcIslem = "";
        _calcYeniSayiBasla = false;
        CalcSonucText.Text = "0";
        CalcIslemText.Text = "";
    }

    private void CalcSil_Click(object sender, RoutedEventArgs e)
    {
        if (CalcSonucText.Text.Length > 1 && CalcSonucText.Text != "Hata")
        {
            CalcSonucText.Text = CalcSonucText.Text.Substring(0, CalcSonucText.Text.Length - 1);
        }
        else
        {
            CalcSonucText.Text = "0";
        }
        _calcMevcutSayi = CalcSonucText.Text;
    }

    private void CalcVirgul_Click(object sender, RoutedEventArgs e)
    {
        if (!CalcSonucText.Text.Contains(","))
        {
            CalcSonucText.Text += ",";
            _calcMevcutSayi = CalcSonucText.Text;
            _calcYeniSayiBasla = false;
        }
    }

    private void CalcKopyala_Click(object sender, RoutedEventArgs e)
    {
        if (CalcSonucText.Text != "Hata")
        {
            try
            {
                Clipboard.SetText(CalcSonucText.Text);
            }
            catch { }
        }
    }
}
