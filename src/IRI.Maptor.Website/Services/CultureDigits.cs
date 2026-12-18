using System.Globalization;

namespace IRI.Maptor.Website.Services;

/// <summary>Writes a number in the digits of the current UI culture: Persian pages get Persian digits, others 0-9.</summary>
public static class CultureDigits
{
    private const int PersianZero = 0x06F0;

    public static string Format(int value) => Localize(value.ToString(CultureInfo.InvariantCulture));

    public static string Localize(string text)
    {
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "fa") return text;

        return string.Create(text.Length, text, static (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
                span[i] = source[i] is >= '0' and <= '9' ? (char)(PersianZero + (source[i] - '0')) : source[i];
        });
    }
}
