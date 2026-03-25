using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System;
using System.Globalization;
using System.IO;

namespace demo1;

internal sealed class DiscountBackgroundConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        int discount = 0;
        if (value is int i)
            discount = i;
        else if (value is decimal d)
            discount = (int)d;
        else if (value != null && int.TryParse(value.ToString(), NumberStyles.Integer, culture, out var parsed))
            discount = parsed;

        var color = discount > 15 ? "#2E8B57" : "#00FA9A";
        return new SolidColorBrush(Color.Parse(color));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

internal sealed class PhotoExistsToBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var photoPath = value as string;
        var exists = PhotoPathResolver.ResolvePath(photoPath) is not null
                     || PhotoPathResolver.ResolveFallbackPath() is not null;

        var invert = parameter?.ToString()?.Equals("invert", StringComparison.OrdinalIgnoreCase) ?? false;
        return invert ? !exists : exists;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

internal sealed class PhotoPathToBitmapConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var photoPath = value as string;
        var resolved = PhotoPathResolver.ResolvePath(photoPath) ?? PhotoPathResolver.ResolveFallbackPath();
        if (resolved is null)
            return null;

        try { return new Bitmap(resolved); }
        catch { return null; }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

internal static class PhotoPathResolver
{
    public static string? ResolvePath(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath))
            return null;

        foreach (var candidate in EnumerateCandidates(photoPath))
        {
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    public static string? ResolveFallbackPath()
    {
        foreach (var candidate in EnumerateCandidates("picture.png"))
        {
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static string[] EnumerateCandidates(string value)
    {
        var baseDir = AppContext.BaseDirectory;
        var projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", ".."));

        return new[]
        {
            value,
            Path.Combine(baseDir, value),
            Path.Combine(baseDir, "assets", value),
            Path.Combine(projectRoot, value),
            Path.Combine(projectRoot, "assets", value),
        };
    }
}

