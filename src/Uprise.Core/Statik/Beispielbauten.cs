using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Boden;

namespace Uprise.Core.Statik;

/// <summary>Ein fertiger Bau zum Anschauen, passend zu einem Prueffall (Bauplan 0.2 Abschnitt 6, Bauplan 0.3 Abschnitt 7).</summary>
/// <param name="Boden">Boden des Beispiels; ohne Angabe ueberall Fels (dann sinkt nichts ein).</param>
public sealed record Beispielbau(string Name, string Erklaerung, Action<Bauwerk> Bauen, Func<Bodenkarte>? Boden = null);

/// <summary>
/// Beispielbauten fuer die Statik-Ansicht. Alles wird ueber die normalen Bauregeln gesetzt
/// (<see cref="Bauwerk.Hinzufuegen"/>), damit jedes Beispiel auch von Hand baubar ist.
/// </summary>
public static class Beispielbauten
{
    private static Punkt M(double x, double y) => Punkt.AusMetern(x, y);

    private static void S(Bauwerk bw, BauteilArt art, string mat, double x1, double y1, double x2, double y2)
    {
        if (bw.Hinzufuegen(art, mat, M(x1, y1), M(x2, y2), out var grund) is null)
            throw new InvalidOperationException($"Beispiel passt nicht: {Bauteil.ArtName(art)} {mat} ({x1}|{y1})–({x2}|{y2}): {grund}");
    }

    private static void Stuetze(Bauwerk bw, string mat, double x, double y1, double y2) => S(bw, BauteilArt.Stuetze, mat, x, y1, x, y2);
    private static void Wand(Bauwerk bw, string mat, double x, double y1, double y2) => S(bw, BauteilArt.Wand, mat, x, y1, x, y2);
    private static void Traeger(Bauwerk bw, string mat, double x1, double x2, double y) => S(bw, BauteilArt.Traeger, mat, x1, y, x2, y);
    private static void Decke(Bauwerk bw, string mat, double x1, double x2, double y) => S(bw, BauteilArt.Decke, mat, x1, y, x2, y);

    private static void Fundament(Bauwerk bw, string mat, double x1, double x2, int tiefe)
    {
        if (bw.Hinzufuegen(BauteilArt.Fundament, mat, M(x1, 0), M(x2, 0), out var grund, tiefe) is null)
            throw new InvalidOperationException($"Beispiel-Fundament passt nicht: {grund}");
    }

    private static readonly Schicht[] MoorUeberLehm = { new("moor", 2), new("lehm", 5), new("fels", Schicht.Endlos) };

    /// <summary>Holzhaus mit zwei Feldern zu 3 m und zwei Stockwerken, ab x.</summary>
    private static void Holzhaus(Bauwerk bw, double x, int stockwerke = 2) =>
        Turm(bw, x, stockwerke, "holz", BauteilArt.Stuetze, "holz");

    private static void Last(Bauwerk bw, double x, double y, double tonnen)
    {
        if (bw.TestlastSetzen(M(x, y), tonnen, out var grund) is null)
            throw new InvalidOperationException($"Beispiel-Testlast passt nicht: {grund}");
    }

    /// <summary>Zwei Stuetzen (3 m) und eine Decke aus einem Material, ab x.</summary>
    private static void Rahmen(Bauwerk bw, string mat, double x, double spannweite)
    {
        Stuetze(bw, mat, x, 0, 3);
        Stuetze(bw, mat, x + spannweite, 0, 3);
        Decke(bw, mat, x, x + spannweite, 3);
    }

    /// <summary>Turm mit zwei Feldern zu 3 m und einer Decke je Stockwerk.</summary>
    private static void Turm(Bauwerk bw, double x, int stockwerke, string traegt, BauteilArt art, string decke)
    {
        for (int s = 0; s < stockwerke; s++)
        {
            foreach (double dx in new[] { 0.0, 3, 6 })
                S(bw, art, traegt, x + dx, 3 * s, x + dx, 3 * s + 3);
            Decke(bw, decke, x, x + 6, 3 * s + 3);
        }
    }

