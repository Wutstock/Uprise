using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Komfort;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Farben und Sätze der Komfort-Ansichten (Stufe 0.6, Norman F3): grob in drei Farben mit Grund; genaue Zahlen erst
/// nach der Forschung „Messtechnik 1“. Reine Funktionen, nur Darstellung.
/// </summary>
internal static class Komfortfarben
{
    public const string Messtechnik = "messtechnik1";

    private static readonly Color Ruhig = new("3a9a4a");
    private static readonly Color Mittel = new("e0b030");
    private static readonly Color Laut = new("c0392b");
    private static readonly Color Quelle = new("7a4aa8");

    private static bool Zimmer(Spielwelt w, Raum r) => w.Raumplan.Katalog[r.ArtId].IstZimmer && r.Benutzbar;

    private static bool Genau(Spielwelt w) => w.Forschung.Erforscht(Messtechnik);

    /// <summary>Ansicht „Lärm“: Zimmer grün/gelb/rot nach ihrem lautesten Moment, Lärmquellen lila.</summary>
    public static (Color Farbe, string Text)? Laerm(Spielwelt w, Raum r)
    {
        if (w.Art != Spielart.Motel) return null;
        if (Zimmer(w, r))
        {
            var l = w.Laerm.Tag(r);
            string text = Genau(w) ? T("Ruhe {0:0}", l.Ruhe) : StufenName(l.Stufe);
            return (l.Stufe switch { Laermstufe.Ruhig => Ruhig, Laermstufe.Mittel => Mittel, _ => Laut }, text);
        }
        if (r.ImBau || w.Laerm.Regeln.Quellen.ContainsKey(r.ArtId)) return (Quelle, T("macht Lärm"));
        return (new Color(0.35f, 0.35f, 0.38f), "");
    }

    public static string StufenName(Laermstufe s) => s switch
    {
        Laermstufe.Ruhig => T("ruhig"),
        Laermstufe.Mittel => T("etwas laut"),
        _ => T("laut"),
    };

    /// <summary>Infofenster Zimmer: „Ruhe: etwas laut – am lautesten: Kleiner Imbiss“ (mit Messtechnik 1 die Zahl).</summary>
    public static string RuheZeile(Spielwelt w, Raum r)
    {
        if (w.Art != Spielart.Motel || !Zimmer(w, r)) return "";
        var l = w.Laerm.Tag(r);
        string wert = Genau(w) ? T("{0:0} von 100", l.Ruhe) : StufenName(l.Stufe);
        return l.Quelle is null || l.Stufe == Laermstufe.Ruhig && l.Wert < 1
            ? "\n" + T("Ruhe: {0}", wert)
            : "\n" + T("Ruhe: {0} – am lautesten: {1}", wert, l.Quelle);
    }
}
