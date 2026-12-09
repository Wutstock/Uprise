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
            _karte.Verbergen();
            return;
        }
        var (x, y) = p.Meter;
        var teil = _k.TeilImBild(p);
        var raum = teil is null ? _welt.Raumplan.RaumAm(x, y) : null;
        // In den Ansichten Statik und Zustand zaehlen die Bauteile, sonst zuerst der Raum.
        if (_ansicht() is not (Ansicht.Statik or Ansicht.Zustand) && teil is not null && _welt.Raumplan.RaumAm(x, y) is { } r) (raum, teil) = (r, null);
        string? ziel = raum is not null ? "r" + raum.Id : teil is not null ? "t" + teil.Id : null;
        _verweilen.Weiter(ziel, sekunden);
        if (!_verweilen.Offen)
        {
            _karte.Zeigen(p.Bildschirm, _verweilen.Fortschritt, null);
            return;
        }
        string text = raum is not null ? Kurzinfotexte.Raum(_welt, raum, _ansicht()) : Kurzinfotexte.Bauteil(_welt, teil!);
        _karte.Zeigen(p.Bildschirm, 1, text);
    }
}
