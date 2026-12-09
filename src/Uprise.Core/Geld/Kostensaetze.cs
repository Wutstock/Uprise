namespace Uprise.Core.Geld;

/// <summary>Laufende Kosten fuer „Normal“ aus <c>Daten/kosten.json</c> (Zahlenpaket 7.3; Bauplan 0.4, Abschnitt 10).</summary>
public sealed class Kostensaetze
{
    public double PachtJeTag { get; init; } = 10;
    public double WartungJeRaumUndTag { get; init; } = 1.5;
    public double ReinigungJeBelegterNacht { get; init; } = 3;
    public double ReinigungJeGemeinschaftsraumUndTag { get; init; } = 3;
    public IReadOnlyList<string> Gemeinschaftsraeume { get; init; } = Array.Empty<string>();
    public IReadOnlyDictionary<string, double> VerbrauchJeBelegterNacht { get; init; } = new Dictionary<string, double>();
    public double StromWasserJeRaumUndTag { get; init; } = 1;
    public double StromWasserJeBelegterNacht { get; init; } = 2;
    public double Probebohrung { get; init; } = 150;

    /// <summary>Zweiten Bautrupp dazumieten (Zahlenpaket N3, Bauplan 0.4 Abschnitt 8).</summary>
    public double ZweiterBautruppJeTag { get; init; } = 40;
    public double KreditMehrJeRufstern { get; init; } = 1000;
    public int KreditAbRufsterne { get; init; } = 2;

    public static Kostensaetze Standard() => Datenquelle.Json<Kostensaetze>(Datenquelle.Text("kosten.json"));
}
