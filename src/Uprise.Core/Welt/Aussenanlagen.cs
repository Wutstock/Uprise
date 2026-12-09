using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;

namespace Uprise.Core.Welt;

/// <summary>
/// Bushaltestelle und Parkplatz vor dem Motel (Bauplan 0.4, Abschnitt 13; Zahlenpaket 8.2). Bestimmen, wie viele Gaeste kommen,
/// und die Anbindung in der Zufriedenheit. Die Karte (Teil G) baut sie spaeter dort; bis dahin in der Verwaltung.
/// </summary>
public sealed class Aussenanlagen
{
    private readonly Kasse _kasse;
    private readonly Gaesteregeln.AussenDto _preise;

    public Aussenanlagen(Kasse kasse, Gaesteregeln regeln)
    {
        _kasse = kasse;
        _preise = regeln.Aussenanlagen;
    }

    /// <summary>0 = keine Haltestelle, 1 = Haltestelle, 2 = ueberdacht mit Fahrplan (nach Forschung).</summary>
    public int HaltestelleStufe { get; private set; }

    public int Stellplaetze { get; private set; }

    /// <summary>Stufe 2 ist erst nach der Forschung „Haltestelle Stufe 2“ erlaubt (Teil F).</summary>
    public bool Stufe2Erlaubt { get; set; }

    public int HoechstensStellplaetze => _preise.ParkplatzHoechstens;

    public event Action? Geaendert;

    /// <summary>Preis des naechsten Ausbaus der Haltestelle; null = geht nicht weiter.</summary>
    public double? HaltestellePreis => HaltestelleStufe switch
    {
        0 => _preise.Haltestelle,
        1 => _preise.HaltestelleStufe2,
        _ => null,
    };

    /// <summary>Preis der naechsten 4 Stellplaetze; null = Obergrenze erreicht.</summary>
    public double? StellplatzPreis => Stellplaetze >= _preise.ParkplatzHoechstens ? null
        : Stellplaetze == 0 ? _preise.ParkplatzErste4 : _preise.ParkplatzJe4;

    /// <summary>Unterhalt je Tag (Haltestelle 2 €, je Stellplatz 0,50 €).</summary>
    public double UnterhaltJeTag => (HaltestelleStufe > 0 ? _preise.HaltestelleUnterhalt : 0) + Stellplaetze * _preise.StellplatzUnterhalt;

    public bool HaltestelleBauen(out string? grund)
    {
        grund = HaltestellePreis is null ? T("Die Haltestelle ist schon ganz ausgebaut.")
            : HaltestelleStufe == 1 && !Stufe2Erlaubt ? T("Stufe 2 braucht erst die Forschung „Haltestelle Stufe 2“.") : null;
        if (grund is not null) return false;
        string text = HaltestelleStufe == 0 ? T("Bushaltestelle") : T("Bushaltestelle Stufe 2");
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, text, HaltestellePreis!.Value, out grund)) return false;
        HaltestelleStufe++;
        Geaendert?.Invoke();
        return true;
    }

    public bool StellplaetzeBauen(out string? grund)
    {
        grund = StellplatzPreis is null ? T("Mehr als {0} Stellplätze passen nicht aufs Grundstück.", _preise.ParkplatzHoechstens) : null;
        if (grund is not null) return false;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("4 Stellplätze"), StellplatzPreis!.Value, out grund)) return false;
        Stellplaetze += 4;
        Geaendert?.Invoke();
        return true;
    }

    public void Setzen(int haltestelleStufe, int stellplaetze, bool stufe2Erlaubt)
    {
        HaltestelleStufe = Math.Clamp(haltestelleStufe, 0, 2);
        Stellplaetze = Math.Clamp(stellplaetze, 0, _preise.ParkplatzHoechstens);
        Stufe2Erlaubt = stufe2Erlaubt;
        Geaendert?.Invoke();
    }
}
