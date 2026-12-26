namespace Uprise.Core.Umgebung;

/// <summary>Arten von Orten in der Umgebung (Konzept Umgebungskarte, Abschnitt 6).</summary>
public enum Ortsart { Dorf, Ausflug, Stadt, Flughafen }

/// <summary>Ein Platz für einen Ort: welche Art und wie weit weg vom Haus (Kilometer).</summary>
public sealed record Ortsplatz(string Art, double VonKm, double BisKm)
{
    public Ortsart Ortsart => Enum.Parse<Ortsart>(Art, ignoreCase: true);
}

/// <summary>Welcher Anteil der Karte Berg, Wasser und Wald ist; der Rest ist Wiese.</summary>
public sealed record Gelaendeanteile(double Berg, double Wasser, double Wald);

/// <summary>Wie mühsam ein Feld für eine Straße ist: Straßen gehen lieber um Berge und Seen herum und nutzen vorhandene Straßen.</summary>
public sealed record Wegkosten(double Strasse, double Wiese, double Wald, double Berg, double Wasser);

/// <summary>Der Nebel weicht von allein: <paramref name="StartKm"/> am Anfang, je <paramref name="GaestenaechteJeKm"/> einen Kilometer weiter.</summary>
/// <param name="SichtKm">So weit links und rechts des Wegs sieht ein Ausflug.</param>
public sealed record Entdeckregeln(double StartKm, double GaestenaechteJeKm, double SichtKm);

/// <summary>Ein bezahlter Ausflug (R43-1).</summary>
/// <param name="ReichweiteKm">So weit darf das Ziel hinter dem bekannten Umkreis liegen.</param>
public sealed record Ausflugsregeln(double Preis, int Tage, double ReichweiteKm);

/// <summary>Was die Anbindung einer Ortsart kostet und wer dann zusätzlich kommt.</summary>
/// <param name="JeTag">Gästeklasse → zusätzliche Gäste je Tag.</param>
/// <param name="Jahreszeit">Faktor je Jahreszeit, zusätzlich zum allgemeinen (Ausflugsziele leben vom Sommer).</param>
public sealed record Anbindungsart(double Preis, Dictionary<string, double> JeTag, List<double> Jahreszeit);

/// <summary>Regeln der Anbindung (R43-2); alle Orte zusammen bringen höchstens <paramref name="HoechstensGaeste"/> Gäste je Tag.</summary>
public sealed record Anbindungsregeln(double HoechstensGaeste, int VonStunde, int BisStunde, Dictionary<string, Anbindungsart> Arten)
{
    public Anbindungsart Fuer(Ortsart art) => Arten[art.ToString().ToLowerInvariant()];
}

/// <summary>Eine Art Nachbargrundstück: Preisfaktor, Abrisskosten und Tage bis zum Bauen.</summary>
public sealed record Nachbarartregel(double Preisfaktor, double Abriss = 0, int Wartetage = 0);

/// <summary>Nachbargrundstücke (Konzept Umgebungskarte, Abschnitt 7); <paramref name="Steigerung"/> je weiterem Kauf,
/// <paramref name="GaesteJeGrundstueck"/> zusätzliche Zufallsgäste am Tag, sobald dort ein Gästezimmer steht.</summary>
public sealed record Nachbarregeln(double AbSternen, int Anzahl, int BreiteM, double Preis, double Steigerung, Dictionary<string, Nachbarartregel> Arten,
    double GaesteJeGrundstueck = 0)
{
    public Nachbarartregel Fuer(Nachbarart art) => Arten[System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(art.ToString())];
}

/// <summary>Werte der Umgebungskarte aus <c>Daten/umgebung.json</c> (Norman R43, 26.12.2026).</summary>
public sealed record Umgebungsregeln(double SeiteKm, int FelderJeSeite, double FreiUmsHausKm, double AbstandOrteKm, Gelaendeanteile Anteile,
    Wegkosten Wegkosten, List<Ortsplatz> Orte, Dictionary<string, List<string>> Namen, Entdeckregeln Entdecken, Ausflugsregeln Ausflug, Anbindungsregeln Anbindung,
    Nachbarregeln Nachbarland)
{
    public static Umgebungsregeln Standard() => Datenquelle.Json<Umgebungsregeln>(Datenquelle.Text("umgebung.json"));

    public double FeldKm => SeiteKm / FelderJeSeite;
}
