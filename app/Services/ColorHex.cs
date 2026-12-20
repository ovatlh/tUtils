namespace app.Services;

/// <summary>
/// Conversión entre <see cref="Color"/> y texto hexadecimal (<c>#RRGGBB</c>),
/// usada para guardar los colores de las luces personalizadas.
/// </summary>
public static class ColorHex
{
    public static string ToHex(Color color)
    {
        byte red = (byte)Math.Round(Math.Clamp(color.Red, 0f, 1f) * 255);
        byte green = (byte)Math.Round(Math.Clamp(color.Green, 0f, 1f) * 255);
        byte blue = (byte)Math.Round(Math.Clamp(color.Blue, 0f, 1f) * 255);
        return $"#{red:X2}{green:X2}{blue:X2}";
    }

    public static Color? FromHex(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        try
        {
            return Color.FromArgb(value);
        }
        catch
        {
            return null;
        }
    }
}
