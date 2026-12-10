using static Uprise.Core.Texte.Sprache;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Holzofen in einen Raum klicken (Bauplan 0.5, Abschnitt 7): Preis aus heizung.json, 1 Spielstunde ueber die Baufirma.</summary>
internal sealed class Ofenwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;

    public Ofenwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Holzofen;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        if (_k.Raeume.RaumAm(x, y) is not { } raum)
        {
            _k.Ui.Meldung(T("In einen Raum klicken."), fehler: true);
            return;
        }
        if (!_k.Baufirma.Ofen(raum.Id, _k.Welt.Heizung.Regeln, out var grund)) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
        else _k.Ui.Meldung(!_k.Baufirma.Sofort
            ? T("Baufirma beauftragt: Holzofen ({0}).", Mass.Euro(_k.Welt.Heizung.Regeln.EinbauEuro))
            : T("Holzofen eingebaut."));
        _k.Aktualisieren();
    }

    public void Bewegt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _k.OhneFang();
        var raum = _k.Raeume.RaumAm(x, y);
        bool braucht = raum is not null && _k.Welt.Heizung.BrauchtWaerme(raum.ArtId);
        _k.Ui.CursorHinweis(raum is null ? T("In einen Raum klicken")
            : !braucht ? T("Dieser Raum braucht keinen Ofen")
            : raum.Ofen ? T("Hat schon einen Ofen")
            : T("Holzofen einbauen: {0}", Mass.Euro(_k.Welt.Heizung.Regeln.EinbauEuro)), p.Bildschirm, braucht && raum is { Ofen: false });
        _k.Ansicht.QueueRedraw();
    }
}
