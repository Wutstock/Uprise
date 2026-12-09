using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Probebohrung: deckt einen Meter Boden bis 10 m Tiefe auf (Bauplan 0.3, Abschnitt 4.6).</summary>
internal sealed class Bohrwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;

    public Bohrwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Bohrung;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        int meter = (int)Math.Floor(x);
        if (y > 1.5 || meter < 0 || meter >= Raster.BaugelaendeBreiteMeter)
        {
            _k.Ui.Meldung("Für eine Probebohrung auf den Boden klicken.", fehler: true);
            return;
        }
        bool neu = _k.Bauwerk.Grundstueck.Bohren(meter);
        _k.Ui.Meldung($"Probebohrung bei {meter} m: " + _k.Bauwerk.Boden.Beschreibung(meter + 0.5, _k.Bauwerk.Regeln)
            + (neu ? "" : " (hier wurde schon gebohrt)"));
    }

    public void Bewegt(Mauspunkt p)
    {
        _k.OhneFang();
        _k.Ui.CursorHinweis($"Probebohrung bei {Math.Floor(p.Meter.X):0} m", p.Bildschirm, true);
        _k.Ansicht.QueueRedraw();
    }
}
