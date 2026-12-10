using static Uprise.Core.Texte.Sprache;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Zwischendecke in einen fertigen Raum klicken (Bauplan 0.5, 4.2): 6 Plaetze fuer Leitungen, 25 € je Meter.</summary>
internal sealed class Zwischendeckenwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;

    public Zwischendeckenwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Zwischendecke;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        if (_k.Raeume.RaumAm(x, y) is not { } raum)
        {
            _k.Ui.Meldung(T("In einen fertigen Raum klicken."), fehler: true);
            return;
        }
        if (!_k.Baufirma.Zwischendecke(raum.Id, out var grund)) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
        else _k.Ui.Meldung(!_k.Baufirma.Sofort
            ? T("Baufirma beauftragt: Zwischendecke ({0}).", Mass.Euro(_k.Baufirma.ZwischendeckePreis(raum)))
            : T("Zwischendecke eingebaut."));
        _k.Aktualisieren();
    }

    public void Bewegt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _k.OhneFang();
        var raum = _k.Raeume.RaumAm(x, y);
        _k.Ui.CursorHinweis(raum is null ? T("In einen fertigen Raum klicken")
            : raum.Zwischendecke ? T("Hat schon eine Zwischendecke")
            : T("Zwischendecke einbauen: {0}", Mass.Euro(_k.Baufirma.ZwischendeckePreis(raum))), p.Bildschirm, raum is { Zwischendecke: false, ImBau: false });
        _k.Ansicht.QueueRedraw();
    }
}
