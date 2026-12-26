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
        else if (_k.Ansicht.RaumAuswahlId is { } raum) RaumAbreissen(raum);
        else _k.Ui.Meldung(T("Erst ein Bauteil auswählen: Rechtsklick → Info."));
    }

    /// <summary>Raum abreissen (Bauplan 0.4, 7.2): 30 % zurueck, das Tragwerk bleibt. Fragt vorher.</summary>
    public void RaumAbreissen(int id)
    {
        if (_k.Raeume.Finde(id) is not { } raum) return;
        var art = _k.Raeume.Katalog[raum.ArtId];
        double zurueck = _k.Raeume.Kosten(raum) * _k.Raeume.Katalog.AbrissErstattung;
        string flur = _k.Raeume.Eingebettet(raum) ? " " + T("An seiner Stelle bleibt ein leerer Flur.") : "";
        _k.Ui.Rueckfrage(T("{0} abreißen? Es gibt {1} zurück. Das Tragwerk bleibt stehen.", art.Name, Mass.Euro(zurueck)) + flur, () =>
        {
            _k.Welt.RaumAbreissen(id);
            if (_k.Ansicht.RaumAuswahlId == id) _k.Ansicht.RaumAuswahlId = null;
            _k.Ui.Meldung(T("{0} abgerissen.", art.Name));
            _k.Aktualisieren();
        });
    }

    public void Abreissen(int id)
    {
        var mit = _k.Bauwerk.MitEinsturz(id);
        var teil = _k.Bauwerk.Finde(id);
        if (teil is null) return;
        var leitungen = _k.Welt.Leitungen.Im(teil);
        if (mit.Count == 0 && leitungen.Count == 0)
        {
            OhneFrage(id);
            return;
        }
        string text = mit.Count == 0 ? "" : T("Wenn {0} Nr. {1} weg ist, stürzt mit ein:\n{2}.\n\n", Bauteil.ArtName(teil.Art), id, Bauwerk.Aufzaehlen(mit));
        if (leitungen.Count > 0)
            text += T("In diesem Bauteil liegen {0} Stromkabel, {1} Wasserrohre und {2} Heizungsrohre. Sie werden mit abgerissen.\n\n",
                leitungen.Count(l => l.Medium == Uprise.Core.Versorgung.Medium.Strom), leitungen.Count(l => l.Medium == Uprise.Core.Versorgung.Medium.Wasser),
                leitungen.Count(l => l.Medium == Uprise.Core.Versorgung.Medium.Waerme));
        _k.Ui.Rueckfrage(text + T("Mit Strg+Z lässt sich das zurücknehmen."), () => OhneFrage(id));
    }

    /// <summary>Leitung abreissen (Bauplan 0.5, 4.3): 30 % zurueck, ohne Rueckfrage (kleiner Betrag).</summary>
    public void LeitungAbreissen(int id)
    {
        if (_k.Welt.Leitungen.Finde(id) is not { } l) return;
        string name = _k.Welt.Leitungen.Regeln[l.MaterialId].Name;
        if (!l.Fertig)
        {
            _k.Ui.Meldung(T("Die Leitung ist noch Baustelle – in der Baustellenliste abbrechen."), fehler: true);
            return;
        }
        _k.Welt.LeitungAbreissen(id);
        _k.Ui.Meldung(T("{0} abgerissen.", name));
        _k.Aktualisieren();
    }

    private void OhneFrage(int id)
    {
        if (_k.Ansicht.AuswahlId == id) _k.Ansicht.AuswahlId = null;
        if (!_k.Verlauf.Loeschen(id, out var grund)) _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
        else _k.Meldungen.EinsturzMelden(_k.Verlauf.LetzterEinsturz, T("Mit eingestürzt:"));
    }
}
