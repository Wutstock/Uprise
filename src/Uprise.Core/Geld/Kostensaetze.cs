namespace Uprise.Core.Geld;

/// <summary>Laufende Kosten fuer „Normal“ aus <c>Daten/kosten.json</c> (Zahlenpaket 7.3; Bauplan 0.4, Abschnitt 10).</summary>
public sealed class Kostensaetze
{
    /// <summary>R28-1 (Norman 21.12.2026): laufende Einnahmen und Ausgaben alle so viele Spielstunden buchen.</summary>
    public double AbrechnungAlleStunden { get; init; } = 4;

    public double PachtJeTag { get; init; } = 10;
    public double WartungJeRaumUndTag { get; init; } = 1.5;
    public double ReinigungJeBelegterNacht { get; init; } = 3;
    public double ReinigungJeGemeinschaftsraumUndTag { get; init; } = 3;
    public IReadOnlyList<string> Gemeinschaftsraeume { get; init; } = Array.Empty<string>();
    public IReadOnlyDictionary<string, double> VerbrauchJeBelegterNacht { get; init; } = new Dictionary<string, double>();
    public double StromWasserJeRaumUndTag { get; init; } = 1;
    public double StromWasserJeBelegterNacht { get; init; } = 2;
    public double Probebohrung { get; init; } = 150;

    /// <summary>Bodengutachten je Streifen (Paket Welt und Untergrund, Teil C): Breite und Tiefe des Streifens.</summary>
    public double Bodengutachten { get; init; } = 150;
    public int GutachtenBreiteM { get; init; } = 5;
    public int GutachtenTiefeM { get; init; } = 15;

    /// <summary>Zweiten Bautrupp dazumieten (Zahlenpaket N3, Bauplan 0.4 Abschnitt 8).</summary>
    public double ZweiterBautruppJeTag { get; init; } = 40;
    public double KreditMehrJeRufstern { get; init; } = 1000;
    public int KreditAbRufsterne { get; init; } = 2;

    public static Kostensaetze Standard() => Datenquelle.Json<Kostensaetze>(Datenquelle.Text("kosten.json"));
}
