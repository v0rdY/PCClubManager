namespace PCClubManager.WPF.Helpers;

public static class PhoneMaskHelper
{
    public static string NormalizeDigits(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";

        Span<char> buf = stackalloc char[32];
        var n = 0;
        foreach (var c in text)
        {
            if (char.IsDigit(c) && n < buf.Length)
                buf[n++] = c;
        }

        if (n == 0) return "";

        var d = new string(buf[..n]);
        if (d[0] == '8')
            d = "7" + d[1..];
        else if (d[0] != '7')
            d = "7" + d;

        return d.Length <= 11 ? d : d[..11];
    }

    public static string ToStorage(string? maskedOrRaw)
    {
        var norm = NormalizeDigits(maskedOrRaw);
        if (string.IsNullOrEmpty(norm) || norm == "7") return "";
        return "+" + norm;
    }

    public static string FormatRuPhoneDisplay(string norm)
    {
        if (string.IsNullOrEmpty(norm)) return "";
        if (norm[0] != '7') norm = NormalizeDigits(norm);
        if (norm == "7") return "+7";

        var rest = norm.AsSpan(1);
        var sb = new System.Text.StringBuilder(18);
        sb.Append("+7 (");
        for (var i = 0; i < 3 && i < rest.Length; i++)
            sb.Append(rest[i]);
        sb.Append(')');
        if (rest.Length <= 3) return sb.ToString();

        sb.Append(' ');
        for (var i = 3; i < 6 && i < rest.Length; i++)
            sb.Append(rest[i]);
        if (rest.Length <= 6) return sb.ToString();

        sb.Append('-');
        for (var i = 6; i < 8 && i < rest.Length; i++)
            sb.Append(rest[i]);
        if (rest.Length <= 8) return sb.ToString();

        sb.Append('-');
        for (var i = 8; i < 10 && i < rest.Length; i++)
            sb.Append(rest[i]);
        return sb.ToString();
    }
}
