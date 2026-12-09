using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Versagen;

namespace Uprise.Darstellung;

/// <summary>
/// Zeigt Warnungen und Ereignisse an und merkt sich die letzten mit Ort,
/// damit die Leertaste nacheinander dorthin springt (Bauplan 0.3, Norman 09.12.2026).
/// </summary>
internal sealed class Meldungszentrale
{
    private const int MaxEreignisse = 10;

    private readonly Oberflaeche _ui;
    private readonly Kamera _kamera;
    private readonly Func<bool> _gebremst;
    /// <summary>Letzte Ereignisse mit Ort, neueste zuerst.</summary>
    private readonly List<Meldung> _ereignisse = new();
    private int _sprungIndex = -1;

    public Meldungszentrale(Oberflaeche ui, Kamera kamera, Func<bool> gebremst)
    {
        _ui = ui;
        _kamera = kamera;
        _gebremst = gebremst;
    }

    /// <summary>Leertaste ist zu einer Stelle gesprungen (Meter); die Ansicht laesst sie kurz blinken (T-09).</summary>
    public event Action<double, double>? Gesprungen;

    /// <summary>Nach dem Anzeigen neuer Meldungen (Uhr und Leisten neu fuellen).</summary>
    public event Action? Gemeldet;

    /// <summary>Meldungen aus dem Zeitlauf: die wichtigste anzeigen, alle merken.</summary>
    public void Melden(IReadOnlyList<Meldung> meldungen)
    {
        if (meldungen.Count == 0) return;
        // Einsturz vor Warnung vor Schraeglage.
        var wichtig = meldungen.OrderBy(m => m.Art switch
        {
            Meldungsart.Einsturz => 0,
            Meldungsart.Warnung => 1,
            Meldungsart.Schraeglage => 2,
            _ => 3,
        }).First();
        _ui.Warnung(wichtig, _gebremst());
        foreach (var m in meldungen) Merken(m);
        Gemeldet?.Invoke();
    }

    /// <summary>Einsturz nach einer Handlung (Bauen, Abriss, Testlast) melden.</summary>
    public void EinsturzMelden(Einsturz einsturz, string anfang)
    {
        if (einsturz.Teile.Count == 0) return;
        var erstes = einsturz.Teile[0];
        var meldung = new Meldung(Meldungsart.Einsturz, T("Krach! {0} {1}.", anfang, Bauwerk.Aufzaehlen(einsturz.Teile)),
            erstes.Start.XMeter, erstes.Start.YMeter);
        _ui.Warnung(meldung, false);
        Merken(meldung);
    }

    /// <summary>Leertaste: zur neuesten Meldung, bei jedem weiteren Druck zur naechstaelteren.</summary>
    public void ZumEreignis()
    {
        if (_ereignisse.Count == 0)
        {
            _ui.Meldung(T("Noch keine Warnungen oder Ereignisse."));
            return;
        }
        _sprungIndex = (_sprungIndex + 1) % _ereignisse.Count;
        var m = _ereignisse[_sprungIndex];
        _kamera.Zentriere(Mass.ZuPixel(m.XM!.Value, m.YM!.Value));
        Gesprungen?.Invoke(m.XM.Value, m.YM.Value);
        _ui.Meldung($"({_sprungIndex + 1}/{_ereignisse.Count}) {m.Text}", fehler: m.Art == Meldungsart.Einsturz);
    }

    /// <summary>Ereignis mit Ort merken; die Sprungfolge beginnt wieder beim neuesten.</summary>
    private void Merken(Meldung m)
    {
        if (m.XM is null || m.YM is null) return;
        _ereignisse.Insert(0, m);
        if (_ereignisse.Count > MaxEreignisse) _ereignisse.RemoveAt(_ereignisse.Count - 1);
        _sprungIndex = -1;
    }
}
