namespace Uprise.Core.Effekte;

/// <summary>Bauarbeiter und Gerüst: Arbeiter je Trupp, wie hoch das Gerüst am Anfang steht, Abstände und Bildtakte.</summary>
public sealed record Baustellenregeln(int ArbeiterJeTrupp, double GeruestStart, double AbstandM, double LaufweiteM, int HaemmernMs, int LaufMs);

/// <summary>Ofenrauch: Wölkchen je Schornstein, Lebensdauer, wie hoch und weit sie ziehen, Größe und Deckkraft.</summary>
public sealed record Rauchregeln(int Puffs, double DauerSek, double SteigtM, double DriftM, double RadiusM, double WachstumM, double Deckkraft);

/// <summary>Funken an überlasteten Stromkabeln („Stromkabel zu dünn“): alle paar Sekunden ein kurzer Funkenschauer.</summary>
public sealed record Funkenregeln(double AbstandSek, double DauerSek, int Anzahl, double TempoM, double SchwereM);

/// <summary>Staub beim Einsturz: Teilchen je Tonne Trümmer, Obergrenze, Dauer und Bewegung.</summary>
public sealed record Staubregeln(double JeTonne, int Hoechstens, double DauerSek, double TempoM, double SteigtM, double RadiusM, double WachstumM, double Deckkraft);

/// <summary>Werte aus <c>Daten/effekte.json</c> (Paket „Lebendige Baustelle und Klangwelt“, Norman 25.12.2026).</summary>
public sealed record Effektregeln(Baustellenregeln Baustelle, Rauchregeln Rauch, Funkenregeln Funken, Staubregeln Staub)
{
    public static Effektregeln Standard() => Datenquelle.Json<Effektregeln>(Datenquelle.Text("effekte.json"));
}

/// <summary>Ein rundes Teilchen (Rauch, Staub) oder ein Funke: Lage in Metern, Größe, Deckkraft 0–1.</summary>
public readonly record struct Teilchen(double XM, double YM, double RadiusM, double Deckkraft);
