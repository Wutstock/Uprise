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
            // Normans Test 0.6 (T-102): klar trennen, wer Lärm abbekommt (Zimmer) und wer ihn macht (Quelle).
            string text = Genau(w) ? T("Ruhe {0:0}", l.Ruhe) : T("hier {0}", StufenName(l.Stufe));
            return (l.Stufe switch { Laermstufe.Ruhig => Ruhig, Laermstufe.Mittel => Mittel, _ => Laut }, text);
        }
        if (r.ImBau || w.Laerm.Regeln.Quellen.ContainsKey(r.ArtId)) return (Quelle, T("Lärmquelle"));
        return (new Color(0.35f, 0.35f, 0.38f), "");
    }

    public static string StufenName(Laermstufe s) => s switch
    {
        Laermstufe.Ruhig => T("ruhig"),
        Laermstufe.Mittel => T("etwas laut"),
        _ => T("laut"),
    };

    /// <summary>Infofenster Zimmer: „Fenster ✔ (Komfort +10)“ oder „Kein Fenster: stickig (Gesundheit −20)“ (Stufe 0.6, Teil I).</summary>
    public static string FensterZeile(Spielwelt w, Raum r)
    {
        if (w.Art != Spielart.Motel || !Zimmer(w, r)) return "";
        var k = w.Raumklima.Regeln;
        return "\n" + (w.Raumklima.Fenster(r)
            ? T("Fenster ✔ (Komfort +{0:0})", k.FensterKomfort)
            : T("Kein Fenster: stickig (Gesundheit −{0:0})", k.StickigGesundheit));
    }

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

    private static readonly Color Warm = new("e07a30");
    private static readonly Color Kuehl = new("e8e8f0");
    private static readonly Color Kalt = new("3a6ac0");
    private static readonly Color Grau = new(0.35f, 0.35f, 0.38f);

    /// <summary>Ansicht „Wärme“: Gästezimmer orange warm, weiß kühl, blau kalt; außerhalb der Heizzeit grau.</summary>
    public static (Color Farbe, string Text)? Waerme(Spielwelt w, Raum r)
    {
        if (w.Art != Spielart.Motel) return null;
        if (!Zimmer(w, r)) return (Grau, "");
        if (w.Waerme.Stand(r, w.Kalender.Jahreszeit) is not { } st) return (Grau, T("keine Heizzeit"));
        string text = Genau(w) ? T("{0} ({1:+0.#;−0.#;0})", WaermeName(st.Stufe), st.Punkte) : WaermeName(st.Stufe);
        return (st.Stufe switch { Waermestufe.Warm => Warm, Waermestufe.Kuehl => Kuehl, _ => Kalt }, text);
    }

    public static string WaermeName(Waermestufe s) => s switch
    {
        Waermestufe.Warm => T("warm"),
        Waermestufe.Kuehl => T("kühl"),
        _ => T("kalt"),
    };

    /// <summary>Infofenster Zimmer im Herbst/Winter: „Wärme: kühl – 2 Außenwände, Fenster, 1 kalter Nachbar“.</summary>
    public static string WaermeZeile(Spielwelt w, Raum r)
    {
        if (w.Art != Spielart.Motel || !Zimmer(w, r) || w.Waerme.Stand(r, w.Kalender.Jahreszeit) is not { } st) return "";
        var gruende = new List<string>();
        if (st.Stufe == Waermestufe.Kalt && r.Heizkoerper != Heizkoerper.Keiner) gruende.Add(T("Heizkörper kalt"));
        else if (st.Stufe == Waermestufe.Kalt && !r.Ofen) gruende.Add(T("kein Ofen"));
        else if (st.Stufe == Waermestufe.Kalt) gruende.Add(T("Ofen aus"));
        if (st.Aussenwaende > 0) gruende.Add(st.Aussenwaende == 1 ? T("1 Außenwand") : T("{0} Außenwände", st.Aussenwaende));
        if (st.Fenster) gruende.Add(T("Fenster"));
        if (st.NachbarnWarm > 0) gruende.Add(T("{0} beheizte(r) Nachbar(n)", st.NachbarnWarm));
        if (st.NachbarnKalt > 0) gruende.Add(T("{0} kalte(r) Nachbar(n)", st.NachbarnKalt));
        string wert = Genau(w) ? T("{0}, {1:+0.#;−0.#;0} Punkte", WaermeName(st.Stufe), st.Punkte) : WaermeName(st.Stufe);
        string zeile = "\n" + T("Wärme: {0} – {1}", wert, string.Join(", ", gruende));
        if (st.Stufe == Waermestufe.Kuehl) zeile += T(" (Komfort −{0:0})", w.Waerme.Regeln.KuehlKomfortAbzug);
        return zeile + "\n" + T("Holz für den Ofen: {0:0} %", w.Waerme.Holzfaktor(r) * 100);
    }
}
