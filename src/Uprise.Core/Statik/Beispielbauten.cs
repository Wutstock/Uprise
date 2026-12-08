namespace Uprise.Core.Statik;

/// <summary>Ein fertiger Bau zum Anschauen, passend zu einem Prueffall (Bauplan 0.2, Abschnitt 6).</summary>
public sealed record Beispielbau(string Name, string Erklaerung, Action<Bauwerk> Bauen);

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
        new("1 · Eine Stütze mit Last",
            "Eine Stahlbetonstütze mit 5 t Sandsäcken obendrauf. Alles, was oben drückt, kommt unten im Boden an.",
            bw =>
            {
                Stuetze(bw, "stahlbeton", 20, 0, 3);
                Last(bw, 20, 3, 5);
            }),
        new("2 · Zwei Stützen teilen sich die Last",
            "Ein Stahlträger auf zwei Stützen, 5 t genau in der Mitte: Jede Stütze trägt die Hälfte.",
            bw =>
            {
                Stuetze(bw, "stahl", 20, 0, 3);
                Stuetze(bw, "stahl", 24, 0, 3);
                Traeger(bw, "stahl", 20, 24, 3);
                Last(bw, 22, 3, 5);
            }),
        new("3 · Träger mit Last in der Mitte",
            "Ein 6 m langer Stahlträger mit 2 t in der Mitte. In der Mitte biegt er sich am stärksten durch.",
            bw =>
            {
                Stuetze(bw, "stahl", 20, 0, 3);
                Stuetze(bw, "stahl", 26, 0, 3);
                Traeger(bw, "stahl", 20, 26, 3);
                Last(bw, 23, 3, 2);
            }),
        new("4 · Materialvergleich",
            "Dreimal derselbe Bau mit 4 m Spannweite: Holz, Stahlbeton, Stahl. Holz ist am stärksten ausgelastet, Stahl am wenigsten.",
            bw =>
            {
                Rahmen(bw, "holz", 10, 4);
                Rahmen(bw, "stahlbeton", 22, 4);
                Rahmen(bw, "stahl", 34, 4);
            }),
        new("5 · Überstand (Kragarm)",
            "Ein Stahlträger ragt 3 m über die rechte Stütze hinaus, vorne hängt 1 t. Über der Stütze ist die Biegung am größten.",
            bw =>
            {
                Stuetze(bw, "stahl", 20, 0, 3);
                Stuetze(bw, "stahl", 24, 0, 3);
                Traeger(bw, "stahl", 20, 27, 3);
                Last(bw, 27, 3, 1);
            }),
        new("6 · Überlastete Stütze",
            "Eine Holzstütze unter 30 t: Sie wird rot und bekommt ein Warnzeichen. Einstürzen kann sie erst ab Stufe 0.3.",
            bw =>
            {
                Stuetze(bw, "holz", 20, 0, 3);
                Last(bw, 20, 3, 30);
            }),
        new("8 · Ungleich belasteter Bau",
            "Rechts steht ein zweites Stockwerk: Die rechte Seite gibt mehr Gewicht in den Boden.",
            bw =>
            {
                Stuetze(bw, "stahlbeton", 20, 0, 3);
                Stuetze(bw, "stahlbeton", 26, 0, 3);
                Decke(bw, "stahlbeton", 20, 26, 3);
                Stuetze(bw, "stahlbeton", 23, 3, 6);
                Stuetze(bw, "stahlbeton", 26, 3, 6);
                Decke(bw, "stahlbeton", 23, 26, 6);
            }),
        new("11 · Größte Spannweiten",
            "Decken mit Gästelast so weit wie möglich ohne Stütze in der Mitte: Holz 5 m, Stahlbeton 10 m, Stahl 12 m. Alle knapp unter 100 %.",
            bw =>
            {
                Rahmen(bw, "holz", 6, 5);
                Rahmen(bw, "stahlbeton", 18, 10);
                Rahmen(bw, "stahl", 36, 12);
            }),
        new("12 · Wie hoch geht es?",
            "Türme aus einem Material: Holz 4 Stockwerke, Mauerwerk (mit Holzdecken) 5, Stahlbeton 18. Noch eins mehr wäre überlastet.",
            bw =>
            {
                Turm(bw, 6, 4, "holz", BauteilArt.Stuetze, "holz");
                Turm(bw, 20, 5, "mauerwerk", BauteilArt.Wand, "holz");
                Turm(bw, 36, 18, "stahlbeton", BauteilArt.Stuetze, "stahlbeton");
            }),
        new("13 · Mauerwerk reißt",
            "Ein langer Überstand hebelt die linke Mauerwerksstütze nach oben. Mauerwerk hält keinen Zug aus: Risszeichen.",
            bw =>
            {
                Stuetze(bw, "mauerwerk", 20, 0, 3);
                Stuetze(bw, "stahl", 22, 0, 3);
                Traeger(bw, "stahl", 20, 26, 3);
                Last(bw, 26, 3, 2);
            }),
    };

    /// <summary>Ersetzt den Bau durch das Beispiel.</summary>
    public static void Laden(Bauwerk bw, Beispielbau beispiel)
    {
        bw.Leeren();
        beispiel.Bauen(bw);
    }
}
