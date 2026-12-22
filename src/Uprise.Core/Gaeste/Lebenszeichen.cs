using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Licht im Fenster eines Zimmers (Bauplan 0.7, Teil E).</summary>
public enum Fensterlicht { Aus, Hell, Gedimmt }

/// <summary>
/// Kleine Zeichen, dass im Haus gelebt wird (Bauplan 0.7, Abschnitt 8; Norman R16-2 „Türhänger + Fensterlicht“): ob das
/// Fenster eines belegten Zimmers leuchtet oder gedimmt ist, ob ein Wartender seufzt und wie viele Wartende einer Schlange
/// nicht mehr ins Bild passen. Rechnet nur, zeichnet nichts; das Bild macht die Darstellung.
/// </summary>
public sealed class Lebenszeichen
{
    /// <summary>Nummer für den Zufall „schläft schon“ (getrennt von anderen Zufällen je Zimmer).</summary>
    private const int SchlafNummer = 71000;

    private readonly Gaesteregeln.LebenDto _leben;
    private readonly Gaesteregeln.WartenDto _warten;

    public Lebenszeichen(Gaesteregeln.LebenDto leben, Gaesteregeln.WartenDto warten)
    {
        _leben = leben;
        _warten = warten;
    }

    /// <summary>Höchstens so viele Wartende stehen sichtbar in einer Schlange.</summary>
    public int SchlangeSichtbar => _leben.SchlangeSichtbar;

    private double Aufgang(Jahreszeit j) => _leben.Aufgang.GetValueOrDefault(Schluessel(j), 6.5);
    private double Untergang(Jahreszeit j) => _leben.Untergang.GetValueOrDefault(Schluessel(j), 19.5);
    private static string Schluessel(Jahreszeit j) => j.ToString().ToLowerInvariant();
    private static double Uhr(Kalender k) => k.Stunde + k.Minute / 60.0;

    /// <summary>
    /// Wie dunkel es draußen ist (OF-079): 0 am Tag, 1 in der Nacht, dazwischen die Dämmerung um Sonnenauf- und -untergang
    /// (je Jahreszeit). Die Darstellung dunkelt das Bild damit ab (höchstens <see cref="NachtDunkel"/>).
    /// </summary>
    public double Dunkelheit(Kalender jetzt)
    {
        double uhr = Uhr(jetzt), d = Math.Max(0.01, _leben.Daemmerung);
        double morgen = Math.Clamp((Aufgang(jetzt.Jahreszeit) + d / 2 - uhr) / d, 0, 1);
        double abend = Math.Clamp((uhr - (Untergang(jetzt.Jahreszeit) - d / 2)) / d, 0, 1);
        return Math.Max(morgen, abend);
    }

    /// <summary>So stark dunkelt das Bild nachts höchstens ab (0–1).</summary>
    public double NachtDunkel => _leben.NachtDunkel;

    /// <summary>
    /// Licht im Fenster (OF-079): nur belegte Zimmer. Ab kurz vor Sonnenuntergang hell; je Zimmer und Nacht eine eigene
    /// Schlafenszeit (Zufall, damit es nicht flackert), danach aus – nur wenige lassen es gedimmt an; vor Sonnenaufgang
    /// gehen die Lichter nach und nach wieder an. Die Nacht gehört zum Abend davor.
    /// </summary>
    public Fensterlicht Licht(int zimmerId, bool belegt, Kalender jetzt)
    {
        if (!belegt) return Fensterlicht.Aus;
        double uhr = Uhr(jetzt);
        double aufgang = Aufgang(jetzt.Jahreszeit), untergang = Untergang(jetzt.Jahreszeit);
        bool abends = uhr >= untergang - _leben.Daemmerung / 2;
        bool morgens = uhr < aufgang;
        if (!abends && !morgens) return Fensterlicht.Aus;
        int nacht = morgens ? jetzt.Tag - 1 : jetzt.Tag;
        var zufall = Zufall.Fuer(zimmerId, nacht, SchlafNummer);
        double schlafen = _leben.SchlafenVon + zufall.NextDouble() * (_leben.SchlafenBis - _leben.SchlafenVon);
        bool nachteule = zufall.NextDouble() < _leben.NachtAnAnteil;
        double aufwachen = aufgang - zufall.NextDouble() * _leben.AufwachenVorAufgang;
        double seitAbend = morgens ? uhr + 24 : uhr; // Uhrzeit fortlaufend ab dem Abend (1 Uhr = 25)
        if (morgens && uhr >= aufwachen) return Fensterlicht.Hell;
        if (seitAbend < schlafen) return Fensterlicht.Hell;
        return nachteule ? Fensterlicht.Gedimmt : Fensterlicht.Aus;
    }

    /// <summary>Rezeption und ähnliche Räume leuchten, solange es draußen dunkel wird oder ist (OF-079).</summary>
    public bool BetriebLeuchtet(Kalender jetzt) => Dunkelheit(jetzt) > 0.2;

    /// <summary>Seufzer-Blase „…“: wer länger wartet, als ihm egal ist (OK-Minuten).</summary>
    public bool Seufzt(Aufenthalt a) => a.Tun == Tun.Wartet && a.WarteMin >= _warten.OkMinuten;

    /// <summary>Steht der Gast im Bild? Wartende hinter dem letzten sichtbaren Platz zählen nur in „+N“.</summary>
    public bool Sichtbar(Aufenthalt a) => a.Tun != Tun.Wartet || a.Schlangenplatz < _leben.SchlangeSichtbar;

    /// <summary>Je Raum mit zu langer Schlange: wie viele Wartende nicht mehr ins Bild passen („+N“).</summary>
    public IReadOnlyDictionary<int, int> Mehr(IEnumerable<Aufenthalt> aufenthalte) =>
        aufenthalte.Where(a => a.Tun == Tun.Wartet).GroupBy(a => a.RaumId)
            .Select(g => (g.Key, Mehr: g.Count() - _leben.SchlangeSichtbar)).Where(x => x.Mehr > 0)
            .ToDictionary(x => x.Key, x => x.Mehr);
}
