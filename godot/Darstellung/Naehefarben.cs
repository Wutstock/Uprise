using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Farben, Sätze und Weglinie der Ansicht „Nähe“ (Bauplan 0.7, Teil F): Zimmer grün/gelb/rot nach Weglänge zum nächsten
/// Imbiss oder Bad, grau außer Reichweite; genaue Prozent erst nach „Messtechnik 1“ (wie Lärm und Wärme). Ist ein Dienst
/// gewählt, zählt nur er. Rechnen tut der Kern (<see cref="Naehekarte"/>), hier nur Darstellung.
/// </summary>
internal static class Naehefarben
{
    private static readonly Color Nah = new("3a9a4a");
    private static readonly Color Mittel = new("e0b030");
    private static readonly Color Fern = new("c0392b");
    private static readonly Color Ausser = new(0.35f, 0.35f, 0.38f);
    private static readonly Color Dienst = new("7a4aa8");

    private static readonly string[] Essen = { "imbiss", "restaurant" };
    private static readonly string[] Bad = { "gemeinschaftsbad" };

    /// <summary>Welche Dienst-Arten die Ansicht zeigt: „Nähe Essen“ zählt Imbiss und Restaurant (22.12.2026), „Nähe Bad“ das Bad.</summary>
    public static IReadOnlyCollection<string> ArtVon(Ansicht a) => a == Ansicht.NaeheBad ? Bad : Essen;

    public static (Color Farbe, string Text)? Farbe(Spielwelt w, Raum r, IReadOnlyCollection<string> art, Raum? gewaehlt)
    {
        if (w.Art != Spielart.Motel) return null;
        var karte = w.Gaeste.Naehekarte;
        bool dienstGewaehlt = gewaehlt is not null && w.Gaeste.Naehe.IstDienst(gewaehlt.ArtId);
        if (dienstGewaehlt ? r.Id == gewaehlt!.Id : art.Contains(r.ArtId) && r.Benutzbar) return (Dienst, T("Dienst"));
        if (!w.Raumplan.Katalog[r.ArtId].IstZimmer || !r.Benutzbar) return (Ausser, "");
        var feld = dienstGewaehlt ? karte.ZumDienst(r, gewaehlt!) : karte.ZurArt(r, art);
        string text = feld.Wert is { } v && w.Forschung.Erforscht(Komfortfarben.Messtechnik) ? Mass.Prozent(v) : Name(feld.Stufe);
        return (feld.Stufe switch { Naehestufe.Nah => Nah, Naehestufe.Mittel => Mittel, Naehestufe.Fern => Fern, _ => Ausser }, text);
    }

    public static string Name(Naehestufe s) => s switch
    {
        Naehestufe.Nah => T("nah"),
        Naehestufe.Mittel => T("mittel"),
        Naehestufe.Fern => T("weit"),
        _ => T("außer Reichweite"),
    };

    /// <summary>
    /// Weglinie in Metern (x, Höhe über Boden): beim gewählten Zimmer zum nächsten Dienst, beim gewählten Dienst zum
    /// entferntesten Zimmer, das er noch versorgt. Leer ohne Auswahl oder ohne Weg.
    /// </summary>
    public static IReadOnlyList<(double XM, double HoeheM)> Weglinie(Spielwelt w, IReadOnlyCollection<string> art, Raum? gewaehlt)
    {
        if (gewaehlt is null || w.Art != Spielart.Motel) return Array.Empty<(double, double)>();
        var karte = w.Gaeste.Naehekarte;
        var plan = w.Raumplan;
        Raum? von = null, nach = null;
        if (w.Gaeste.Naehe.IstDienst(gewaehlt.ArtId))
        {
            von = gewaehlt;
            nach = karte.Fernstes(gewaehlt);
        }
        else if (plan.Katalog[gewaehlt.ArtId].IstZimmer && karte.ZurArt(gewaehlt, art).DienstId is { } d)
        {
            von = gewaehlt;
            nach = plan.Finde(d);
        }
        if (von is null || nach is null) return Array.Empty<(double, double)>();
        int h = plan.Katalog.RaumhoeheM;
        return karte.Weglinie(von, nach).Select(o => (o.XM, o.Stockwerk * (double)h)).ToList();
    }
}
