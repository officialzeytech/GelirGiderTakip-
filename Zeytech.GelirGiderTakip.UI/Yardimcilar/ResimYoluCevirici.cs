using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Zeytech.GelirGiderTakip.UI.Yardimcilar;

public class ResimYoluCevirici : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string? dosyaYolu = value as string;
        if (string.IsNullOrEmpty(dosyaYolu) || !File.Exists(dosyaYolu))
            return null;

        try
        {
            var bitmap = new BitmapImage();
            using (var stream = new FileStream(dosyaYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
            }
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
