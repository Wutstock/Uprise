namespace Uprise.Core.Gaeste;

/// <summary>Woher ein Gast kommt (Zahlenpaket 8.2). Wer mit dem Auto kommt, belegt einen Stellplatz.</summary>
public enum Anreiseart
{
    Zufall,
    Bus,
    Auto,
}

/// <summary>Ein angekuendigter Gast: kommt heute um <see cref="Minute"/> (seit 0:00) an.</summary>
public sealed record Ankunft(double Minute, string KlasseId, Anreiseart Art);

/// <summary>
/// Ein Gast im Motel (Bauplan 0.4, Abschnitt 11.2): wohnt von <see cref="AnkunftTag"/> bis <see cref="AbreiseTag"/> (10 Uhr)
/// in einem Zimmer, zahlt bei Abreise <see cref="PreisJeNacht"/> je Nacht.
/// </summary>
public sealed record Gast(
    int Id,
    string KlasseId,
    int ZimmerId,
    int AnkunftTag,
    int AbreiseTag,
    double PreisJeNacht,
    double Bereitschaft,
    bool Mangelhaft,
    Anreiseart Art,
    double AnkunftMinute,
    double Warteabzug = 0,
    double Checkinwarte = 0,
    double Bezahlt = 0)
{
    /// <summary>Was der ganze Aufenthalt kostet.</summary>
    public double Gesamtpreis => PreisJeNacht * Naechte;

    /// <summary>Warteabzug (Stufe 0.7, Teil C) im Schnitt je gebuchter Nacht.</summary>
    public double WarteabzugJeNacht => Warteabzug / Math.Max(1, Naechte);

    public int Naechte => AbreiseTag - AnkunftTag;
}
