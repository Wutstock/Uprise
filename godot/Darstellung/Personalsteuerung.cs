using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet Personal, Forschung und Betrieb des Kerns mit der Oberflaeche (Bauplan 0.4, Teile F und H): Einstellen, Entlassen
/// mit Rueckfrage, Forschung (Taste R), Materialien freischalten, Zimmerpreise, zweiter Bautrupp. Rechnet nichts selbst.
/// </summary>
internal sealed class Personalsteuerung
{
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;

    public Personalsteuerung(Spielwelt welt, Oberflaeche ui, Bildbuendel buendel, Action materialienPruefen)
    {
        _welt = welt;
        _ui = ui;
        var auffrischen = buendel.Einmal(Auffrischen);
        welt.Personal.Geaendert += auffrischen;
        welt.Forschung.Geaendert += auffrischen;
        welt.Forschung.Abgeschlossen += _ => materialienPruefen();
        ui.EinstellenGewuenscht += Einstellen;
        ui.AkteGewuenscht += id => ui.Personalakte.Zeigen(welt, id);
        ui.RolleEinstellenGewuenscht += BewerberZeigen;
        ui.EntlassenGewuenscht += Entlassen;
        ui.ForschungGewuenscht += Forschen;
        ui.ForschungVerschieben += (id, platz) =>
        {
            if (!welt.Forschung.Verschieben(id, platz, out var grund)) ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
            Auffrischen();
        };
        ui.PreisGewuenscht += (art, euro) =>
        {
            if (!welt.PreisSetzen(art, euro, out var grund)) ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
            Auffrischen();
        };
        ui.ReinigungsfirmaGewuenscht += an =>
        {
            welt.Sauberkeit.FirmaGebucht = an;
            ui.Meldung(an ? T("Die Reinigungsfirma kommt ab morgen früh wieder.") : T("Reinigungsfirma abbestellt. Ohne Putzen werden die Räume schmutzig."));
            Auffrischen();
        };
        ui.AbfuhrGewuenscht += tage =>
        {
            welt.Muell.RhythmusSetzen(tage, welt.Kalender.Tag);
            ui.Meldung(tage == 1 ? T("Die Müllabfuhr kommt jetzt jeden Tag.") : T("Die Müllabfuhr kommt jetzt alle {0} Tage.", tage));
            Auffrischen();
        };
        ui.TruppsGewuenscht += anzahl =>
        {
            welt.Baufirma.TruppsSetzen(anzahl);
            ui.Meldung(anzahl > 1 ? T("Ein zweiter Bautrupp rückt an. Er kostet {0} am Tag.", Mass.Euro(welt.Betriebskosten.Saetze.ZweiterBautruppJeTag * welt.Schwierigkeit.Kosten))
                : T("Der zweite Bautrupp zieht ab."));
            Auffrischen();
        };
    }

    /// <summary>
    /// Plus im Serviceraum (T-192): Verwaltung → Personal, nur die Bewerbungen dieser Rolle. Gibt es gerade keine, schickt die
    /// Arbeitsvermittlung eine (Annahme T-192: sonst bliebe ein neuer Raum bis zur nächsten Jahreszeit zu).
    /// </summary>
    private void BewerberZeigen(string rolle)
    {
        if (!_welt.Personal.Bewerber.Any(b => b.Rolle == rolle)) _welt.Personal.BewerberDazu(rolle, _welt.Kalender);
        _ui.Verwaltung.Personal.Filter = rolle;
        _ui.Verwaltung.Oeffnen(_welt, Verwaltung.PersonalReiter);
    }

    /// <summary>Taste R: nur im Motel (im Sandkasten ist alles erforscht).</summary>
    public void ForschungUmschalten()
    {
        if (_ui.Forschung.Visible) _ui.Forschung.Schliessen();
        else if (_welt.Art == Spielart.Motel) _ui.Forschung.Oeffnen(_welt);
        else _ui.Meldung(T("Im Sandkasten ist alles erforscht."));
    }

    private void Auffrischen()
    {
        _ui.Verwaltung.Auffrischen();
        _ui.Forschung.Auffrischen();
    }

    private void Einstellen(int id)
    {
        var b = _welt.Personal.Bewerber.FirstOrDefault(x => x.Id == id);
        if (_welt.Personal.Einstellen(id, out var grund, _welt.Kalender.Tag))
            _ui.Meldung(T("{0} fängt morgen an. Lohn: {1} am Tag.", b!.Name, Mass.Euro(b.LohnJeTag)));
        else _ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
    }

    private void Entlassen(int id)
    {
        var m = _welt.Personal.Team.FirstOrDefault(x => x.Id == id);
        if (m is null) return;
        string warnung = _welt.Personal.Anzahl(m.Rolle) == 1 && m.Rolle == "rezeption"
            ? T("\nDann ist niemand mehr an der Rezeption: Es checkt kein Gast mehr ein.") : "";
        _ui.Rueckfrage(T("{0} wirklich entlassen?{1}", m.Name, warnung), () =>
        {
            if (_welt.Personal.Entlassen(id)) _ui.Meldung(T("{0} packt die Sachen.", m.Name));
        });
    }

    private void Forschen(string id, bool einreihen)
    {
        var p = _welt.Forschung.Regeln.Finde(id);
        if (p is null) return;
        // T-207 (Normans Test 0.9 Teil 2): Starten und Abbrechen erst nach Rückfrage.
        if (!einreihen)
        {
            var raus = _welt.Forschung.FliegtRaus(id);
            string mit = raus.Count > 1 ? "\n" + T("Mit raus fliegt, was darauf aufbaut: {0}.", string.Join(", ", raus.Skip(1).Select(r => r.Name))) : "";
            _ui.Rueckfrage(T("Forschung „{0}“ abbrechen? Das Geld ({1}) kommt zurück, die Punkte bleiben.", p.Name, Mass.Euro(raus.Sum(r => r.Euro))) + mit,
                () =>
                {
                    if (_welt.Forschung.Abbrechen(id)) _ui.Meldung(T("Forschung „{0}“ abgebrochen, das Geld ist zurück.", p.Name));
                }, T("Forschung abbrechen?"), T("Abbrechen"));
            return;
        }
        // Norman 30.12.2026: Fehlende Voraussetzungen kommen automatisch davor in die Schlange.
        var pfad = _welt.Forschung.FehlenderPfad(id);
        string preis = Mass.Euro(pfad.Sum(x => x.Euro));
        string frage = pfad.Count <= 1
            ? T("Forschung „{0}“ für {1} in die Warteschlange stellen? Bezahlt wird sofort.", p.Name, preis)
            : T("„{0}“ braucht noch Voraussetzungen. Alles zusammen für {1} in dieser Reihenfolge einreihen? Bezahlt wird sofort.", p.Name, preis)
              + string.Concat(pfad.Select((x, i) => "\n" + T("{0}. {1} ({2})", i + 1, x.Name, Mass.Euro(x.Euro))));
        _ui.Rueckfrage(frage,
            () =>
            {
                if (_welt.Forschung.EinreihenMitPfad(id, out var grund)) _ui.Meldung(T("Forschung „{0}“ eingereiht ({1}).", p.Name, preis));
                else _ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
            }, T("Forschung starten?"), T("Starten"));
    }
}
