using System.Globalization;

namespace LoanCalculatorApp.Services;

/// <summary>Albanian-style number formatting (1 234,56) and tolerant number parsing.</summary>
public static class Format
{
    private static readonly NumberFormatInfo Nfi = new()
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ",",
        PercentGroupSeparator = " ",
        PercentDecimalSeparator = ",",
    };

    public static string Money(decimal value, string symbol = "€") => $"{value.ToString("N2", Nfi)} {symbol}";
    public static string Number(decimal value, int decimals = 2) => value.ToString("N" + decimals, Nfi);
    public static string Percent(decimal value) => $"{value.ToString("0.00##", Nfi)}%";

    public static string Duration(int months)
    {
        int years = months / 12, rest = months % 12;
        string y = years == 1 ? "1 vit" : $"{years} vjet";
        string m = rest == 1 ? "1 muaj" : $"{rest} muaj";
        return (years, rest) switch
        {
            (0, _) => m,
            (_, 0) => y,
            _ => $"{y} e {m}",
        };
    }

    /// <summary>Accepts "10000", "10 000", "10000.5", "10000,5", "10.000,50", "10,000.50", "€", "%".</summary>
    public static bool TryParseDecimal(string? input, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;

        string s = new string(input.Where(c => !char.IsWhiteSpace(c) && c is not ('€' or '%' or '\'')).ToArray());
        int lastDot = s.LastIndexOf('.'), lastComma = s.LastIndexOf(',');

        if (lastDot >= 0 && lastComma >= 0)
        {
            // Whichever separator comes last is the decimal one.
            char thousands = lastDot > lastComma ? ',' : '.';
            s = s.Replace(thousands.ToString(), "").Replace(',', '.');
        }
        else if (s.Count(c => c == ',') > 1 || s.Count(c => c == '.') > 1)
        {
            s = s.Replace(",", "").Replace(".", ""); // e.g. 1.000.000 or 1,000,000
        }
        else if (lastComma >= 0)
        {
            s = s.Replace(',', '.');
        }

        return decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out value);
    }
}
