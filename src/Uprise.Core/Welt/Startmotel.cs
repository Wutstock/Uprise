using Uprise.Core.Boden;

namespace Uprise.Core.Welt;

/// <summary>
/// Legt das Startgrundstueck und das heruntergekommene Holzmotel an (Bauplan 0.4, Abschnitte 5 und 6):
/// ein Stockwerk, je Raumgrenze eine Holzstuetze, darueber eine durchgehende Holzdecke. Die Raeume selbst kommen mit Teil C.
/// </summary>
public static class Startmotel
{
    /// <summary>
    /// Boden je Spiel (Paket Welt und Untergrund, Teil A): Schichten aus Lehm, Sand und Kies ueber Fels, dazu Moorlinsen
    /// rechts vom Motel. Gleiche Startzahl, gleicher Boden.
    /// </summary>
    public static Bodenkarte Grundstueck(Startwerte s, int startzahl, Bodenregeln? regeln = null) =>
        new Bodenerzeuger(regeln ?? Bodenregeln.Standard())
            .Erzeugen(s.GrundstueckBreiteM, s.MotelLinksM, s.MotelLinksM + s.MotelBreiteM, startzahl);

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
    /// Alte Leitungen in der Decke (Bauplan 0.5, Abschnitt 8; Zustand wie das Motel): ein duennes Kabel und ein Bleirohr
    /// ueber alles. Je Decke nur eine Leitung je Art (Norman 10.12.2026, T-97).
    /// </summary>
    public static void LeitungenVerlegen(Versorgung.Leitungsplan plan, Startwerte s)
    {
        var start = HausanschlussOrt(s);
        int ende = (s.MotelLinksM + s.MotelBreiteM) * Punkt.ViertelJeMeter;
        void Legen(Versorgung.Medium m, string material, int bis) =>
            plan.Einsetzen(Versorgung.Leitung.Gerade(plan.NaechsteId, m, material, start, start with { X = bis }, s.MotelZustand));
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