    public static IReadOnlyList<Beispielbau> Alle { get; } = new List<Beispielbau>
    {
        new(T("1 · Eine Stütze mit Last"),
            T("Eine Stahlbetonstütze mit 5 t Sandsäcken obendrauf. Alles, was oben drückt, kommt unten im Boden an."),
            bw =>
            {
                Stuetze(bw, "stahlbeton", 20, 0, 3);
                Last(bw, 20, 3, 5);
            }),
        new(T("2 · Zwei Stützen teilen sich die Last"),
            T("Ein Stahlträger auf zwei Stützen, 5 t genau in der Mitte: Jede Stütze trägt die Hälfte."),
            bw =>
            {
                Stuetze(bw, "stahl", 20, 0, 3);
                Stuetze(bw, "stahl", 24, 0, 3);
                Traeger(bw, "stahl", 20, 24, 3);
                Last(bw, 22, 3, 5);
            }),
        new(T("3 · Träger mit Last in der Mitte"),
            T("Ein 6 m langer Stahlträger mit 2 t in der Mitte. In der Mitte biegt er sich am stärksten durch."),
            bw =>
            {
                Stuetze(bw, "stahl", 20, 0, 3);
                Stuetze(bw, "stahl", 26, 0, 3);
                Traeger(bw, "stahl", 20, 26, 3);
                Last(bw, 23, 3, 2);
            }),
        new(T("4 · Materialvergleich"),
            T("Dreimal derselbe Bau mit 4 m Spannweite: Holz, Stahlbeton, Stahl. Holz ist am stärksten ausgelastet, Stahl am wenigsten."),
            bw =>
            {
                Rahmen(bw, "holz", 10, 4);
                Rahmen(bw, "stahlbeton", 22, 4);
                Rahmen(bw, "stahl", 34, 4);
            }),
        new(T("5 · Überstand (Kragarm)"),
            T("Ein Stahlträger ragt 3 m über die rechte Stütze hinaus, vorne hängt 1 t. Über der Stütze ist die Biegung am größten."),
            bw =>
            {
                Stuetze(bw, "stahl", 20, 0, 3);
                Stuetze(bw, "stahl", 24, 0, 3);
                Traeger(bw, "stahl", 20, 27, 3);
                Last(bw, 27, 3, 1);
            }),
        new(T("6 · Überlastete Stütze"),
            T("Eine Holzstütze unter 27 t (etwa 110 %): Sie knarzt, die Warnmeldung kommt, und nach knapp 3 Spielstunden (bei 1× etwa anderthalb Minuten) bricht sie. Nimm vorher die Last weg, dann hält sie."),
            bw =>
            {
                Stuetze(bw, "holz", 20, 0, 3);
                Last(bw, 20, 3, 27);
            }),
        new(T("7 · Stütze entfernen"),
            T("Drei Holzstützen unter einer Decke. Reiß die mittlere ab (Werkzeug Abriss): Die Decke liegt dann nur noch außen auf, kommt auf etwa 110 %, knarzt und bricht nach ein paar Spielstunden. Strg+Z holt die Stütze zurück."),
            bw =>
            {
                Stuetze(bw, "holz", 20, 0, 3);
                Stuetze(bw, "holz", 22.75, 0, 3);
                Stuetze(bw, "holz", 25.5, 0, 3);
                Decke(bw, "holz", 20, 25.5, 3);
            }),
        new(T("8 · Ungleich belasteter Bau"),
            T("Rechts steht ein zweites Stockwerk: Die rechte Seite gibt mehr Gewicht in den Boden."),
            bw =>
            {
                Stuetze(bw, "stahlbeton", 20, 0, 3);
                Stuetze(bw, "stahlbeton", 26, 0, 3);
                Decke(bw, "stahlbeton", 20, 26, 3);
                Stuetze(bw, "stahlbeton", 23, 3, 6);
                Stuetze(bw, "stahlbeton", 26, 3, 6);
                Decke(bw, "stahlbeton", 23, 26, 6);
            }),
        new(T("11 · Größte Spannweiten"),
            T("Decken mit Gästelast so weit wie möglich ohne Stütze in der Mitte: Holz 5 m, Stahlbeton 10 m, Stahl 12 m. Alle knapp unter 100 %."),
            bw =>
            {
                Rahmen(bw, "holz", 6, 5);
                Rahmen(bw, "stahlbeton", 18, 10);
                Rahmen(bw, "stahl", 36, 12);
            }),
        new(T("12 · Wie hoch geht es?"),
            T("Türme aus einem Material: Holz 4 Stockwerke, Mauerwerk (mit Holzdecken) 5, Stahlbeton 18. Noch eins mehr wäre überlastet."),
            bw =>
            {
                Turm(bw, 6, 4, "holz", BauteilArt.Stuetze, "holz");
                Turm(bw, 20, 5, "mauerwerk", BauteilArt.Wand, "holz");
                Fundament(bw, "stahlbeton", 35.5, 42.5, 1);
                Turm(bw, 36, 18, "stahlbeton", BauteilArt.Stuetze, "stahlbeton");
            }),
        new(T("13 · Mauerwerk reißt"),
            T("Ein langer Überstand hebelt die linke Mauerwerksstütze nach oben. Mauerwerk hält keinen Zug aus: Risszeichen. Ab Stufe 0.3 zählt der Riss wie 100 % Überlast: Nach 3 Spielstunden bricht die Stütze, der Träger fällt mit."),
            bw =>
            {
                Stuetze(bw, "mauerwerk", 20, 0, 3);
                Stuetze(bw, "stahl", 22, 0, 3);
                Traeger(bw, "stahl", 20, 26, 3);
                Last(bw, 26, 3, 2);
            }),
        new(T("17 · Extreme Überlast"),
            T("Ein Holzträger mit 5 t Sandsäcken hält gerade noch (etwa 95 %). Stell mit dem Werkzeug Testlast noch 5 t daneben: Über 150 % bricht er sofort, ohne Vorwarnung."),
            bw =>
            {
                Stuetze(bw, "holz", 20, 0, 3);
                Stuetze(bw, "holz", 24, 0, 3);
                Traeger(bw, "holz", 20, 24, 3);
                Last(bw, 22, 3, 5);
            }),
        new(T("21 · Holzhaus auf Moor"),
            T("Ein Holzhaus ohne Fundament direkt auf Moor. Die Füße drücken zu stark: Das Haus versinkt jeden Tag ein paar Zentimeter im Moor. Die Last verteilt sich dabei um, darum bleibt es heil. Lass die Zeit mit 4× laufen."),
            bw => Holzhaus(bw, 20),
            () => Bodenkarte.Einheitlich("moor")),
        new(T("22 · Tiefes Fundament"),
            T("Zweimal dasselbe Holzhaus, oben liegen 2 m Moor, darunter Lehm. Links 1 m tiefe Fundamente: Sie stehen noch im Moor und sinken ein. Rechts 3 m tief: Sie reichen in den Lehm, das Haus bleibt, wo es ist. Probebohrung zeigt die Schichten."),
            bw =>
            {
                foreach (double x in new[] { 12.0, 15, 18 }) Fundament(bw, "mauerwerk", x - 0.25, x + 0.25, 1);
                Holzhaus(bw, 12, 3);
                foreach (double x in new[] { 36.0, 39, 42 }) Fundament(bw, "mauerwerk", x - 0.25, x + 0.25, 3);
                Holzhaus(bw, 36, 3);
            },
            () => new Bodenkarte(new[] { new Bodenabschnitt(0, Raster.BaugelaendeBreiteMeter, MoorUeberLehm) }, 3)),
        new(T("23 · Halb Fels, halb Moor"),
            T("Ein Stahlbetonturm mit 10 Stockwerken auf einem durchgehenden Fundament. Links Fels, rechts Moor: Die rechte Seite sinkt ein, der Turm kippt langsam. Erst klemmen die Türen, dann wird es gefährlich, am Ende gibt er nach."),
            bw =>
            {
                Fundament(bw, "stahlbeton", 25.5, 34.5, 1);
                for (int s = 0; s < 10; s++)
                {
                    foreach (double dx in new[] { 0.0, 4, 8 }) Stuetze(bw, "stahlbeton", 26 + dx, 3 * s, 3 * s + 3);
                    Decke(bw, "stahlbeton", 26, 34, 3 * s + 3);
                }
            },
            () => Bodenkarte.Geteilt(30, new[] { new Schicht("fels", Schicht.Endlos) }, MoorUeberLehm)),
    };

    /// <summary>Ersetzt den Bau durch das Beispiel.</summary>
    public static void Laden(Bauwerk bw, Beispielbau beispiel)
    {
        bw.Leeren();
        bw.Grundstueck.BodenSetzen(beispiel.Boden?.Invoke() ?? Bodenkarte.Einheitlich("fels"));
        beispiel.Bauen(bw);
    }
}
