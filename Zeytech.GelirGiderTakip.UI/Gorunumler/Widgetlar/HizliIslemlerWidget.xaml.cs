using System;
using System.Windows;
using System.Windows.Controls;

namespace Zeytech.GelirGiderTakip.UI.Gorunumler.Widgetlar;

public partial class HizliIslemlerWidget : UserControl
{
    private readonly int _kullaniciId;

    public HizliIslemlerWidget()
    {
        InitializeComponent();
    }

    public HizliIslemlerWidget(int kullaniciId)
    {
        InitializeComponent();
        _kullaniciId = kullaniciId;
    }

    private void YeniIslem_Click(object sender, RoutedEventArgs e)
    {
        var form = new IslemFormu(_kullaniciId);
        var owner = Window.GetWindow(this);
        form.Owner = owner;
        form.ShowDialog();
        
        if (owner is AnaPencere anaPencere)
        {
            anaPencere.OzetleriYukle();
            anaPencere.WidgetleriYukle();
        }
    }

    private void ExcelAktar_Click(object sender, RoutedEventArgs e)
    {
        var form = new ExcelAktarimPenceresi(_kullaniciId);
        var owner = Window.GetWindow(this);
        form.Owner = owner;
        form.ShowDialog();
        
        if (owner is AnaPencere anaPencere)
        {
            anaPencere.OzetleriYukle();
            anaPencere.WidgetleriYukle();
        }
    }

    private void AkilliEkle_Click(object sender, RoutedEventArgs e)
    {
        var form = new AkilliIslemEklePenceresi(_kullaniciId);
        var owner = Window.GetWindow(this);
        form.Owner = owner;
        form.ShowDialog();
        
        if (owner is AnaPencere anaPencere)
        {
            anaPencere.OzetleriYukle();
            anaPencere.WidgetleriYukle();
        }
    }


}
