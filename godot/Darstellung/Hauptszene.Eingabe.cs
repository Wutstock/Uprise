using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Uprise.Darstellung.Werkzeuge;

namespace Uprise.Darstellung;

/// <summary>Hauptszene: Maus und Tasten (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public partial class Hauptszene
{
    private void TastenBelegen()
    {
        Tastenbelegung.Eintragen();
        // T-109: Tasten in den Optionen selbst belegen.
        _ui.Optionen.TastenZeigen(Tastenbelegung.Liste());
        _ui.Optionen.TasteGewaehlt += (aktion, taste) =>
        {
            _ui.Meldung(Tastenbelegung.Umbelegen(aktion, taste));
            _ui.Optionen.TastenZeigen(Tastenbelegung.Liste());
        };
        _ui.Optionen.TastenZuruecksetzen += () =>
        {
            Tastenbelegung.Zuruecksetzen();
            _ui.Optionen.TastenZeigen(Tastenbelegung.Liste());
            _ui.Meldung(T("Alle Tasten wie am Anfang."));
        };
        _tasten.Belegen(Tastenbelegung.Rueckgaengig, () => { if (!_verlauf.Zurueck()) _ui.Meldung(T("Nichts mehr rückgängig zu machen.")); });
        _tasten.Belegen(Tastenbelegung.Wiederholen, () => { if (!_verlauf.Vor()) _ui.Meldung(T("Nichts zu wiederholen.")); });
        _tasten.Belegen(Tastenbelegung.Speichern, _speichern.Schnell);
        _tasten.Belegen(Tastenbelegung.Schnellspeichern, _speichern.Schnellspeichern);
        _tasten.Belegen(Tastenbelegung.Abreissen, _abriss.Auswahl);
        _tasten.Belegen(Tastenbelegung.Verformung, () => VerformungZeigen(!_ansicht.VerformungZeigen));
        _tasten.Belegen(Tastenbelegung.ZurMeldung, _meldungen.ZumEreignis);
        _tasten.Belegen(Tastenbelegung.Pause, PauseUmschalten);
        _tasten.Belegen(Tastenbelegung.Tempo1, () => TempoSetzen(1));
        _tasten.Belegen(Tastenbelegung.Tempo2, () => TempoSetzen(2));
        _tasten.Belegen(Tastenbelegung.Tempo4, () => TempoSetzen(4));
        _tasten.Belegen(Tastenbelegung.Abbrechen, Abbrechen);
        _tasten.Belegen(Tastenbelegung.Verwaltung, _geld.VerwaltungUmschalten);
        _ui.VerwaltungGedrueckt += _geld.VerwaltungUmschalten;
        _ui.ForschungGedrueckt += _personal.ForschungUmschalten;
        _tasten.Belegen(Tastenbelegung.Forschung, _personal.ForschungUmschalten);
        _tasten.Belegen(Tastenbelegung.Karte, _gaeste.KarteUmschalten);
        _tasten.Belegen(Tastenbelegung.Vollbild, VollbildUmschalten);
        _tasten.Belegen(Tastenbelegung.Baumenue, _ui.Leiste.BaumenueUmschalten);
        _tasten.Belegen(Tastenbelegung.Inventar, _geld.InventarUmschalten);
        _tasten.Belegen(Tastenbelegung.Uebersicht, () => { if (_welt.Art == Spielart.Motel) _ui.Seite.Rubrik(0); });
        _ui.Optionen.VollbildGeaendert += an => DisplayServer.WindowSetMode(
            an ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Maximized);
    }

    // ---------- Zeit (Stufe 0.3) ----------

    public override void _UnhandledInput(InputEvent ereignis)
    {
        // Mausposition immer aus dem Ereignis nehmen (auch fuer die automatische Eingabeprobe).
        if (ereignis is InputEventMouse maus) _mausBildschirm = maus.Position;
        switch (ereignis)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } rad when !_ui.MausAufFenster(rad.Position):
                _kamera.ZoomUm(+1, rad.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } rad when !_ui.MausAufFenster(rad.Position):
                _kamera.ZoomUm(-1, rad.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } mitte:
                _mitteGedrueckt = mitte.Pressed;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } when !_ui.MenueOffen:
                // Laeuft gerade ein Rahmen oder ist „Raum einrichten“ offen, bricht der Rechtsklick nur ab (T-02).
                // Danach schliesst er erst die offene Baugruppe (freier Mauszeiger), erst dann kommt das Kontextmenue (T-35).
                if (!AufziehenVerwerfen() && !BaugruppeSchliessen()) _kontextaktionen.Oeffnen(Maus());
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } links:
                if (links.Pressed) LinksGedrueckt();
                else LinksLosgelassen();
                break;
            case InputEventMouseMotion bewegung:
                if (_mitteGedrueckt || KarteZiehen(bewegung)) _kamera.Verschieben(-bewegung.Relative);
                _werkzeug.Bewegt(Maus());
                break;
            case InputEventKey { Pressed: true, Echo: false } taste when _ui.MenueOffen:
                // Esc schließt zuerst die Optionen, dann das Pausemenü (T-65).
                if (_ui.Optionen.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) _ui.Optionen.Visible = false;
                else if (_ui.Speicherfenster.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) _ui.Speicherfenster.Visible = false;
                else if (_ui.NeuesSpiel.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) _ui.NeuesSpiel.Zurueck.EmitSignal(BaseButton.SignalName.Pressed);
                else if (_ui.Pausemenue.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) PausemenueSchliessen();
                break;
            case InputEventKey { Echo: false } t when t.IsAction(Tastenbelegung.StatikAnsicht):
                // Q antippen = Normal/letzte Ansicht, Q halten = Auswahlliste (T-108) (UI-Konzept 6, F-UI-05).
                if (t.Pressed) _ansichten.TasteGedrueckt();
                else _ansichten.TasteLosgelassen();
                break;
            case InputEventKey { Pressed: true, Echo: false } taste:
                _tasten.Ausfuehren(taste);
                break;
            default:
                return;
        }
        GetViewport().SetInputAsHandled();
    }

    private Mauspunkt Maus() => new(_mausBildschirm, GetCanvasTransform().AffineInverse() * _mausBildschirm);

    /// <summary>Linksklick auf die Spielflaeche: Ein offenes Infofenster schliesst sich (angeheftete bleiben, T-05);
    /// das Auswahlwerkzeug waehlt dabei gleich das Neue aus.</summary>
    /// <summary>Ohne Werkzeug (Auswahl) zieht gedrückte linke Maustaste die Karte (Norman 11.12.2026, T-110); ein kurzer Klick
    /// wählt erst beim Loslassen aus, damit Ziehen nichts anklickt.</summary>
    private const float ZiehSchwellePixel = 6;

    private Vector2? _linksStart;

    private bool _linksZieht;

    private bool KarteZiehen(InputEventMouseMotion bewegung)
    {
        if (_linksStart is not { } start) return false;
        if (!_linksZieht && bewegung.Position.DistanceTo(start) < ZiehSchwellePixel) return false;
        if (!_linksZieht) _kamera.Verschieben(start - bewegung.Position + bewegung.Relative); // Weg bis zur Schwelle nachholen
        _linksZieht = true;
        return true;
    }

    private void LinksLosgelassen()
    {
        if (_linksStart is not null)
        {
            bool gezogen = _linksZieht;
            _linksStart = null;
            _linksZieht = false;
            if (gezogen) return;
            _werkzeug.Gedrueckt(Maus());
        }
        _werkzeug.Losgelassen(Maus());
    }

    private void LinksGedrueckt()
    {
        if (_werkzeug.Art == Werkzeug.Auswahl)
        {
            _linksStart = _mausBildschirm;
            _linksZieht = false;
            return;
        }
        if (_werkzeug.Art != Werkzeug.Auswahl && (_ansicht.AuswahlId is not null || _ansicht.RaumAuswahlId is not null))
            AuswahlAufheben();
        _werkzeug.Gedrueckt(Maus());
    }

    private void AuswahlAufheben()
    {
        _ansicht.AuswahlId = null;
        _ansicht.RaumAuswahlId = null;
        Aktualisieren();
    }

    /// <summary>Gezogenen Rahmen und offenes „Raum einrichten“ verwerfen; true, wenn es etwas zu verwerfen gab (T-02).</summary>
    private bool AufziehenVerwerfen()
    {
        bool beschaeftigt = _werkzeug.Beschaeftigt;
        _werkzeug.Abbrechen();
        bool fenster = _ui.RaumfensterSchliessen();
        if (beschaeftigt || fenster) _ui.CursorHinweis(null, Vector2.Zero, true);
        return beschaeftigt || fenster;
    }

    /// <summary>Offene Baugruppe unten schliessen: zurueck zu „Auswahl“ mit freiem Mauszeiger (Norman 09.12.2026, T-35).
    /// true, wenn eine offen war.</summary>
    private bool BaugruppeSchliessen()
    {
        if (_ui.Leiste.Gruppe is null) return false;
        _ui.Leiste.GruppeSchliessen();
        WaehleWerkzeug(Werkzeug.Auswahl);
        _ui.CursorHinweis(null, Vector2.Zero, true);
        return true;
    }

    /// <summary>Esc: Aufziehen und Auswahl verwerfen; ist nichts zu verwerfen, oeffnet sich das Pause-Menue.</summary>
    private void Abbrechen()
    {
        // Esc schliesst das Kontextmenue und zugleich einen gezogenen Rahmen samt „Raum einrichten“ (T-02).
        bool menue = _ui.Kontextmenue.Schliessen();
        if (AufziehenVerwerfen() || menue) return;
        if (_ui.Personalakte.Visible) // T-77: Akte liegt über der Verwaltung
        {
            _ui.Personalakte.Visible = false;
            return;
        }
        if (_ui.Verwaltung.Visible)
        {
            _ui.Verwaltung.Schliessen();
            return;
        }
        if (_ui.Forschung.Visible)
        {
            _ui.Forschung.Schliessen();
            return;
        }
        if (_ui.Warnungen.Visible || _ui.Infos.Visible || _ui.Erfolge.Visible)
        {
            _ui.Warnungen.Visible = false;
            _ui.Infos.Visible = false;
            _ui.Erfolge.Visible = false;
            return;
        }
        if (_gaeste.KarteOffen)
        {
            _gaeste.KarteUmschalten();
            return;
        }
        // Erst offene Fenster, dann die Baugruppe unten, erst danach das Pause-Menue (T-35).
        if (BaugruppeSchliessen()) return;
        if (!_werkzeug.Beschaeftigt && _ansicht.AuswahlId is null && _ansicht.RaumAuswahlId is null)
        {
            PausemenueOeffnen();
            return;
        }
        _werkzeug.Abbrechen();
        _ansicht.Auflager = null;
        _ansicht.AuswahlId = null;
        _ansicht.RaumAuswahlId = null;
        _ui.CursorHinweis(null, Vector2.Zero, true);
        Aktualisieren();
    }

    // ---------- Ansichten ----------
}
