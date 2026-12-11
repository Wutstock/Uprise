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

    /// <summary>
    /// Licht im Fenster: nur belegte Zimmer, abends bis morgens; ab der späten Stunde schläft ein Teil der Gäste (Zufall je
    /// Zimmer und Nacht, damit es nicht flackert). Die Nacht gehört zum Abend davor.
    /// </summary>
    public Fensterlicht Licht(int zimmerId, bool belegt, Kalender jetzt)
    {
        if (!belegt) return Fensterlicht.Aus;
        int stunde = jetzt.Stunde;
        bool abends = stunde >= _leben.LichtAb;
        bool morgens = stunde < _leben.LichtBis;
        if (!abends && !morgens) return Fensterlicht.Aus;
        bool spaet = stunde >= _leben.DunklerAb || morgens;
        if (!spaet) return Fensterlicht.Hell;
        int nacht = morgens ? jetzt.Tag - 1 : jetzt.Tag;
        bool schlaeft = Zufall.Fuer(zimmerId, nacht, SchlafNummer).NextDouble() < _leben.SchlafenAnteil;
        return schlaeft ? Fensterlicht.Gedimmt : Fensterlicht.Hell;
    }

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
