namespace PCClubManager.Helpers;

public static class ColorHelper
{
    public static Color FromHex(string hex)
    {
        try
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 6)
            {
                return Color.FromArgb(
                    Convert.ToInt32(hex[..2], 16),
                    Convert.ToInt32(hex[2..4], 16),
                    Convert.ToInt32(hex[4..6], 16));
            }
        }
        catch { }
        return Color.FromArgb(52, 152, 219);
    }

    public static Color Darken(Color color, double factor = 0.2)
    {
        return Color.FromArgb(
            color.A,
            (int)(color.R * (1 - factor)),
            (int)(color.G * (1 - factor)),
            (int)(color.B * (1 - factor)));
    }

    public static Color Lighten(Color color, double factor = 0.3)
    {
        return Color.FromArgb(
            color.A,
            (int)(color.R + (255 - color.R) * factor),
            (int)(color.G + (255 - color.G) * factor),
            (int)(color.B + (255 - color.B) * factor));
    }
}
