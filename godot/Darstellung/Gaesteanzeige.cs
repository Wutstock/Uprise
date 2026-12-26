using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet die Gaeste des Kerns mit der Oberflaeche (Bauplan 0.4, Teile E und G): Sterne und Belegung in der Statusleiste,
/// Figuren in der Ansicht, Karte (Taste M) mit Haltestelle und Parkplatz. Rechnet nichts selbst.
/// </summary>
internal sealed class Gaesteanzeige
{
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;
    private readonly BauAnsicht _ansicht;

    public Gaesteanzeige(Spielwelt welt, Oberflaeche ui, BauAnsicht ansicht, Bildbuendel buendel)
    {
        _welt = welt;
        _ui = ui;
        _ansicht = ansicht;
        var auffrischen = buendel.Einmal(Auffrischen);
        welt.Gaeste.Geaendert += auffrischen;
        welt.Bewertung.Geaendert += auffrischen;
        welt.Raumplan.Geaendert += auffrischen;
        welt.Versorgung.Geaendert += buendel.Einmal(VersorgungZeigen);
        welt.Aussenanlagen.Geaendert += () => { Auffrischen(); ui.Karte.Auffrischen(); };
        welt.Umgebung.Geaendert += buendel.Einmal(ui.Karte.UmgebungAuffrischen);
        welt.Ortsanbindung.Geaendert += buendel.Einmal(ui.Karte.UmgebungAuffrischen);
        welt.Nachbarland.Geaendert += buendel.Einmal(ui.Karte.Auffrischen);
        ui.NachbarlandGewuenscht += () => Melden(welt.Nachbarland.Kaufen(welt.Kalender.Tag, out var grund), grund,
            welt.Nachbarland.FreiAbTag is { } tag ? T("Gekauft. Das alte Haus ist an Tag {0} abgerissen.", tag)
                : T("Gekauft. Dein Grundstück ist jetzt {0} m breit.", welt.Bauwerk.Grundstueck.BreiteMeter));
        ui.AnbindungGewuenscht += o => Melden(welt.Ortsanbindung.Anbinden(o, out var grund), grund,
            T("{0} ist angebunden. Ab morgen kommen von dort Gäste.", o.Name));
        ui.AusflugGewuenscht += (x, y) => Melden(welt.Umgebung.Losschicken(x, y, welt.Kalender.Tag, out var grund), grund,
            T("Der Ausflug ist unterwegs. In {0} Tagen weißt du mehr.", welt.Umgebung.Ausflugsregeln.Tage));
        ui.KarteGedrueckt += KarteUmschalten;
        ui.HaltestelleGewuenscht += () => Melden(welt.Aussenanlagen.HaltestelleBauen(out var grund), grund,
            T("Die Bushaltestelle steht. Ab morgen halten hier Busse."));
        ui.StellplaetzeGewuenscht += () => Melden(welt.Aussenanlagen.StellplaetzeBauen(out var grund), grund,
            T("4 neue Stellplätze. Jetzt sind es {0}.", welt.Aussenanlagen.Stellplaetze));
    }

    public bool KarteOffen => _ui.Karte.Visible;

    /// <summary>Taste M oder Knopf: Karte auf, oder zurueck zum Turm. Nur im Motel.</summary>
    public void KarteUmschalten()
    {
        if (_welt.Art != Spielart.Motel && !KarteOffen) return;
        _ui.KarteZeigen(_welt, !KarteOffen);
    }

    /// <summary>Strom/Wasser in der Kopfleiste (T-188), auch wenn nur eine Leitung fertig wird.</summary>
    private void VersorgungZeigen()
    {
        if (_welt.Art != Spielart.Motel) return;
        _ui.ZeigeVersorgung(_welt.Versorgung.Bilanz(Uprise.Core.Versorgung.Medium.Strom), _welt.Versorgung.Bilanz(Uprise.Core.Versorgung.Medium.Wasser));
    }

    /// <summary>Paket Spezialisierung: Abzeichen „◆ Herberge“ in der Stufenfarbe, Tooltip mit Boni und Schonfrist.</summary>
    private void ProfilZeigen()
    {
        var p = _welt.Profil;
        if (p.Profil is not { } profil) { _ui.ProfilZeigen(null, "", Godot.Colors.White); return; }
        string tipp = T("Profil „{0}“ ({1})", profil.Name, p.StufenName) + "\n" + string.Join("\n", Turmseite.Wirkungen(_welt));
        if (p.Schonfrist is int rest) tipp += "\n" + T("⚠ Schonfrist: noch {0} Tage, dann ist das Profil weg.", rest);
        tipp += "\n" + T("Mehr unter Verwaltung → Turm → Firmendaten.");
        _ui.ProfilZeigen((p.Schonfrist is null ? "◆ " : "⚠ ") + profil.Name, tipp, Turmseite.Stufenfarbe(p.Stufe));
    }

    public void Auffrischen()
    {
        if (_welt.Art == Spielart.Motel)
        {
            var (an, ab) = _welt.Gaeste.Veraenderung();
            _ui.ZeigeGaeste(_welt.Bewertung.HalbeSterne, _welt.Gaeste.BelegteZimmer.Count, _welt.Gaeste.ZimmerAnzahl,
                _welt.Gaeste.Gaeste.Count, an, ab);
            var ruf = _welt.Gaeste.Regeln.Ruf;
            _ui.RufZeigen(_welt.Ruf, ruf.Gaeste(_welt.Ruf), ruf.Bereitschaft(_welt.Ruf));
            ProfilZeigen();
            VersorgungZeigen();
        }
        _ui.Verwaltung.Auffrischen();
        if (KarteOffen) _ui.Karte.QueueRedraw();
        _ansicht.QueueRedraw();
    }

    private void Melden(bool ok, string? grund, string erfolg) => _ui.Meldung(ok ? erfolg : grund ?? T("Geht nicht."), fehler: !ok);
}
