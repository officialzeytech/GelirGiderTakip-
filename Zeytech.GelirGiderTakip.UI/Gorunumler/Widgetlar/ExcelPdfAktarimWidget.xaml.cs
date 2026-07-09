using System;
using System.Windows;
using System.Windows.Controls;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class ExcelPdfAktarimWidget : UserControl
{
    private readonly int _kullaniciId;

    public ExcelPdfAktarimWidget()
    {
        InitializeComponent();
    }

    public ExcelPdfAktarimWidget(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
    }



    private void ExcelAktarim_Click(object sender, RoutedEventArgs e)
    {
        var parent = Window.GetWindow(this) as AnaPencere;
        if (parent != null)
        {
            var excelPenceresi = new ExcelAktarimPenceresi(_kullaniciId);
            excelPenceresi.Owner = parent;
            excelPenceresi.ShowDialog();
            parent.OzetleriYukle();
        }
    }
}
