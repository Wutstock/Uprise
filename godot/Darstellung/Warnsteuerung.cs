using Uprise.Core.Hilfe;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet das Warnsymbol oben mit der Spielwelt (Norman 09.12.2026, R6-2, T-45): zaehlt die dringenden Probleme,
/// fuellt die Liste, springt per Klick zur Stelle und blendet per Rechtsklick einen Spieltag aus.
/// </summary>
internal sealed class Warnsteuerung
{
    /// <summary>So oft wird nachgezaehlt (Sekunden), damit die Liste nicht jedes Bild neu gebaut wird.</summary>
    private const double Takt = 0.5;
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;
    private double _bisNaechstes;

    public Warnsteuerung(Spielwelt welt, Oberflaeche ui, Action<double, double> springen)
    {
        _welt = welt;
        _ui = ui;
        _ui.WarnungenGedrueckt += () =>
        {
            _ui.Warnungen.Umschalten();
            if (_ui.Warnungen.Visible) { _ui.Infos.Visible = false; _ui.Erfolge.Visible = false; } // nur eine Liste unter den Knöpfen
            Auffrischen();
        };
        _ui.Warnungen.Gewaehlt += p =>
        {
            if (p.XMeter is { } x && p.YMeter is { } y) springen(x, y);
        };
        _ui.WarnungenAlleAus += () =>
        {
            foreach (var p in _welt.Warnungen.Aktuell(Problemliste.Alle(_welt), _welt.Bauwerk.Spielminuten))
                _welt.Warnungen.Ausblenden(p, _welt.Bauwerk.Spielminuten);
            _ui.Warnungen.Visible = false;
            Auffrischen();
        };
        _ui.Warnungen.Ausblenden += p =>
        {
            _welt.Warnungen.Ausblenden(p, _welt.Bauwerk.Spielminuten);
            Auffrischen();
        };
    }

    public void Weiter(double delta)
    {
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0) return;
        _bisNaechstes = Takt;
        Auffrischen();
    }

    /// <summary>Zahl und (wenn offen) Liste neu.</summary>
    public void Auffrischen()
    {
        if (_welt.Art != Spielart.Motel) return;
        var aktuell = _welt.Warnungen.Aktuell(Problemliste.Alle(_welt), _welt.Bauwerk.Spielminuten);
        _ui.ZeigeWarnzahl(aktuell.Count);
        _ui.Turm.Bild.WarnungenSetzen(aktuell); // dieselben Warnungen an ihrer Stelle im kleinen Bild
        if (_ui.Warnungen.Visible) _ui.Warnungen.Zeigen(aktuell);
        if (aktuell.Count == 0) _ui.Warnungen.Visible = false; // ohne Knopf keine leere Liste (T-83)
    }
}
