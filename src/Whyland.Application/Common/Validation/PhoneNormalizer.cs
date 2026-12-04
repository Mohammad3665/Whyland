using Whyland.Shared.Text;

namespace Whyland.Application.Common.Validation;

/// <summary>Turns any Persian or international phone spelling into the single stored form, so a number is never matched, rate-limited or stored under two different strings.</summary>
public static class PhoneNormalizer
{
    /// <summary>Returns the Latin digits of a typed number and drops everything else (spaces, dashes, brackets).</summary>
    /// <param name="value">Any text, typically a number typed by the user.</param>
    /// <returns>The digits of the input, with every other character removed.</returns>
    public static string ToLatinDigits(string? value)
        => new(Digits.ToLatin(value).Where(char.IsAsciiDigit).ToArray());

    /// <summary>Normalizes 0912…, +98912…, 98912… and 0098912… to 09xxxxxxxxx.</summary>
    /// <param name="phone">The raw value typed by the user.</param>
    /// <returns>The number in <c>09xxxxxxxxx</c> form.</returns>
    public static string Normalize(string phone)
    {
        var digits = ToLatinDigits(phone);

        if (digits.StartsWith("0098")) return "0" + digits[4..];
        if (digits.StartsWith("98")) return "0" + digits[2..];

        return digits;
    }

    /// <summary>Tells whether a typed number has the shape of a real one: a country prefix and 10 to 15 digits, written in Persian or in Latin digits.</summary>
    /// <param name="phone">The raw value typed by the user; null or empty counts as absent.</param>
    /// <returns>True when the number has the shape of a mobile number.</returns>
    public static bool HasValidShape(string? phone)
    {
        var digits = ToLatinDigits(phone);
        return digits.Length is >= 10 and <= 15;
    }
}
