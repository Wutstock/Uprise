using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet das Geld des Kerns mit der Oberflaeche (Bauplan 0.4, Teil D): Kontostand in der Statusleiste, Verwaltung (Taste F1, auch O)
/// mit Kredit, Bericht am Ende jeder Jahreszeit, Geld-Ansicht an den Raeumen und das Pleite-Fenster.
/// Rechnet nichts selbst; alles kommt aus <see cref="Spielwelt"/>.
/// </summary>
internal sealed class Geldsteuerung
{
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;
    private readonly BauAnsicht _ansicht;
    private readonly Spielstandablage _datei;
    private readonly Func<bool> _laden;
    private bool _geldAnsicht;

    /// <param name="laden">Laedt den Speicherplatz (fuer „Weiter mit letztem Spielstand“).</param>
    public Geldsteuerung(Spielwelt welt, Oberflaeche ui, BauAnsicht ansicht, Bildbuendel buendel, Spielstandablage datei, Func<bool> laden)
    {
        _welt = welt;
        _ui = ui;
        _ansicht = ansicht;
        _datei = datei;
        _laden = laden;
        welt.Kasse.Geaendert += buendel.Einmal(Auffrischen);
        welt.Kredit.Geaendert += buendel.Einmal(Auffrischen);
        welt.Raumplan.Geaendert += buendel.Einmal(GeldAnsichtAuffrischen);
        welt.Berichte.Erstellt += BerichtErstellt;
        welt.Pleite.PleiteGegangen += Pleite;
        ui.GeldGedrueckt += VerwaltungUmschalten;
        ui.KreditGewuenscht += Kredit;
        ui.Pleitefenster.LadenGedrueckt += () => { if (_laden()) ui.Pleitefenster.Visible = false; };
        ui.Pleitefenster.HauptmenueGedrueckt += () =>
        {
            ui.Pleitefenster.Visible = false;
            ui.Verwaltung.Schliessen();
            ui.Hauptmenue.Zeigen(_datei.Vorhanden);
        };
    }

    /// <summary>Nach neuem Spiel oder Laden.</summary>
    public void NeuesSpiel()
    {
        _ui.Verwaltung.Schliessen();
        _ui.Pleitefenster.Visible = false;
        if (_welt.Art != Spielart.Motel) _geldAnsicht = false;
        Auffrischen();
    }

    public void VerwaltungUmschalten()
    {
        if (_welt.Art != Spielart.Motel) return;
        if (_ui.Verwaltung.Visible) _ui.Verwaltung.Schliessen();
        else _ui.Verwaltung.Oeffnen(_welt, Verwaltung.UebersichtReiter);
    }

    /// <summary>F6 (Norman 22.12.2026): Inventar der Funde auf oder zu.</summary>
    public void InventarUmschalten()
    {
        if (_welt.Art != Spielart.Motel) return;
        if (_ui.Verwaltung.Visible && _ui.Verwaltung.Reiter == Verwaltung.InventarReiter) _ui.Verwaltung.Schliessen();
        else _ui.Verwaltung.Oeffnen(_welt, Verwaltung.InventarReiter);
    }

    /// <summary>Statusleiste, offene Verwaltung und Geld-Ansicht neu.</summary>
    public void Auffrischen()
    {
        GeldZeigen();
        _ui.Verwaltung.Auffrischen();
        GeldAnsichtAuffrischen();
    }

    private long _fuenfMinutenTakt = -1;

    /// <summary>Kasse und Hochrechnung oben (T-95): Gäste im Haus minus Kosten, ohne Bau und Forschung (T-24).</summary>
    private void GeldZeigen()
    {
        if (_welt.Art != Spielart.Motel) return;
        // T-196 (Normans Test 0.9): oben der echte Schnitt der letzten 3 Tage, die Hochrechnung von jetzt im Tipp.
        double jetzt = _welt.Hochrechnung();
        double? schnitt = _welt.Kasse.BetriebsSchnitt(_welt.Kalender.Tag);
        _ui.ZeigeGeld(_welt.Kasse.Kontostand, schnitt ?? jetzt, vorschau: schnitt is null, hochrechnung: jetzt);
    }

    /// <summary>Alle 5 Spielminuten die Hochrechnung oben neu (Norman 10.12.2026, T-95).</summary>
    public void Takt(double spielminuten)
    {
        long takt = (long)(spielminuten / 5);
        if (takt == _fuenfMinutenTakt) return;
        _fuenfMinutenTakt = takt;
        GeldZeigen();
    }

    public void GeldAnsichtZeigen(bool an)
    {
        _geldAnsicht = an;
        GeldAnsichtAuffrischen();
    }

    private void GeldAnsichtAuffrischen()
    {
        _ansicht.RaumGeld = _geldAnsicht && _welt.Art == Spielart.Motel
            ? Raumbilanz.Heute(_welt)
            : null;
        _ansicht.QueueRedraw();
    }

    private void Kredit(double betrag)
    {
        string? grund;
        bool ok = betrag > 0 ? _welt.Kredit.Aufnehmen(betrag, out grund) : _welt.Kredit.Tilgen(-betrag, out grund);
        if (!ok) _ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
        else _ui.Meldung(betrag > 0
            ? T("Kredit über {0} aufgenommen. Schuld jetzt {1}.", Mass.Euro(betrag), Mass.Euro(_welt.Kredit.Schuld))
            : T("Kredit getilgt. Schuld jetzt {0}.", Mass.Euro(_welt.Kredit.Schuld)));
    }

    private void BerichtErstellt(Bericht b)
    {
        _ui.Verwaltung.Oeffnen(_welt, Verwaltung.BerichteReiter);
        _ui.Meldung(T("{0}: Gewinn {1}. Der Bericht liegt in der Verwaltung.", Verwaltung.Titel(b), Mass.EuroVorzeichen(b.Gewinn)));
    }

    private void Pleite()
    {
        _welt.Zeit.SetzeTempo(0);
        _ui.Verwaltung.Oeffnen(_welt, Verwaltung.BerichteReiter);
        _ui.Pleitefenster.Zeigen(T("{0} Tage im Minus: Die Bank übernimmt das Motel.\nDer letzte Bericht steht in der Verwaltung.", _welt.Schwierigkeit.PleiteTage),
            _datei.Vorhanden && !_welt.FundamentModus); // T-118: im Fundament-Modus ist Pleite endgültig
    }
}
