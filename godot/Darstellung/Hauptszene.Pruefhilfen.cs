using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Uprise.Darstellung.Werkzeuge;

namespace Uprise.Darstellung;

/// <summary>Hauptszene: Zugriffe für Probefoto, Eingabeprobe und Pausemenü (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public partial class Hauptszene
{
    /// <summary>
    /// Startzahl für „Neues Spiel“. Die Eingabeprobe setzt eine feste: Mit einer gewürfelten regnete es manchmal, dann
    /// baute die Baufirma langsamer und die Probe schlug grundlos fehl.
    /// </summary>
    internal System.Func<int> NeueStartzahl { get; set; } = () => System.Random.Shared.Next(1, 1_000_000);

    /// <summary>Nur für Probefotos: feste Wetterlage im Bild (Paket Wetter).</summary>
    internal void WetterErzwingen(Uprise.Core.Wetter.Wetterlage lage) => _ansicht.WetterJetzt = () => lage;

    /// <summary>Statik-Ansicht an oder aus (ueber die Ansichtswahl, damit Knopf und T-Taste stimmen).</summary>
    internal void StatikZeigen(bool an)
    {
        if (an) _ansichten.Setzen(Ansicht.Statik);
        else if (_ansichten.Aktuell == Ansicht.Statik) _ansichten.Setzen(Ansicht.Normal);
    }

    /// <summary>Nur für Probefotos: Verwaltungsfenster zu (z. B. nach einem Wochenbericht).</summary>
    internal void FensterZu() => _ui.Verwaltung.Schliessen();

    /// <summary>Nur für Probefotos (Paket Fassade): Holzschild rechts unten, ein Zimmer oben rechts mit Leuchtkasten und Neon-Dachschrift.</summary>
    internal void SchilderProbe(string farbe, double zustand)
    {
        _welt.Forschung.AllesFrei = true;
        _welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 10000, null);
        var unten = _welt.Raumplan.Raeume.Where(r => r.Stockwerk == 0).MaxBy(r => r.BisM)!;
        var oben = _welt.Raumplan.Einrichten("zimmer_einfach", unten.BisM - 5, unten.BisM, 1, out var grund, imBau: true);
        if (oben is null) { GD.Print($"SchilderProbe: {grund}"); return; }
        _welt.Raumplan.Fertigstellen(oben.Id);
        foreach (var (art, raum, seite) in new[] { ("holzschild", unten.Id, Schildseite.Rechts), ("leuchtkasten", oben.Id, Schildseite.Rechts), ("neon", oben.Id, Schildseite.Dach) })
            if (_welt.Reklame.Bauen(art, raum, seite, farbe, out var nein) is null) GD.Print($"SchilderProbe {art}: {nein}");
        if (zustand < 1) _welt.Reklame.Setzen(_welt.Reklame.Schilder.Select(s => s with { Zustand = zustand }).ToList());
        _welt.Versorgung.Auffrischen();
    }

    /// <summary>Nur für Probefotos: Staubwolke wie bei einem Einsturz.</summary>
    internal void StaubProbe(double vonM, double bisM, double tonnen) { _ansicht.StaubAusloesen(vonM, bisM, 0.2, tonnen); _ansicht.QueueRedraw(); }

    internal void AnsichtSetzen(Ansicht a) => _ansichten.Setzen(a);

    internal Ansichtswahl Ansichten => _ansichten;

    internal void VerformungZeigen(bool an)
    {
        _ansicht.VerformungZeigen = an;
        _ui.SetzeVerformung(an);
        Aktualisieren();
    }

    internal void BodenZeigen(bool an)
    {
        _ansicht.BodenZeigen = an;
        _ui.SetzeBoden(an);
        Aktualisieren();
    }

    // ---------- Beispiele, Speichern, Laden ----------

    internal void BeispielLaden(int nummer)
    {
        var beispiel = Beispielbauten.Alle[nummer];
        try
        {
            Beispielbauten.Laden(_bauwerk, beispiel);
        }
        catch (InvalidOperationException ex)
        {
            _ui.Meldung(T("Beispiel ging nicht: {0}", ex.Message), fehler: true);
            return;
        }
        NachNeuemBau();
        StatikZeigen(true);
        ZeigeGanzenBau();
        _ui.Meldung(beispiel.Erklaerung);
    }

    internal string SpeicherOrdner { get => _speichern.Ablage.Ordner; set => _speichern.Ablage.Ordner = value; }

    /// <summary>Für die Eingabeprobe: Ordner des laufenden Spiels (T-131).</summary>
    internal string SpielOrdner => Path.Combine(ProjectSettings.GlobalizePath(SpeicherOrdner), Spielstandablage.Gruppe(Welt));

    internal Speichersteuerung Speichern => _speichern;

    internal Uprise.Core.Welt.Raumangebot? RaumVorschau => _ansicht.RaumAngebot;

    internal Kamera Kamera => _kamera;

    internal Tippsteuerung Tipps => _tipps;

    internal Zeitlauf Zeit => _zeit;

    internal Spielwelt Welt => _welt;

    internal Bauwerk Bauwerk => _bauwerk;

    internal Oberflaeche Ui => _ui;

    internal Geldsteuerung Geld => _geld;

    internal int? AuswahlId => _ansicht.AuswahlId;

    internal bool StatikAn => _ansicht.StatikAnsicht;

    internal bool VersorgungAn => _ansicht.VersorgungAnsicht;

    internal bool VerformungAn => _ansicht.VerformungZeigen;

    internal (int VonM, int BisM, int Stockwerk, bool Ok)? RaumRahmen => _ansicht.RaumRahmen;

    /// <summary>Sonnen an den freien Seiten des gezogenen Zimmers (Paket Bauformen).</summary>
    internal (bool Links, bool Rechts) Sonnen => _ansicht.Sonnen;

    internal int? RaumAuswahl => _ansicht.RaumAuswahlId;

    internal bool HebtHervor => _ansicht.HebtHervor;

    internal bool WarntGerade => _ansicht.WarntGerade;

    internal Warnsteuerung Warnungen => _warnungen;

    internal IReadOnlyCollection<int> ImWeg => _ansicht.ImWeg;

    /// <summary>Raum in Bildschirmpixeln.</summary>
    internal Rect2 RaumImBild(int id)
    {
        var r = _welt.Raumplan.Finde(id)!;
        return GetCanvasTransform() * BauAnsicht.RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, _welt.Raumplan.Katalog.RaumhoeheM);
    }

    /// <summary>Bildschirmpunkt eines Weltpunkts.</summary>
    internal Vector2 ZuBildschirm(double xMeter, double yMeter) => GetCanvasTransform() * Mass.ZuPixel(xMeter, yMeter);

    /// <summary>Spielzeit vorspulen, Meldungen wie im Spiel.</summary>
    internal void ZeitVorspulen(double stunden) => _meldungen.Melden(_zeit.Voranschreiten(stunden));

    internal void TempoSetzen(int tempo)
    {
        _zeit.SetzeTempo(tempo);
        ZeigeUhr();
    }

    /// <summary>Auswahl setzen, ohne Maus.</summary>
    internal void Auswaehlen(int? id)
    {
        _ansicht.AuswahlId = id;
        Aktualisieren();
    }

    /// <summary>Baustellenliste sofort auffrischen (Eingabeprobe).</summary>
    internal void ZeigeBaustellen() => _ui.ZeigeBaustellen(_welt.Baufirma, _welt.Art);

    /// <summary>Raum auswaehlen, ohne Maus.</summary>
    internal void RaumAuswaehlen(int id)
    {
        _ansicht.AuswahlId = null;
        _ansicht.RaumAuswahlId = id;
        Aktualisieren();
    }

    /// <summary>Raumrahmen mit offenem Fenster „Raum einrichten“ zeigen (Probefoto); wie mit dem Werkzeug „Raum“.</summary>
    internal void RaumAnbieten(int von, int bis, int stockwerk) =>
        ((Raumwerkzeug)_werkzeuge[Werkzeug.Raum]).Anbieten(von, bis, stockwerk);

    internal bool RasterAn => _ansicht.RasterZeigen;

    /// <summary>Leertaste ohne Taste ausloesen.</summary>
    internal void ZumEreignis() => _meldungen.ZumEreignis();

    /// <summary>Statik, nach der die Statik-Ansicht gerade färbt (jetzt oder „Bei Sturm“).</summary>
    internal Uprise.Core.Statik.Statikergebnis? GezeigteStatik => _ansicht.Statik;

    internal void WerkzeugSetzen(Werkzeug wz) => WaehleWerkzeug(wz);

    internal void BeiSturmZeigen(bool an)
    {
        _beiSturm = an;
        Aktualisieren();
    }
}
