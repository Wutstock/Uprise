using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Uprise.Darstellung.Werkzeuge;

namespace Uprise.Darstellung;

/// <summary>Hauptszene: Infofenster, Meldungen und Anzeige auffrischen (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public partial class Hauptszene
{
    internal void ZeigeGanzenBau()
    {
        if (_bauwerk.Anzahl == 0) return;
        var rahmen = _bauwerk.Bauteile.Where(b => !b.IstFundament).DefaultIfEmpty(_bauwerk.Bauteile.First())
            .Select(BauAnsicht.Flaeche).Aggregate((a, b) => a.Merge(b));
        // Platz fuer Sandsaecke oben und Pfeile unten.
        rahmen = rahmen.GrowIndividual(Mass.PixelJeMeter, 2 * Mass.PixelJeMeter, Mass.PixelJeMeter, 2 * Mass.PixelJeMeter);
        _kamera.Zeige(rahmen);
    }

    /// <summary>Wer gekommen und gegangen ist, als kurze Meldung links unten (Norman 10.12.2026, T-78).</summary>
    private double _infoMinute;

    private void GaesteMelden()
    {
        foreach (var b in _welt.Gaeste.BewegungenAbholen())
        {
            if (_welt.Raumplan.Finde(b.RaumId) is not { } raum) continue;
            // R41-2: Abschiedsgeste je nach Zufriedenheit (freuen, ärgern).
            if (!b.Ankunft && b.Zufrieden is double zufrieden && b.KlasseId is { } abreisend)
                _ansicht.GesteZeigen(raum.Id, abreisend, b.GastId, _welt.Gaeste.Leben.Abschied(zufrieden));
            string zimmer = _welt.Raumplan.Katalog[raum.ArtId].Name;
            var gast = b.Ankunft ? _welt.Gaeste.Gaeste.LastOrDefault(g => g.ZimmerId == raum.Id) : null;
            string text = b.Ankunft
                ? T("{0} zieht ein: {1}", gast is null ? T("Gast") : _welt.Gaeste.Regeln.Klasse(gast.KlasseId).Name, zimmer)
                : T("Gast reist ab: {0}", zimmer);
            int hoehe = _welt.Raumplan.Katalog.RaumhoeheM;
            _ui.Infos.Melden((b.Ankunft ? "→ " : "← ") + text, b.Ankunft ? UiBaukasten.Gut : UiBaukasten.Textblass,
                (raum.VonM + raum.BisM) / 2.0, raum.BodenM(hoehe) + hoehe / 2.0);
        }
        // Weitergezogene Gäste: kurze Meldung, verschwindet von selbst (Norman 10.12.2026, T-94).
        foreach (var w in _welt.Gaeste.WeitergezogenAbholen())
        {
            if (w.Zimmer is { } z && w.Preis is { } preis && w.Hoechstens is { } max)
            {
                // T-114: welches Zimmer er wollte und was er zahlen würde; Klick springt hin (Preis anpassen).
                int h = _welt.Raumplan.Katalog.RaumhoeheM;
                _ui.Infos.Melden(T("✗ {0} zieht weiter: zu teuer – wollte {1} für {2}, zahlt höchstens {3}", w.Klasse,
                    _welt.Raumplan.Katalog[z.ArtId].Name, Mass.Euro(preis), Mass.Euro(max)), UiBaukasten.Warnung,
                    (z.VonM + z.BisM) / 2.0, z.BodenM(h) + h / 2.0);
            }
            else _ui.Infos.Melden(T("✗ {0} zieht weiter: {1}", w.Klasse, w.Grund), UiBaukasten.Warnung);
        }
        double jetzt = _welt.Bauwerk.Spielminuten;
        _ui.Infos.Weiter(Math.Max(0, jetzt - _infoMinute));
        _infoMinute = jetzt;
    }

    /// <summary>Nach einem Beispielbau im Sandkasten: Verlauf, Auswahl und Uhr neu, Tempo bleibt.</summary>
    private void NachNeuemBau()
    {
        _verlauf.Leeren();
        _ansicht.AuswahlId = null;
        _zeit.Zuruecksetzen();
        _nachAenderung = true;
        ZeigeUhr();
    }

    // ---------- Anzeige ----------

    /// <summary>Infofenster des gewaehlten Raums neu fuellen; auch nach jeder Buchung, damit seine Zahlen zu den Zahlen
    /// im Raum passen (T-31: −7 € im Fenster, −6 € im Raum).</summary>
    private void RauminfoAuffrischen()
    {
        if (_ansicht.AuswahlId is not null || _ansicht.RaumAuswahlId is not { } rid) return;
        if (_welt.Raumplan.Finde(rid) is not { } raum)
        {
            _ansicht.RaumAuswahlId = null;
            return;
        }
        bool motel = _welt.Art == Spielart.Motel;
        string? mangel = motel && raum.Benutzbar
            ? Infotexte.Mangel(_welt.Auskunft.Fehlt(raum, _welt.Kalender.Jahreszeit), _welt.Gaeste.Regeln.ZimmerVon(raum.ArtId) is not null,
                _welt.Gaeste.Regeln.MangelhaftHoechstens)
            : null;
        _ui.ZeigeRaum((mangel is null ? "" : mangel + "\n") + Infotexte.Raum(_welt.Raumplan, raum) + (motel ? (Infotexte.Sauberkeit(_welt.Sauberkeit, raum) is { Length: > 0 } sauber ? "\n" + sauber : "")
            + Komfortfarben.RuheZeile(_welt, raum) + Komfortfarben.FensterZeile(_welt, raum) + Bauformtexte.Zeile(_welt, raum) + Komfortfarben.WaermeZeile(_welt, raum)
            + Infotexte.Muell(_welt.Muell, raum, _welt.Kalender) + Infotexte.Wirkbereich(_welt.Gaeste, raum) + Infotexte.Aufzug(_welt.Raumplan, _welt.Gaeste, raum) + Infotexte.Gaeste(_welt.Gaeste, raum) : ""),
            Infotexte.RaumBau(_bauwerk, _welt.Raumplan, raum), motel ? Infotexte.RaumGeld(_welt, raum) : null,
            motel ? Infotexte.Zufriedenheit(_welt.Gaeste, raum, mangel) : null, _welt.Auskunft.Raum(raum, _welt.Kalender.Jahreszeit),
            Infotexte.Raumname(_welt.Raumplan, raum), motel ? _welt.Besetzung(raum) : null, _welt.Personal.Regeln);
        _ui.ZeigeReparatur(_welt.Instandhaltung.ReparaturEuro(raum));
        _ui.ZeigeEinbauten(Kontextaktionen.EinbauKnopf(_welt, raum));
        _ui.ZeigeAusstellung(motel ? _welt.Funde : null, raum);
    }

    /// <summary>Statik-Ansicht zeigt die Belastung bei Sturm statt der jetzigen (Schalter in der Legende, Paket Hochbau).</summary>
    private bool _beiSturm;

    private void Aktualisieren()
    {
        var haengend = Tragpruefung.HaengendeBauteile(_bauwerk.Bauteile);
        _ansicht.HaengendeIds = haengend;
        if (_ansicht.AuswahlId is { } id && _bauwerk.Finde(id) is null) _ansicht.AuswahlId = null;
        var auswahl = _ansicht.AuswahlId is { } a ? _bauwerk.Finde(a) : null;
        if (!_bauwerk.ImWind) _beiSturm = false;
        var statik = _beiSturm && _ansicht.StatikAnsicht ? _bauwerk.StatikBeiSturm : _bauwerk.Statik;
        _ansicht.Statik = statik;
        _ansicht.Gewarnt = _zeit.Gewarnt;
        _ansicht.EinsinkenZeigen = !_bauwerk.Setzungen.Leer;
        _nachAenderung = true;
        var teilStatik = auswahl is null ? null : statik.Fuer(auswahl.Id);
        _ui.ZeigeInfo(auswahl, _katalog, auswahl is not null && haengend.Contains(auswahl.Id), teilStatik,
            auswahl is null ? null : Infotexte.Versagen(_bauwerk, auswahl, teilStatik),
            auswahl is null ? null : Infotexte.Gruendung(_bauwerk, auswahl, _ansicht.BodenZeigen),
            auswahl is null || _welt.Art != Spielart.Motel ? null : Infotexte.Zustand(_bauwerk.ZustandVon(auswahl.Id)));
        _ui.ZeigeEinbauten(null);
        _ui.ZeigeReparatur(auswahl is null || _welt.Art != Spielart.Motel ? null : _welt.Instandhaltung.ReparaturEuro(auswahl));
        if (auswahl is null && _ansicht.RaumAuswahlId is not null) RauminfoAuffrischen();
        InfoPlatzieren(auswahl);
        _ui.ZeigeTurm(_bauwerk, _welt.Raumplan, _zeit.Gewarnt, _welt.Art == Spielart.Motel);
        AusschnittMelden();
        _ui.ZeigeSumme(_bauwerk.Anzahl, _bauwerk.Summe(), haengend.Count, statik, _bauwerk.Grundstueck.Truemmer.Count());
        _ui.ZeigeLegende(_ansicht.StatikAnsicht, _ansicht.VerformungZeigen, _ansicht.Ueberhoehung, statik, _bauwerk.ImWind && _ansicht.StatikAnsicht, _beiSturm);
        if (!statik.Berechnet) _ui.Meldung(statik.Fehler!, fehler: true);
        _ansicht.QueueRedraw();
    }

    /// <summary>Wofuer das Infofenster zuletzt platziert wurde („t5“ = Bauteil 5, „r3“ = Raum 3).</summary>
    private string? _infoFuer;

    /// <summary>Bei neuer Auswahl das Infofenster schraeg ueber das Ausgewaehlte setzen (T-05); danach bleibt es, wo es ist
    /// oder wohin es verschoben wurde.</summary>
    private void InfoPlatzieren(Bauteil? auswahl)
    {
        var raum = auswahl is null && _ansicht.RaumAuswahlId is { } rid ? _welt.Raumplan.Finde(rid) : null;
        string? fuer = auswahl is not null ? $"t{auswahl.Id}" : raum is not null ? $"r{raum.Id}" : null;
        if (fuer == _infoFuer) return;
        _infoFuer = fuer;
        if (fuer is null) return;
        var flaeche = auswahl is not null ? BauAnsicht.Flaeche(auswahl)
            : BauAnsicht.RaumFlaeche(raum!.VonM, raum.BisM, raum.Stockwerk, _welt.Raumplan.Katalog.RaumhoeheM);
        _ui.InfoPlatzieren(GetCanvasTransform() * flaeche);
    }

    /// <summary>Sichtbaren Ausschnitt (Meter) an die Turmuebersicht geben.</summary>
    private void AusschnittMelden()
    {
        if (!_ui.Turm.Visible) return;
        var inv = GetCanvasTransform().AffineInverse();
        var bild = GetViewportRect().Size;
        var (x1, y1) = Mass.ZuMeter(inv * Vector2.Zero);
        var (x2, y2) = Mass.ZuMeter(inv * bild);
        _ui.Turm.Bild.Ausschnitt(new Rect2((float)Math.Min(x1, x2), (float)Math.Min(y1, y2), (float)Math.Abs(x2 - x1), (float)Math.Abs(y2 - y1)));
    }

    // ---------- Zugriffe fuer Eingabeprobe und Probefoto (godot/Pruefung) ----------
}
