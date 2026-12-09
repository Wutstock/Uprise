namespace Uprise.Core.Welt;

/// <summary>
/// Name des eigenen Hauses (Norman 09.12.2026, R6-1, T-40): beim neuen Spiel eingeben, das Spiel schlaegt einen Namen
/// per Zufall vor („Pension Seeblick“); angezeigt oben links. Bausteine stehen in <c>Daten/start.json</c>.
/// </summary>
public static class Hotelname
{
    public const int MaxZeichen = 32;

    /// <summary>Name fuer alte Spielstaende ohne Namen.</summary>
    public const string Ohne = "Motel";

    /// <summary>Zufallsvorschlag aus Art und Name; dieselbe Zahl ergibt denselben Namen.</summary>
    public static string Vorschlag(Startwerte start, int zahl)
    {
        var zufall = new Random(zahl);
        return $"{start.HotelArten[zufall.Next(start.HotelArten.Count)]} {start.HotelNamen[zufall.Next(start.HotelNamen.Count)]}";
    }

    /// <summary>Eingabe aufraeumen: Leerzeichen am Rand weg, doppelte zusammen, hoechstens <see cref="MaxZeichen"/> Zeichen;
    /// leer = der Vorschlag.</summary>
    public static string Bereinigen(string? eingabe, string vorschlag)
    {
        string name = string.Join(' ', (eingabe ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (name.Length == 0) return vorschlag;
        return name.Length <= MaxZeichen ? name : name[..MaxZeichen].TrimEnd();
    }
}
