using static Uprise.Core.Texte.Sprache;
using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Abriss: Bauteil oder Truemmerhaufen anklicken (Bauplan 0.3, Abschnitte 2.4 und 2.8).</summary>
internal sealed class Abrisswerkzeug : IWerkzeug
{
    private const double AuswahlAbstandMeter = 0.4;
    private readonly Werkzeugkontext _k;
    private readonly Abrissaktion _abriss;

    public Abrisswerkzeug(Werkzeugkontext kontext, Abrissaktion abriss)
    {
        _k = kontext;
        _abriss = abriss;
    }

    public Werkzeug Art => Werkzeug.Abriss;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var getroffen = _k.TeilImBild(p) ?? _k.Bauwerk.AmPunkt(x, y, AuswahlAbstandMeter);
        if (getroffen is not null) _abriss.Abreissen(getroffen.Id);
        else if (_k.Bauwerk.Grundstueck.TruemmerAm(x, y) is { } truemmer)
        {
            _k.Bauwerk.Grundstueck.TruemmerRaeumen(truemmer.Id);
            _k.Ui.Meldung(T("Trümmerhaufen weggeräumt."));
        }
        else if (_k.Raeume.RaumAm(x, y) is { } raum) _abriss.RaumAbreissen(raum.Id);
    }

    public void Bewegt(Mauspunkt p) => Auswahlwerkzeug.OhneHinweis(_k, p);
}
