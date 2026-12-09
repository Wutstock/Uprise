using System.Globalization;

namespace Uprise.Core.Texte;

/// <summary>Zahlen fuer Meldungen aus dem Kern (die Oberflaeche hat dafuer <c>Mass</c>).</summary>
public static class Format
{
    private static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>„1.234 €“, ganze Euro.</summary>
    public static string Euro(double e) => Math.Round(e).ToString("#,##0", Deutsch) + " €";
}
