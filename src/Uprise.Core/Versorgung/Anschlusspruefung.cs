using Uprise.Core.Welt;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Wo ein Raum an eine Leitung anschliesst (Bauplan 0.5, Abschnitt 5.2): eine fertige Leitung laeuft durch die Decke ueber
/// ihm (auch in seiner Zwischendecke), die Decke unter ihm (waagrecht, ueber mindestens 1 m seiner Breite) oder eine seiner Seitenwaende (senkrecht).
/// Kein Steckdosen-Teil, kein Klick. Anschlusspunkt: auf dem 1-m-Raster, moeglichst mittig.
/// </summary>
public static class Anschlusspruefung
{
    public static IReadOnlyList<Anschluss> Anschlusspunkte(Raum r, int raumhoeheM, IEnumerable<Leitung> leitungen)
    {
        int vier = Punkt.ViertelJeMeter;
        int boden = r.BodenM(raumhoeheM) * vier, decke = (r.BodenM(raumhoeheM) + raumhoeheM) * vier;
        int von = r.VonM * vier, bis = r.BisM * vier;
        var punkte = new List<Anschluss>();
        foreach (var l in leitungen.Where(l => l.Fertig))
        {
            if (!l.IstSenkrecht && (l.Start.Y == boden || l.Start.Y == decke || l.Start.Y == decke - 1))
            {
                int a = Math.Max(von, l.Start.X), b = Math.Min(bis, l.Ende.X);
                if (b - a < vier) continue;
                int mitte = Math.Clamp((von + bis) / 2 / vier * vier, (a + vier - 1) / vier * vier, b / vier * vier);
                punkte.Add(new Anschluss(new Punkt(mitte, l.Start.Y), l.Id));
            }
            else if (l.IstSenkrecht && (l.Start.X == von || l.Start.X == bis))
            {
                int a = Math.Max(boden, l.Start.Y), b = Math.Min(decke, l.Ende.Y);
                if (b - a < vier) continue;
                int mitte = Math.Clamp((boden + decke) / 2 / vier * vier, (a + vier - 1) / vier * vier, b / vier * vier);
                punkte.Add(new Anschluss(new Punkt(l.Start.X, mitte), l.Id));
            }
        }
        return punkte.Distinct().ToList();
    }
}
