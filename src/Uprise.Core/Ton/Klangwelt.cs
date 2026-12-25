using Uprise.Core.Welt;
using Uprise.Core.Wetter;

namespace Uprise.Core.Ton;

/// <summary>Ein Raumgeräusch (Küche, Ofen, Technik): welche Raumarten, Pegel je Raum, Obergrenze, zu welchen Stunden.</summary>
public sealed record Raumklang(IReadOnlyList<string> Arten, double JeRaum, double Hoechstens, int Von, int Bis);

/// <summary>Ein Geräusch draußen (Vögel, Grillen): Pegel je Jahreszeit, Stunden, Faktor bei Regen, Schnee und Sturm.</summary>
public sealed record Draussenklang(Dictionary<string, double> Jahreszeit, int Von, int Bis, double BeiSchlechtwetter);

/// <summary>Welche Materialien auf der Baustelle sägen bzw. schweißen; jeder wievielte Bauschlag statt Hämmern.</summary>
public sealed record Baustellenklang(IReadOnlyList<string> Saegen, IReadOnlyList<string> Schweissen, int JederWievielte);

public sealed record Aufzugklang(double PlingJeMinuteJeGast, double HoechstensJeMinute);

/// <summary>Werte aus <c>Daten/klangwelt.json</c> (Norman 25.12.2026).</summary>
public sealed record Klangweltregeln(Dictionary<string, Raumklang> Raeume, Dictionary<string, Draussenklang> Draussen,
    Baustellenklang Baustelle, Aufzugklang Aufzug)
{
    public static Klangweltregeln Standard() => Datenquelle.Json<Klangweltregeln>(Datenquelle.Text("klangwelt.json"));
}

/// <summary>
/// Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026): rechnet ohne Godot, wie laut Küche, Ofen, Technik,
/// Vögel und Grillen gerade sind und welches Baugeräusch passt (Hämmern, Sägen bei Holz, Schweißen bei Stahl).
/// Die Darstellung spielt nur ab (<c>Tonsteuerung</c>).
/// </summary>
public sealed class Klangwelt
{
    public Klangwelt(Klangweltregeln regeln) => Regeln = regeln;

    public Klangweltregeln Regeln { get; }

    /// <summary>Schleifen-Namen, die die Darstellung laden muss.</summary>
    public IEnumerable<string> Schleifen => Regeln.Raeume.Keys.Concat(Regeln.Draussen.Keys);

    internal static bool ImZeitraum(int stunde, int von, int bis) =>
        von <= bis ? stunde >= von && stunde < bis : stunde >= von || stunde < bis;

    /// <summary>Pegel eines Raumgeräuschs aus der Zahl passender Räume (für „ofen“: brennende Öfen).</summary>
    public double Raum(string name, int anzahl, int stunde) =>
        Regeln.Raeume.TryGetValue(name, out var r) && ImZeitraum(stunde, r.Von, r.Bis)
            ? Math.Min(r.Hoechstens, r.JeRaum * Math.Max(0, anzahl)) : 0;

    /// <summary>Wie viele Räume zählen für dieses Geräusch (fertig und benutzbar).</summary>
    public int Zaehle(string name, IEnumerable<Raum> raeume) =>
        Regeln.Raeume.TryGetValue(name, out var r) ? raeume.Count(x => x.Benutzbar && r.Arten.Contains(x.ArtId)) : 0;

    /// <summary>Pegel von Vögeln oder Grillen nach Jahreszeit, Stunde und Wetter.</summary>
    public double Draussen(string name, Jahreszeit jahreszeit, int stunde, Wetterlage lage)
    {
        if (!Regeln.Draussen.TryGetValue(name, out var d) || !ImZeitraum(stunde, d.Von, d.Bis)) return 0;
        double basis = d.Jahreszeit.GetValueOrDefault(jahreszeit.ToString().ToLowerInvariant(), 0);
        return lage == Wetterlage.Sonne ? basis : basis * d.BeiSchlechtwetter;
    }

    /// <summary>Welches Geräusch der n-te Bauschlag an diesem Material macht: „bauen“ (Hämmern), „saegen“ oder „schweissen“.</summary>
    public string Baugeraeusch(string? materialId, int schlag)
    {
        var b = Regeln.Baustelle;
        if (materialId is null || b.JederWievielte <= 0 || schlag % b.JederWievielte != b.JederWievielte - 1) return "bauen";
        if (b.Schweissen.Contains(materialId)) return "schweissen";
        if (b.Saegen.Contains(materialId)) return "saegen";
        return "bauen";
    }

    /// <summary>Kommt in diesem Zeitabschnitt ein Aufzug-„Pling“? Nur mit fahrendem Aufzug; <paramref name="wurf"/> 0–1.</summary>
    public bool Pling(bool aufzugFaehrt, int gaesteImHaus, double sekunden, double wurf)
    {
        if (!aufzugFaehrt || gaesteImHaus <= 0) return false;
        double jeMinute = Math.Min(Regeln.Aufzug.HoechstensJeMinute, Regeln.Aufzug.PlingJeMinuteJeGast * gaesteImHaus);
        return wurf < jeMinute * sekunden / 60;
    }
}
