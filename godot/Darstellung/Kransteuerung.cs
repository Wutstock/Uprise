using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Knopf „Baukran“ im Tragwerk (Paket Hochbau, R45-1): fragt nach und stellt den Kran auf oder baut ihn ab.</summary>
internal sealed class Kransteuerung
{
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;

    public Kransteuerung(Spielwelt welt, Oberflaeche ui)
    {
        _welt = welt;
        _ui = ui;
    }

    public void Umschalten()
    {
        var kran = _welt.Kran;
        if (kran.Steht)
            _ui.Rueckfrage(T("Baukran abbauen? Die Miete endet sofort. Für das nächste Aufstellen zahlst du wieder {0}.", Mass.Euro(kran.Regeln.AufstellenEuro)), () =>
            {
                kran.Abbauen();
                _ui.Meldung(T("Der Baukran ist abgebaut."));
            });
        else
            _ui.Rueckfrage(T("Baukran aufstellen? Das kostet {0} und danach {1} Miete am Tag. Bauen weit oben dauert dann nicht länger als unten, Stahlteile gehen doppelt so schnell.",
                Mass.Euro(kran.Regeln.AufstellenEuro), Mass.Euro(kran.Regeln.EuroJeTag)), () =>
            {
                if (kran.Aufstellen(out var grund)) _ui.Meldung(T("Der Baukran steht."));
                else _ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
            });
    }
}
