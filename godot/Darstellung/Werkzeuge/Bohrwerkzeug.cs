using static Uprise.Core.Texte.Sprache;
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
        if (y > 1.5 || meter < 0 || meter >= _k.Bauwerk.Grundstueck.BreiteMeter)
        {
            _k.Ui.Meldung(T("Für eine Probebohrung auf den Boden klicken."), fehler: true);
            return;
        }
        bool neu = _k.Welt.Bohren(meter, out var grund);
        if (grund is not null)
        {
            _k.Ui.Meldung(grund, fehler: true);
            return;
        }
        var boden = _k.Bauwerk.Boden;
        // Grundwasser (Teil G) zeigt die Bohrung nur, wenn sie so tief reicht.
        string wasser = boden.GrundwasserTiefeM is { } gw && gw < _k.Bauwerk.Regeln.BohrtiefeM ? T(" · Grundwasser ab {0:0} m", gw) : "";
        _k.Ui.Meldung(T("Probebohrung bei {0} m: {1}", meter, boden.Beschreibung(meter + 0.5, _k.Bauwerk.Regeln)) + wasser
            + (neu ? "" : T(" (hier wurde schon gebohrt)")));
    }

    public void Bewegt(Mauspunkt p)
    {
        _k.OhneFang();
        _k.Ui.CursorHinweis(T("Probebohrung bei {0:0} m", Math.Floor(p.Meter.X)), p.Bildschirm, true);
        _k.Ansicht.QueueRedraw();
    }
}
