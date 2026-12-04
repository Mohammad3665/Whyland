namespace Whyland.Shared.Text;

/// <summary>Converts the digits a Persian or Arabic keyboard produces into the Latin digits the system stores and compares.</summary>
public static class Digits
{
    private const string Persian = "۰۱۲۳۴۵۶۷۸۹";

    private const string ArabicIndic = "٠١٢٣٤٥٦٧٨٩";

    /// <summary>Returns <paramref name="value"/> with Persian and Arabic-Indic digits replaced by their Latin equivalents; every other character is left exactly as it was.</summary>
    /// <param name="value">Any text; null becomes an empty string.</param>
    /// <returns>The input with its digits written in Latin form.</returns>
    public static string ToLatin(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (!ContainsEasternDigits(value))
            return value;

        var chars = value.ToCharArray();

        for (var i = 0; i < chars.Length; i++)
        {
            var digit = Persian.IndexOf(chars[i]);
            if (digit < 0)
                digit = ArabicIndic.IndexOf(chars[i]);

            if (digit >= 0)
                chars[i] = (char)('0' + digit);
        }

        return new string(chars);
    }

    /// <summary>Returns <paramref name="value"/> with Latin digits replaced by their Persian equivalents, which is how the interface writes a number back to a Persian reader.</summary>
    /// <param name="value">Any text; null becomes an empty string.</param>
    /// <returns>The input with its digits written in Persian form.</returns>
    public static string ToPersian(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var chars = value.ToCharArray();

        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '0' and <= '9')
                chars[i] = Persian[chars[i] - '0'];
        }

        return new string(chars);
    }

    /// <summary>True when the text holds at least one Persian or Arabic-Indic digit.</summary>
    /// <param name="value">The text to inspect.</param>
    /// <returns>True when the text holds a Persian or Arabic-Indic digit.</returns>
    public static bool ContainsEasternDigits(string value)
        => value.AsSpan().IndexOfAny(Persian + ArabicIndic) >= 0;

    /// <summary>Converts a written-out number into the form a numeric parser understands: Latin digits, the Latin decimal separator and no thousands separator.</summary>
    /// <param name="value">Any text; null becomes an empty string.</param>
    /// <returns>The number written with Latin digits and the Latin decimal separator.</returns>
    public static string ToLatinNumber(string? value)
    {
        var latin = ToLatin(value);
        if (latin.Length == 0)
            return latin;

        return latin.Replace('٫', '.').Replace("٬", string.Empty);
    }
}
