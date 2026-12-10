using Uprise.Core.Boden;

namespace Uprise.Core.Welt;

/// <summary>
/// Legt das Startgrundstueck und das heruntergekommene Holzmotel an (Bauplan 0.4, Abschnitte 5 und 6):
/// ein Stockwerk, je Raumgrenze eine Holzstuetze, darueber eine durchgehende Holzdecke. Die Raeume selbst kommen mit Teil C.
/// </summary>
public static class Startmotel
{
    /// <summary>Lehm ueber die ganze Breite, an einer zufaelligen Stelle rechts vom Motel eine Moorlinse.</summary>
    public static Bodenkarte Grundstueck(Startwerte s, int startzahl)
    {
        var zufall = new Random(startzahl);
        var l = s.Moorlinse;
        int breite = zufall.Next(l.BreiteMinM, l.BreiteMaxM + 1);
        int von = zufall.Next(Math.Max(l.AbM, s.MotelLinksM + s.MotelBreiteM + 1), s.GrundstueckBreiteM - breite + 1);
        int dicke = zufall.Next(l.DickeMinM, l.DickeMaxM + 1);
        var lehm = new[] { new Schicht(s.Bodenart, Schicht.Endlos) };
        var moor = new[] { new Schicht("moor", dicke), new Schicht(s.Bodenart, Schicht.Endlos) };
        var abschnitte = new List<Bodenabschnitt> { new(0, von, lehm), new(von, von + breite, moor) };
        if (von + breite < s.GrundstueckBreiteM) abschnitte.Add(new(von + breite, s.GrundstueckBreiteM, lehm));
        return new Bodenkarte(abschnitte, startzahl);
    }

    /// <summary>Baut das Tragwerk des Motels in ein leeres Bauwerk.</summary>
    public static void Bauen(Bauwerk bw, Startwerte s)
    {
        int hoehe = Raster.StockwerkMeter * Punkt.ViertelJeMeter;
        int x = s.MotelLinksM * Punkt.ViertelJeMeter;
        int rechts = x + s.MotelBreiteM * Punkt.ViertelJeMeter;
        foreach (int kante in Kanten(s))
            Setzen(bw, BauteilArt.Stuetze, s.MotelMaterial, new Punkt(kante, 0), new Punkt(kante, hoehe));
        Setzen(bw, BauteilArt.Decke, s.MotelMaterial, new Punkt(x, hoehe), new Punkt(rechts, hoehe));
    }

    /// <summary>Richtet die Raeume des Startmotels im Erdgeschoss ein (Zustand 60 %, ein Zimmer kaputt).</summary>
    /// <summary>Das alte Tragwerk hat denselben Zustand wie die Raeume (60 %, traegt also nur 80 %).</summary>
    public static void Abnutzen(Bauwerk bw, Startwerte s) =>
        bw.ZustaendeSetzen(bw.Bauteile.Select(b => (b.Id, s.MotelZustand)).ToList());

    public static void RaeumeEinrichten(Raumplan plan, Startwerte s)
    {
        int x = s.MotelLinksM;
        foreach (var r in s.Raeume)
        {
            plan.Einsetzen(new Raum(plan.NaechsteId, r.Art, x, x + r.BreiteM, 0, s.MotelZustand, r.Kaputt));
            x += r.BreiteM;
        }
    }

    /// <summary>Hausanschluss an der linken Aussenwand, auf Hoehe der Decke ueber dem Erdgeschoss (Bauplan 0.5, 5.1; A15).</summary>
    public static Punkt HausanschlussOrt(Startwerte s) =>
        new(s.MotelLinksM * Punkt.ViertelJeMeter, Raster.StockwerkMeter * Punkt.ViertelJeMeter);

    /// <summary>
    /// Alte Leitungen in der Decke (Bauplan 0.5, Abschnitt 8; Zustand wie das Motel): ein duennes Kabel bis zum Ende der Zimmer
    /// (Rezeption und Zimmer), ein zweites bis ganz hinten (Bad, Abstellraum) und ein Bleirohr ueber alles.
    /// Jeder Raum haengt am kuerzesten Kabel, das ueber ihm liegt.
    /// </summary>
    public static void LeitungenVerlegen(Versorgung.Leitungsplan plan, Startwerte s)
    {
        var start = HausanschlussOrt(s);
        int ende = (s.MotelLinksM + s.MotelBreiteM) * Punkt.ViertelJeMeter;
        int zimmerEnde = start.X;
        int x = start.X;
        foreach (var r in s.Raeume)
        {
            x += r.BreiteM * Punkt.ViertelJeMeter;
            if (r.Art is "rezeption" || r.Art.StartsWith("zimmer")) zimmerEnde = x;
        }
        void Legen(Versorgung.Medium m, string material, int bis) =>
            plan.Einsetzen(Versorgung.Leitung.Gerade(plan.NaechsteId, m, material, start, start with { X = bis }, s.MotelZustand));
        Legen(Versorgung.Medium.Strom, "kupfer_duenn", zimmerEnde);
        Legen(Versorgung.Medium.Strom, "kupfer_duenn", ende);
        Legen(Versorgung.Medium.Wasser, "blei", ende);
    }

    /// <summary>Raumgrenzen in Viertelmetern, von der linken bis zur rechten Aussenkante.</summary>
    public static IEnumerable<int> Kanten(Startwerte s)
    {
        int x = s.MotelLinksM;
        yield return x * Punkt.ViertelJeMeter;
        foreach (var r in s.Raeume)
        {
            x += r.BreiteM;
            yield return x * Punkt.ViertelJeMeter;
        }
    }

    private static void Setzen(Bauwerk bw, BauteilArt art, string material, Punkt a, Punkt b)
    {
        if (bw.Hinzufuegen(art, material, a, b, out var grund) is null)
            throw new InvalidOperationException($"Startmotel passt nicht: {grund}");
    }
}
