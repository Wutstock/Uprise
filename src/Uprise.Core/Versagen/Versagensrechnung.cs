using Uprise.Core.Statik;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versagen;

/// <summary>
/// Versagen mit Vorwarnung (Designreferenz 5.5, Bauplan 0.3 Abschnitt 3): Haltezeit, sofortiger Bruch,
/// Einsturzkette mit Lastumlagerung.
/// </summary>
public static class Versagensrechnung
{
    /// <summary>Auslastung, mit der das Versagen rechnet: Ein Mauerwerksriss zaehlt wie 100 %.</summary>
    public static double Wirksam(TeilErgebnis t, Regelwerk r) =>
        t.AufDemBoden ? 0 : t.Riss ? Math.Max(t.Auslastung, r.RissZaehltAls) : t.Auslastung;

    /// <summary>Spielstunden, bis das Teil bricht, wenn es so belastet bleibt; unendlich, wenn es nicht ueberlastet ist.</summary>
    public static double RestStunden(Bauwerk bw, Bauteil teil, TeilErgebnis t)
    {
        double w = Wirksam(t, bw.Regeln);
        if (w > bw.Regeln.SofortAb) return 0;
        double h = bw.Regeln.HaltezeitStunden(w, teil.MaterialId);
        return double.IsInfinity(h) ? h : Math.Max(0, (1 - bw.SchadenVon(teil.Id)) * h);
    }

    /// <summary>
    /// Kurzer Text direkt am ueberlasteten Teil (Norman 10.12.2026, T-37): „bricht in ~3 Std.“, unter einer Stunde
    /// „bricht gleich!“; null, wenn es nicht bricht. Ab 24 Std. in Tagen.
    /// </summary>
    public static string? BrichtInText(double stunden)
    {
        if (double.IsInfinity(stunden) || double.IsNaN(stunden)) return null;
        if (stunden < 1) return T("bricht gleich!");
        if (stunden < 24) return T("bricht in ~{0:0} Std.", Math.Round(stunden));
        return T("bricht in ~{0:0} Tagen", Math.Round(stunden / 24));
    }

    /// <summary>Teile, die gerade so stark ueberlastet sind, dass sie sofort brechen (ueber 150 %).</summary>
    public static List<int> SofortBrueche(Bauwerk bw)
    {
        var statik = bw.Statik;
        if (statik.Fehler is not null) return new List<int>();
        return statik.Teile.Values.Where(t => Wirksam(t, bw.Regeln) > bw.Regeln.SofortAb).Select(t => t.Id).ToList();
    }

    /// <summary>
    /// Laesst die Teile brechen und rechnet die Folgen durch: Was nicht mehr aufliegt, faellt mit; was jetzt ueber 150 %
    /// kommt, bricht sofort; bis der Rest steht (OF-032: die Rechnung entscheidet). Gebrochene Teile werden zu Truemmern.
    /// </summary>
    /// <param name="abriss">Dieses Teil wird geplant abgerissen und hinterlaesst keine Truemmer.</param>
    /// <param name="ueberlastet">Die Teile in <paramref name="brechen"/> brechen wegen Ueberlast (nicht, weil sie haengen):
    /// lange Decken und Traeger brechen dann nur im schlimmsten Feld (R14-2).</param>
    public static Einsturz Kette(Bauwerk bw, IEnumerable<int> brechen, int? abriss = null, bool ueberlastet = true)
    {
        var teile = new List<Bauteil>();
        var geteilt = new List<Bauteil>();
        var neu = new List<Bauteil>();
        var lasten = new List<Testlast>();
        var truemmer = new List<Truemmer>();
        var naechste = brechen.Distinct().ToList();
        if (abriss is { } a && bw.Finde(a) is { } geplant && bw.Entfernen(a)) teile.Add(geplant);

        for (int runde = 0; runde < 100; runde++)
        {
            foreach (int kandidat in naechste)
            {
                int id = kandidat;
                if (ueberlastet && Feldteilung.Teilen(bw, id) is { } teilung)
                {
                    geteilt.Add(teilung.Alt);
                    neu.AddRange(teilung.Neu);
                    id = teilung.Bricht.Id;
                }
                if (bw.Finde(id) is not { } teil || !bw.Entfernen(id)) continue;
                teile.Add(teil);
                truemmer.Add(bw.Grundstueck.TruemmerAblegen(teil, bw.GewichtTonnen(teil)));
            }

            var liste = bw.Bauteile.ToList();
            var stehend = Tragpruefung.StehendeBauteile(liste);
            foreach (var last in bw.Testlasten.ToList())
            {
                if (bw.TestlastGetragen(last, stehend)) continue;
                bw.TestlastEntfernen(last.Id);
                lasten.Add(last);
            }
            naechste = liste.Where(b => !stehend.Contains(b.Id)).Select(b => b.Id).ToList();
            ueberlastet = naechste.Count == 0;
            if (naechste.Count == 0) naechste = SofortBrueche(bw);
            if (naechste.Count == 0) break;
        }
        if (teile.Count == 0 && lasten.Count == 0) return Einsturz.Keiner;
        bw.EinsturzMelden();
        return new Einsturz(teile, lasten, truemmer) { Geteilt = geteilt, Neu = neu };
    }

    /// <summary>Nach einer Aenderung: was jetzt sofort bricht oder nicht mehr aufliegt.</summary>
    public static Einsturz Sofort(Bauwerk bw)
    {
        var haengend = Tragpruefung.HaengendeBauteile(bw.Bauteile).ToList();
        var brechen = haengend.Count > 0 ? haengend : SofortBrueche(bw);
        return brechen.Count == 0 ? Einsturz.Keiner : Kette(bw, brechen, ueberlastet: haengend.Count == 0);
    }
}
