namespace Uprise.Core.Welt;

/// <summary>Werte der Bauformen aus <c>Daten/bauformen.json</c> (Norman R46/R47-1; Konzept docs/Leyla_Inhalt/Konzept_Bauformen.md).</summary>
public sealed record Bauformregeln(Bauformregeln.EckzimmerWerte Eckzimmer, Bauformregeln.TerrassenWerte Terrasse,
    IReadOnlyDictionary<string, int> UeberstandRichtwertM, double EinsinkenWarnungAbCmJeTag, double KnappAb)
{
    /// <summary>Fenster auf beiden Seiten mit so viel freiem Raum.</summary>
    public sealed record EckzimmerWerte(int FreiM, double Komfort, double Euro);

    public sealed record TerrassenWerte(double Komfort, double Euro);

    public static Bauformregeln Standard() => Datenquelle.Json<Bauformregeln>(Datenquelle.Text("bauformen.json"));
}
