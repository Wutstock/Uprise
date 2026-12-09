using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Was das Rechtsklick-Menue anbietet (UI-Konzept 4), je nachdem, was unter der Maus liegt: Baustelle (Fortschritt,
/// Bau abbrechen…), Bauteil (Info, Statik-Ansicht), Raum (Info, Preis…, Gleichen Raum daneben bauen, Abreißen…) oder
/// freie Flaeche (Raum hier bauen). Ein Rechtsklick reisst nie selbst etwas ab: Gefaehrliches fragt immer nach.
/// </summary>
internal sealed class Kontextaktionen
{
    /// <summary>Vorschlag fuer „Raum hier bauen“: 3 m breit ab der Mausstelle (Annahme H-A5).</summary>
    private const int Vorschlagsbreite = 3;

    private readonly Werkzeugkontext _k;
    private readonly Abrissaktion _abriss;
    private readonly Raumwerkzeug _raum;
    private readonly Action<int> _auftragAbbrechen;

    public Kontextaktionen(Werkzeugkontext kontext, Abrissaktion abriss, Raumwerkzeug raum, Action<int> auftragAbbrechen)
    {
        _k = kontext;
        _abriss = abriss;
        _raum = raum;
        _auftragAbbrechen = auftragAbbrechen;
    }

    private Raumplan Plan => _k.Raeume;

    public void Oeffnen(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var raum = Plan.RaumAm(x, y);
        var (titel, eintraege) =
            raum is { ImBau: true } baustelle ? Baustelle(baustelle)
            : _k.TeilImBild(p) is { } teil ? Teil(teil)
            : raum is not null ? Raum(raum)
            : Frei(x, y);
        _k.Ui.Kontextmenue.Zeigen(p.Bildschirm, titel, eintraege);
    }

    private (string, List<Kontexteintrag>) Baustelle(Raum raum)
    {
        var liste = new List<Kontexteintrag>();
        var auftrag = _k.Baufirma.Auftraege.FirstOrDefault(a => a.RaumId == raum.Id);
        string titel = T("Baustelle: {0}", Plan.Katalog[raum.ArtId].Name);
        if (auftrag is null) return (titel, liste);
        bool wartet = !_k.Baufirma.InArbeit.Contains(auftrag);
        liste.Add(new Kontexteintrag(T("Fortschritt {0}, noch {1}{2}", Mass.Prozent(auftrag.Fortschritt),
            Mass.Bauzeit(auftrag.RestStunden, 0), wartet ? T(" (wartet)") : "")));
        double zurueck = auftrag.PreisEuro - auftrag.GebautEuro + Baufirma.ErstattungGebaut * auftrag.GebautEuro;
        liste.Add(new Kontexteintrag(T("Bau abbrechen…"), () => _k.Ui.Rueckfrage(
            T("Baustelle „{0}“ abbrechen? Es gibt {1} zurück. Was schon steht, bleibt stehen.", auftrag.Titel, Mass.Euro(zurueck)),
            () => _auftragAbbrechen(auftrag.Id)), Gefahr: true));
        return (titel, liste);
    }

    private (string, List<Kontexteintrag>) Teil(Bauteil teil)
    {
        var liste = new List<Kontexteintrag>
        {
            new(T("Info"), () => Waehlen(teil.Id, null)),
            new(T("Statik-Ansicht"), () =>
            {
                _k.StatikZeigen(true);
                Waehlen(teil.Id, null);
            }, Tipp: T("Zeigt, wie stark jedes Teil belastet ist (Taste S).")),
        };
        return (T("{0} Nr. {1}", Bauteil.ArtName(teil.Art), teil.Id), liste);
    }

    private (string, List<Kontexteintrag>) Raum(Raum raum)
    {
        var art = Plan.Katalog[raum.ArtId];
        var liste = new List<Kontexteintrag> { new(T("Info"), () => Waehlen(null, raum.Id)) };
        if (art.IstZimmer && _k.Welt.Art == Spielart.Motel)
            liste.Add(new Kontexteintrag(T("Preis…"), () => _k.Ui.Verwaltung.Oeffnen(_k.Welt, Verwaltung.PreiseReiter),
                Tipp: T("Preise stellst du in der Verwaltung ein (nach „Buchhaltung 1“).")));
        liste.Add(new Kontexteintrag(T("Gleichen Raum daneben bauen"), () => Daneben(raum)));
        liste.Add(new Kontexteintrag(T("Abreißen…"), () => _abriss.RaumAbreissen(raum.Id), Gefahr: true));
        return (T("{0} ({1} m)", art.Name, raum.BreiteM), liste);
    }

    private (string, List<Kontexteintrag>) Frei(double x, double y)
    {
        int stockwerk = Math.Max(0, (int)Math.Floor(y / Plan.Katalog.RaumhoeheM));
        int von = (int)Math.Floor(x);
        var liste = new List<Kontexteintrag>
        {
            new(T("Raum hier bauen"), () => _raum.Anbieten(von, von + Vorschlagsbreite, stockwerk),
                Tipp: T("Schlägt 3 m vor. Breiter oder schmaler: mit dem Werkzeug „Raum“ einen Rahmen ziehen.")),
        };
        return (Infotexte.Stockwerk(stockwerk), liste);
    }

    /// <summary>Gleiche Art und Breite rechts daneben, sonst links; sonst sagt eine Meldung, warum nicht.</summary>
    private void Daneben(Raum raum)
    {
        int breite = raum.BreiteM, bis = raum.BisM, von = raum.VonM;
        var rechts = _k.Raumbau.Anbieten(raum.ArtId, bis, bis + breite, raum.Stockwerk, _raum.Material);
        var links = _k.Raumbau.Anbieten(raum.ArtId, von - breite, von, raum.Stockwerk, _raum.Material);
        var angebot = rechts.Moeglich ? rechts : links.Moeglich ? links : null;
        if (angebot is null)
        {
            _k.Ui.Meldung(T("Daneben passt kein {0}: {1}", Plan.Katalog[raum.ArtId].Name, rechts.Grund ?? links.Grund ?? ""), fehler: true);
            return;
        }
        _raum.Anbieten(angebot.VonM, angebot.BisM, angebot.Stockwerk, raum.ArtId);
    }

    private void Waehlen(int? teil, int? raum)
    {
        _k.Ansicht.AuswahlId = teil;
        _k.Ansicht.RaumAuswahlId = raum;
        _k.Aktualisieren();
    }
}
