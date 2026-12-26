using Uprise.Core.Hilfe;
using Uprise.Core.Welt;
using Uprise.Darstellung.Werkzeuge;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet Mauszeiger, <see cref="Verweilen"/> und <see cref="Kurzinfokarte"/> (T-13): Worauf zeigt die Maus (Raum oder
/// Bauteil), wie lange schon, und welcher Text passt zur aktuellen Ansicht.
/// </summary>
internal sealed class Kurzinfosteuerung
{
    private readonly Verweilen _verweilen = new();
    private readonly Textspeicher _texte = new();
    private readonly Spielwelt _welt;
    private readonly Werkzeugkontext _k;
    private readonly Kurzinfokarte _karte;
    private readonly Func<Ansicht> _ansicht;

    public Kurzinfosteuerung(Spielwelt welt, Werkzeugkontext kontext, Kurzinfokarte karte, Func<Ansicht> ansicht)
    {
        _welt = welt;
        _k = kontext;
        _karte = karte;
        _ansicht = ansicht;
    }

    /// <summary>Jedes Bild. <paramref name="maus"/> null = gerade nicht erlaubt (über einem Fenster, beim Bauen, im Menü).</summary>
    public void Weiter(double sekunden, Mauspunkt? maus)
    {
        if (maus is not { } p)
        {
            _verweilen.Weiter(null, sekunden);
            _texte.Vergessen();
            _karte.Verbergen();
            return;
        }
        var (x, y) = p.Meter;
        // T-58: Hausanschluss (ueberall) und Leitungen (in der Versorgungsansicht) erklaeren sich am Mauszeiger.
        var ort = _welt.Versorgung.Haus.Ort;
        bool amHaus = _welt.Art == Spielart.Motel && Math.Abs(ort.XMeter - x) <= 0.5 && Math.Abs(ort.YMeter - y) <= 0.5;
        var leitung = !amHaus && _ansicht() == Ansicht.Versorgung ? _welt.Leitungen.Am(x, y, 0.3) : null;
        if (amHaus || leitung is not null)
        {
            _verweilen.Weiter(amHaus ? "h" : "l" + leitung!.Id, sekunden);
            _karte.Zeigen(p.Bildschirm, _verweilen.Offen ? 1 : _verweilen.Fortschritt,
                !_verweilen.Offen ? null : _texte.Holen(amHaus ? "h" : "l" + leitung!.Id, sekunden,
                    () => amHaus ? _welt.Auskunft.Hausanschluss() : _welt.Auskunft.Leitung(leitung!)));
            return;
        }
        var teil = _k.TeilImBild(p);
        var raum = teil is null ? _welt.Raumplan.RaumAm(x, y) : null;
        // In den Ansichten Statik und Zustand zaehlen die Bauteile, sonst zuerst der Raum.
        if (_ansicht() is not (Ansicht.Statik or Ansicht.Zustand) && teil is not null && _welt.Raumplan.RaumAm(x, y) is { } r) (raum, teil) = (r, null);
        string? ziel = raum is not null ? "r" + raum.Id : teil is not null ? "t" + teil.Id : null;
        _verweilen.Weiter(ziel, sekunden);
        if (!_verweilen.Offen)
        {
            _texte.Vergessen();
            _karte.Zeigen(p.Bildschirm, _verweilen.Fortschritt, null);
            return;
        }
        string text = _texte.Holen(ziel + _ansicht(), sekunden,
            () => raum is not null ? Kurzinfotexte.Raum(_welt, raum, _ansicht()) : Kurzinfotexte.Bauteil(_welt, teil!));
        _karte.Zeigen(p.Bildschirm, 1, text);
    }
}
