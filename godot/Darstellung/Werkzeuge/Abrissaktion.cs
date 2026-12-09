using static Uprise.Core.Texte.Sprache;
using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Abriss eines Bauteils; stuerzt dabei etwas mit ein, fragt das Spiel vorher (Bauplan 0.3, A3; UI-Konzept U9).
/// Gemeinsam genutzt vom Abriss-Werkzeug, der Entf-Taste und dem Knopf im Infofenster.
/// </summary>
internal sealed class Abrissaktion
{
    private readonly Werkzeugkontext _k;

    public Abrissaktion(Werkzeugkontext kontext) => _k = kontext;

    /// <summary>Das ausgewaehlte Bauteil abreissen.</summary>
    public void Auswahl()
    {
        if (_k.Ansicht.AuswahlId is { } id) Abreissen(id);
        else _k.Ui.Meldung(T("Erst ein Bauteil mit „Auswahl“ anklicken."));
    }

    public void Abreissen(int id)
    {
        var mit = _k.Bauwerk.MitEinsturz(id);
        if (mit.Count == 0)
        {
            OhneFrage(id);
            return;
        }
        var teil = _k.Bauwerk.Finde(id)!;
        _k.Ui.Rueckfrage(T("Wenn {0} Nr. {1} weg ist, stürzt mit ein:\n{2}.\n\n", Bauteil.ArtName(teil.Art), id, Bauwerk.Aufzaehlen(mit)) +
            T("Mit Strg+Z lässt sich das zurücknehmen."), () => OhneFrage(id));
    }

    private void OhneFrage(int id)
    {
        if (_k.Ansicht.AuswahlId == id) _k.Ansicht.AuswahlId = null;
        if (!_k.Verlauf.Loeschen(id, out var grund)) _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
        else _k.Meldungen.EinsturzMelden(_k.Verlauf.LetzterEinsturz, T("Mit eingestürzt:"));
    }
}
