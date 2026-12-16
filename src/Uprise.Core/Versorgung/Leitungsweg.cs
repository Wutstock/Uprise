namespace Uprise.Core.Versorgung;

/// <summary>
/// Sucht einen Weg fuer eine Leitung um Ecken (Normans Test 0.8, T-177): Geht es nicht gerade, laeuft die Leitung entlang
/// von Decken, Waenden und Installationswaenden – so kurz wie moeglich, mit moeglichst wenig Knicken. Ergebnis sind gerade
/// Stuecke, die sich an den Knicken beruehren (und damit verbunden sind).
/// </summary>
public sealed class Leitungsweg
{
    /// <summary>Ein Knick kostet so viel wie dieser Umweg (Viertelmeter), damit der Weg ruhig aussieht.</summary>
    public const int KnickKosten = 4;

    /// <summary>So weit (Viertelmeter) darf der Weg seitlich ueber Start und Ziel hinaus ausholen.</summary>
    public const int Rand = 4 * Punkt.ViertelJeMeter;

    /// <summary>So weit (Viertelmeter) darf Start oder Ziel neben einem Traeger liegen (2,5 m: Raummitte bis Decke).</summary>
    public const int Fangweite = 10;

    /// <summary>Obergrenze fuer die Suche, damit das Ziehen fluessig bleibt (ein Haus hat viel weniger Traeger-Stuecke).</summary>
    public const int HoechstensSchritte = 60_000;

    private static readonly (int Dx, int Dy)[] Richtungen = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    private readonly Leitungsplatz _platz;

    public Leitungsweg(Leitungsplatz platz) => _platz = platz;

    /// <summary>
    /// Die Stuecke von <paramref name="start"/> nach <paramref name="ziel"/>, oder null, wenn es keinen Weg gibt.
    /// Liegt Start oder Ziel nicht selbst in einem Traeger (Klick neben die Installationswand, Ziel mitten im Raum), nimmt
    /// der Weg den naechsten Traegerpunkt, hoechstens <see cref="Fangweite"/> entfernt (Normans Test 0.8, T-180).
    /// </summary>
    public IReadOnlyList<Leitung>? Finden(Medium medium, string materialId, Punkt start, Punkt ziel, IEnumerable<Leitung> vorhandene)
    {
        if (start == ziel) return null;
        var karte = _platz.Karte();
        var pruefer = _platz.Pruefer(medium, materialId, vorhandene, karte);
        int x0 = Math.Min(start.X, ziel.X) - Rand, x1 = Math.Max(start.X, ziel.X) + Rand;
        int y0 = Math.Min(start.Y, ziel.Y) - Rand, y1 = Math.Max(start.Y, ziel.Y) + Rand;
        bool Frei(Punkt a, Punkt b) => a.X == b.X ? pruefer(true, a.X, Math.Min(a.Y, b.Y)) : pruefer(false, a.Y, Math.Min(a.X, b.X));
        bool AmTraeger(Punkt p) => Richtungen.Any(d => Frei(p, new Punkt(p.X + d.Dx, p.Y + d.Dy)));

        if (!AmTraeger(start))
        {
            Punkt? naechster = null;
            double best = Fangweite + 0.001;
            for (int x = start.X - Fangweite; x <= start.X + Fangweite; x++)
                for (int y = start.Y - Fangweite; y <= start.Y + Fangweite; y++)
                {
                    var p = new Punkt(x, y);
                    double d = Abstand(p, start);
                    if (d < best && AmTraeger(p)) (best, naechster) = (d, p);
                }
            if (naechster is not { } s) return null;
            start = s;
        }

        // Dijkstra ueber (Punkt, Richtung); Richtung 4 = am Start noch ohne Richtung. Kommt der Weg nicht genau ans Ziel,
        // endet er am erreichbaren Punkt, der dem Ziel am naechsten liegt.
        var kosten = new Dictionary<(Punkt, int), int> { [(start, 4)] = 0 };
        var vorher = new Dictionary<(Punkt, int), (Punkt, int)>();
        var offen = new PriorityQueue<(Punkt P, int R), int>();
        offen.Enqueue((start, 4), 0);
        (Punkt P, int R)? bester = null;
        double besterAbstand = Fangweite + 0.001;
        int schritte = 0;
        while (offen.TryDequeue(out var zustand, out int k) && schritte++ < HoechstensSchritte)
        {
            if (kosten.TryGetValue(zustand, out int bekannt) && bekannt < k) continue;
            if (zustand.P == ziel)
            {
                bester = zustand;
                break;
            }
            double abstand = Abstand(zustand.P, ziel);
            if (zustand.R < 4 && abstand < besterAbstand) (besterAbstand, bester) = (abstand, zustand);
            for (int r = 0; r < 4; r++)
            {
                var (dx, dy) = Richtungen[r];
                var q = new Punkt(zustand.P.X + dx, zustand.P.Y + dy);
                if (q.X < x0 || q.X > x1 || q.Y < y0 || q.Y > y1) continue;
                if (zustand.R < 4 && (zustand.R ^ 1) == r) continue; // nicht umkehren
                if (!Frei(zustand.P, q)) continue;
                int neu = k + 1 + (zustand.R < 4 && zustand.R != r ? KnickKosten : 0);
                var naechster = (q, r);
                if (kosten.TryGetValue(naechster, out int alt) && alt <= neu) continue;
                kosten[naechster] = neu;
                vorher[naechster] = zustand;
                offen.Enqueue(naechster, neu);
            }
        }
        return bester is { } ende ? Stuecke(medium, materialId, Pfad(vorher, ende)) : null;
    }

    private static double Abstand(Punkt a, Punkt b) => Math.Sqrt((double)(a.X - b.X) * (a.X - b.X) + (double)(a.Y - b.Y) * (a.Y - b.Y));

    private static List<Punkt> Pfad(Dictionary<(Punkt, int), (Punkt, int)> vorher, (Punkt, int) ende)
    {
        var punkte = new List<Punkt> { ende.Item1 };
        var z = ende;
        while (vorher.TryGetValue(z, out var v))
        {
            punkte.Add(v.Item1);
            z = v;
        }
        punkte.Reverse();
        return punkte;
    }

    /// <summary>Fasst die Viertelmeter-Schritte zu geraden Stuecken zusammen (ein Stueck je Richtung).</summary>
    private static IReadOnlyList<Leitung> Stuecke(Medium medium, string materialId, List<Punkt> punkte)
    {
        var stuecke = new List<Leitung>();
        var anfang = punkte[0];
        for (int i = 1; i < punkte.Count; i++)
        {
            bool letzter = i == punkte.Count - 1;
            bool knick = !letzter && (punkte[i + 1].X - punkte[i].X != punkte[i].X - punkte[i - 1].X
                                      || punkte[i + 1].Y - punkte[i].Y != punkte[i].Y - punkte[i - 1].Y);
            if (!letzter && !knick) continue;
            stuecke.Add(Leitung.Gerade(0, medium, materialId, anfang, punkte[i], fertig: false));
            anfang = punkte[i];
        }
        return stuecke;
    }
}
