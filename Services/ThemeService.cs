using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Color = System.Windows.Media.Color;

namespace M2MaxRemap.Services;

public static class ThemeService
{
    public static bool IsCurrentlyDark { get; private set; }
    public static event Action<bool>? ThemeChanged;

    public static bool IsWindowsDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false);
            if (key?.GetValue("AppsUseLightTheme") is int val)
                return val == 0;
        }
        catch
        {
            // Default to light if unavailable
        }
        return false;
    }

    public static void ApplyTheme(string themeMode)
    {
        bool dark = themeMode.ToLowerInvariant() switch
        {
            "dark" => true,
            "light" => false,
            _ => IsWindowsDarkMode()
        };

        IsCurrentlyDark = dark;
        var res = System.Windows.Application.Current.Resources;

        if (dark)
        {
            SetBrush(res, "BgApp", 17, 19, 23);
            SetBrush(res, "BgCard", 28, 31, 38);
            SetBrush(res, "BgCardSoft", 36, 40, 50);
            SetBrush(res, "BgControl", 43, 48, 60);
            SetBrush(res, "BgHover", 52, 58, 72);
            SetBrush(res, "BgAccentSoft", 58, 34, 24);
            SetBrush(res, "BgAccentSelected", 74, 42, 28);
            SetBrush(res, "FgAccent", 251, 146, 60);
            SetBrush(res, "BorderSubtle", 46, 52, 64);
            SetBrush(res, "BorderControl", 59, 66, 82);
            SetBrush(res, "TextPrimary", 243, 244, 246);
            SetBrush(res, "TextSecondary", 156, 163, 175);
            SetBrush(res, "BgDanger", 63, 29, 33);
            SetBrush(res, "BgDangerHover", 87, 38, 43);
            SetBrush(res, "FgDanger", 252, 165, 165);
            SetBrush(res, "BgSuccess", 22, 51, 34);
            SetBrush(res, "FgSuccess", 134, 239, 172);
            SetBrush(res, "BgBadge", 37, 42, 65);
            SetBrush(res, "FgBadge", 165, 180, 252);
        }
        else
        {
            SetBrush(res, "BgApp", 243, 244, 246);
            SetBrush(res, "BgCard", 255, 255, 255);
            SetBrush(res, "BgCardSoft", 249, 250, 251);
            SetBrush(res, "BgControl", 243, 244, 246);
            SetBrush(res, "BgHover", 229, 231, 235);
            SetBrush(res, "BgAccentSoft", 255, 243, 237);
            SetBrush(res, "BgAccentSelected", 255, 232, 220);
            SetBrush(res, "FgAccent", 194, 65, 12);
            SetBrush(res, "BorderSubtle", 229, 231, 235);
            SetBrush(res, "BorderControl", 209, 213, 219);
            SetBrush(res, "TextPrimary", 17, 24, 39);
            SetBrush(res, "TextSecondary", 107, 114, 128);
            SetBrush(res, "BgDanger", 254, 226, 226);
            SetBrush(res, "BgDangerHover", 254, 202, 202);
            SetBrush(res, "FgDanger", 185, 28, 28);
            SetBrush(res, "BgSuccess", 230, 244, 234);
            SetBrush(res, "FgSuccess", 22, 101, 52);
            SetBrush(res, "BgBadge", 238, 242, 255);
            SetBrush(res, "FgBadge", 67, 56, 202);
        }

        ThemeChanged?.Invoke(dark);
    }

    public static ImageSource GetWireframeImage(bool dark)
    {
        var uri = new Uri("pack://application:,,,/Assets/m2max-wireframe.png", UriKind.Absolute);
        if (!dark)
            return new BitmapImage(uri);

        var sri = System.Windows.Application.GetResourceStream(uri);
        if (sri is null)
            return new BitmapImage(uri);

        using var stream = sri.Stream;
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);

        int w = converted.PixelWidth;
        int h = converted.PixelHeight;
        int stride = w * 4;
        byte[] pixels = new byte[h * stride];
        converted.CopyPixels(pixels, stride, 0);

        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte a = pixels[i + 3];
            if (a > 0)
            {
                pixels[i] = (byte)(255 - pixels[i]);         // B
                pixels[i + 1] = (byte)(255 - pixels[i + 1]); // G
                pixels[i + 2] = (byte)(255 - pixels[i + 2]); // R
            }
        }

        var wb = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        wb.Freeze();
        return wb;
    }

    private static void SetBrush(ResourceDictionary res, string key, byte r, byte g, byte b)
    {
        res[key] = new SolidColorBrush(Color.FromRgb(r, g, b));
    }
}
