using Uprise.Core;
using Uprise.Core.Versagen;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Testlast: Sandsaecke auflegen oder wegnehmen (Bauplan 0.2; ueber 150 % sofortiger Einsturz, 0.3).</summary>
internal sealed class Testlastwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;

    public Testlastwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Testlast;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var vorhanden = _k.Bauwerk.TestlastAm(x, y, 0.6);
        if (vorhanden is not null)
        {
            _k.Bauwerk.TestlastEntfernen(vorhanden.Id);
            _k.Ui.Meldung($"Sandsäcke ({Mass.Tonnen(vorhanden.Tonnen)}) weggenommen.");
            return;
        }
        var ort = Fangen.Start(_k.Bauwerk, BauteilArt.Traeger, x, y, _k.FangRadius).Punkt;
        if (_k.Bauwerk.TestlastSetzen(ort, _k.LastTonnen, out var grund) is null)
        {
            _k.Ui.Meldung(grund ?? "Geht hier nicht.", fehler: true);
            return;
        }
        if (!_k.Ansicht.StatikAnsicht) _k.StatikZeigen(true);
        _k.Meldungen.EinsturzMelden(Versagensrechnung.Sofort(_k.Bauwerk), "Die Sandsäcke waren zu viel:");
    }

    public void Bewegt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _k.Ansicht.Fang = Fangen.Start(_k.Bauwerk, BauteilArt.Traeger, x, y, _k.FangRadius);
        _k.Ansicht.Auflager = null;
        _k.Ui.CursorHinweis($"Sandsäcke {Mass.Tonnen(_k.LastTonnen)}", p.Bildschirm, true);
        _k.Ansicht.QueueRedraw();
    }
}
