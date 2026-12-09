using Godot;
using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;

namespace Uprise.Darstellung;

/// <summary>
/// Bau-Sandkasten (Stufe 0.1) mit Statik-Ansicht (Stufe 0.2), Zeit, Boden und Einsturz (Stufe 0.3): verbindet Kern (Bauwerk, Verlauf, Pruefung, Spielstand) mit Kamera, Ansicht und Leisten.
/// Steuerung nach Designreferenz 1.8: Linksklick fuehrt aus, Mausrad zoomt, Rechtsklick bleibt frei (Kontextmenue spaeter, OF-029).
/// </summary>
public partial class Hauptszene : Node2D
{
    /// <summary>Speicherort; die Eingabeprobe nutzt eine eigene Datei, damit Normans Bau nicht ueberschrieben wird.</summary>
    internal string SpeicherDatei { get; set; } = "user://saves/sandkasten.json";
    private const double AuswahlAbstandMeter = 0.4;

    /// <summary>Fangbereich: 12 Bildschirmpixel, unabhaengig vom Zoom.</summary>
    private double FangRadius => 12.0 / (Mass.PixelJeMeter * _kamera.Faktor);

    private Materialkatalog _katalog = null!;
    private Bauwerk _bauwerk = null!;
    private Verlauf _verlauf = null!;
    private Kamera _kamera = null!;
    private BauAnsicht _ansicht = null!;
    private Oberflaeche _ui = null!;

    private Werkzeug _werkzeug = Werkzeug.Stuetze;
    private string _material = "holz";
    private Punkt? _ziehStart;
    private bool _mitteGedrueckt;
    private Vector2 _mausBildschirm;
    private double _lastTonnen = 1;
    private int _tiefe = 1;
    private Zeitlauf _zeit = null!;
    private bool _nachAenderung;
    /// <summary>Letzte Ereignisse mit Ort, neueste zuerst; die Leertaste springt nacheinander dorthin (Norman 09.12.2026).</summary>
    private readonly List<Meldung> _ereignisse = new();
    private int _sprungIndex = -1;
    private const int MaxEreignisse = 10;
    private double _knarzTakt;

    /// <summary>Vorschau-Rechnung beim Ziehen nur, solange eine Rechnung schneller ist als das (sonst ruckelt es).</summary>
    private const double VorschauBudgetMs = 30;
    private (Bauteil Teil, string? Text)? _vorschauStatik;

    public override void _Ready()
    {
        _katalog = Materialkatalog.Standard();
        _bauwerk = new Bauwerk(_katalog);
        _verlauf = new Verlauf(_bauwerk);
        _zeit = new Zeitlauf(_bauwerk);
        _zeit.SetzeTempo(0); // Start in Pause, damit man sich einen Ueberblick verschafft (Norman 09.12.2026, A1)

        _kamera = new Kamera();
        AddChild(_kamera);
        _ansicht = new BauAnsicht { Bauwerk = _bauwerk, Kamera = _kamera };
        AddChild(_ansicht);
        _ui = new Oberflaeche();
        AddChild(_ui);
        _ui.Aufbauen(_katalog);

        _kamera.Bewegt += () => { _ui.ZeigeZoom(_kamera.Faktor); _ansicht.QueueRedraw(); };
        _bauwerk.Geaendert += Aktualisieren;
        _ui.WerkzeugGewaehlt += WaehleWerkzeug;
        _ui.MaterialGewaehlt += id => { _material = id; _ui.WaehleMaterial(id); };
        _ui.SpeichernGedrueckt += Speichern;
        _ui.LadenGedrueckt += Laden;
        _ui.AbreissenGedrueckt += AuswahlAbreissen;
        _ui.StatikUmgeschaltet += an => StatikZeigen(an);
        _ui.VerformungUmgeschaltet += an => VerformungZeigen(an);
        _ui.BeispielGewaehlt += BeispielLaden;
        _ui.LastGewaehlt += t => { _lastTonnen = t; WaehleWerkzeug(Werkzeug.Testlast); };
        _ui.WaehleLast(_lastTonnen);
        _ui.TempoGewaehlt += t => { _zeit.SetzeTempo(t); ZeigeUhr(); };
        _ui.TiefeGewaehlt += t => { _tiefe = t; _ui.WaehleTiefe(t); if (_werkzeug != Werkzeug.Fundament) WaehleWerkzeug(Werkzeug.Fundament); };
        _ui.WaehleTiefe(_tiefe);
        _ui.BodenUmgeschaltet += BodenZeigen;
        _ui.TruemmerRaeumenGedrueckt += () =>
        {
            int n = _bauwerk.AlleTruemmerRaeumen();
            _ui.Meldung(n == 0 ? "Hier liegen keine Trümmer." : $"{n} Trümmerhaufen weggeräumt.");
        };
        _ui.ZurStelle += (x, y) => _kamera.Zentriere(Mass.ZuPixel(x, y));

        WaehleWerkzeug(Werkzeug.Stuetze);
        _ui.WaehleMaterial(_material);
        _ui.ZeigeZoom(_kamera.Faktor);
        Aktualisieren();
        ZeigeUhr();
        _ui.Meldung("Willkommen im Bau-Sandkasten. Neu in Stufe 0.3: Zeit (steht noch auf Pause, 1 2 3 = Tempo), Überlast bricht, der Boden gibt nach. Leertaste = zur letzten Meldung.");

        Probefoto.StartenFallsGewuenscht(this, _verlauf, _kamera);
    }

    // ---------- Zeit (Stufe 0.3) ----------

    public override void _Process(double delta)
    {
        if (_nachAenderung)
        {
            _nachAenderung = false;
            Melden(_zeit.NachAenderung());
        }
        Melden(_zeit.Takt(delta));
        ZeigeUhr();
        // Knarzende Teile blinken mit ihrer Sprechblase: dafuer gelegentlich neu zeichnen.
        _knarzTakt -= delta;
        if (_zeit.Gewarnt.Count > 0 && _knarzTakt <= 0)
        {
            _knarzTakt = 0.35;
            _ansicht.Gewarnt = _zeit.Gewarnt;
            _ansicht.QueueRedraw();
            if (_ansicht.AuswahlId is not null) Aktualisieren(); // „Hält noch etwa …“ laufend

        }
    }

    private void Melden(IReadOnlyList<Meldung> meldungen)
    {
        if (meldungen.Count == 0) return;
        // Die wichtigste Meldung oben zeigen: Einsturz vor Warnung vor Schraeglage.
        var wichtig = meldungen.OrderBy(m => m.Art switch
        {
            Meldungsart.Einsturz => 0,
            Meldungsart.Warnung => 1,
            Meldungsart.Schraeglage => 2,
            _ => 3,
        }).First();
        _ui.Warnung(wichtig, _zeit.Gebremst);
        foreach (var m in meldungen) Merken(m);
        ZeigeUhr();
        Aktualisieren();
    }

    /// <summary>Ereignis mit Ort fuer die Leertaste merken; die Sprungfolge beginnt wieder beim neuesten.</summary>
    private void Merken(Meldung m)
    {
        if (m.XM is null || m.YM is null) return;
        _ereignisse.Insert(0, m);
        if (_ereignisse.Count > MaxEreignisse) _ereignisse.RemoveAt(_ereignisse.Count - 1);
        _sprungIndex = -1;
    }

    /// <summary>Leertaste: zur neuesten Meldung, bei jedem weiteren Druck zur naechstaelteren (Norman 09.12.2026).</summary>
    internal void ZumEreignis()
    {
        if (_ereignisse.Count == 0)
        {
            _ui.Meldung("Noch keine Warnungen oder Ereignisse.");
            return;
        }
        _sprungIndex = (_sprungIndex + 1) % _ereignisse.Count;
        var m = _ereignisse[_sprungIndex];
        _kamera.Zentriere(Mass.ZuPixel(m.XM!.Value, m.YM!.Value));
        _ui.Meldung($"({_sprungIndex + 1}/{_ereignisse.Count}) {m.Text}", fehler: m.Art == Meldungsart.Einsturz);
    }

    internal Kamera Kamera => _kamera;

    private void ZeigeUhr() => _ui.ZeigeUhr(_zeit.Uhrzeit, _zeit.Tempo);

    /// <summary>Neue Uhr nach Laden oder Beispiel: Warnliste und Schraeglage neu, Tempo bleibt.</summary>
    private void ZeitNeu()
    {
        int tempo = _zeit.Tempo;
        _zeit = new Zeitlauf(_bauwerk);
        _zeit.SetzeTempo(tempo);
        _nachAenderung = true;
        ZeigeUhr();
    }

    internal Zeitlauf Zeit => _zeit;

    /// <summary>Fuer Probefotos und Eingabeprobe: Spielzeit vorspulen, Meldungen wie im Spiel.</summary>
    internal void ZeitVorspulen(double stunden) => Melden(_zeit.Voranschreiten(stunden));

    internal void TempoSetzen(int tempo)
    {
        _zeit.SetzeTempo(tempo);
        ZeigeUhr();
    }

    internal void BodenZeigen(bool an)
    {
        _ansicht.BodenZeigen = an;
        _ui.SetzeBoden(an);
        Aktualisieren();
    }

    // ---------- Werkzeuge ----------

    private static BauteilArt? ArtVon(Werkzeug wz) => wz switch
    {
        Werkzeug.Stuetze => BauteilArt.Stuetze,
        Werkzeug.Traeger => BauteilArt.Traeger,
        Werkzeug.Decke => BauteilArt.Decke,
        Werkzeug.Wand => BauteilArt.Wand,
        Werkzeug.Fundament => BauteilArt.Fundament,
        _ => null,
    };

    private void WaehleWerkzeug(Werkzeug wz)
    {
        _werkzeug = wz;
        _ziehStart = null;
        _ansicht.Vorschau = null;
        _ui.WaehleWerkzeug(wz);
        var art = ArtVon(wz);
        _ui.MaterialienFuer(art, _katalog, wz == Werkzeug.Testlast);
        if (art is { } a && !_katalog.Erlaubt(a, _material))
        {
            var ersatz = _katalog.Alle.First(m => m.Erlaubt(a));
            _ui.Meldung($"{Bauteil.ArtName(a)} aus {_katalog[_material].Name} gibt es nicht – Material auf {ersatz.Name} gestellt.");
            _material = ersatz.Id;
            _ui.WaehleMaterial(_material);
        }
        _ui.CursorHinweis(null, Vector2.Zero, true);
        _ansicht.QueueRedraw();
    }

    // ---------- Eingabe ----------

    public override void _UnhandledInput(InputEvent ereignis)
    {
        // Mausposition immer aus dem Ereignis nehmen (auch fuer die automatische Eingabeprobe).
        if (ereignis is InputEventMouse maus) _mausBildschirm = maus.Position;
        switch (ereignis)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } rad:
                _kamera.ZoomUm(+1, rad.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } rad:
                _kamera.ZoomUm(-1, rad.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } mitte:
                _mitteGedrueckt = mitte.Pressed;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } links:
                if (links.Pressed) LinksGedrueckt();
                else LinksLosgelassen();
                break;
            case InputEventMouseMotion bewegung:
                if (_mitteGedrueckt) _kamera.Verschieben(-bewegung.Relative);
                MausBewegt(bewegung.Position);
                break;
            case InputEventKey { Pressed: true, Echo: false } taste:
                Taste(taste);
                break;
            default:
                return;
        }
        GetViewport().SetInputAsHandled();
    }

    private (double X, double Y) MausMeter() => Mass.ZuMeter(GetCanvasTransform().AffineInverse() * _mausBildschirm);

    /// <summary>Bildschirmpunkt eines Weltpunkts (fuer die Eingabeprobe).</summary>
    internal Vector2 ZuBildschirm(double xMeter, double yMeter) => GetCanvasTransform() * Mass.ZuPixel(xMeter, yMeter);

    internal Bauwerk Bauwerk => _bauwerk;

    internal Oberflaeche Ui => _ui;

    internal int? AuswahlId => _ansicht.AuswahlId;

    internal bool StatikAn => _ansicht.StatikAnsicht;

    internal bool VerformungAn => _ansicht.VerformungZeigen;

    private void LinksGedrueckt()
    {
        var (x, y) = MausMeter();
        if (ArtVon(_werkzeug) is { } art)
        {
            _ziehStart = StartPunkt(art, x, y);
            MausBewegt(_mausBildschirm);
            return;
        }
        if (_werkzeug == Werkzeug.Testlast)
        {
            TestlastKlick(x, y);
            return;
        }
        if (_werkzeug == Werkzeug.Bohrung)
        {
            Bohren(x, y);
            return;
        }
        var getroffen = TrifftBild() ?? _bauwerk.AmPunkt(x, y, AuswahlAbstandMeter);
        if (_werkzeug == Werkzeug.Abriss)
        {
            if (getroffen is not null) Abreissen(getroffen.Id);
            else if (_bauwerk.TruemmerAm(x, y) is { } truemmer)
            {
                _bauwerk.TruemmerRaeumen(truemmer.Id);
                _ui.Meldung("Trümmerhaufen weggeräumt.");
            }
            return;
        }
        _ansicht.AuswahlId = getroffen?.Id;
        Aktualisieren();
    }

    /// <summary>Startpunkt beim Aufziehen; ein Fundament liegt immer auf der Bodenlinie.</summary>
    private Punkt StartPunkt(BauteilArt art, double x, double y)
    {
        var p = Fangen.Start(_bauwerk, art, x, y, FangRadius).Punkt;
        return art == BauteilArt.Fundament ? p with { Y = 0 } : p;
    }

    private Punkt EndPunkt(BauteilArt art, Punkt start, double x, double y)
    {
        var p = Fangen.Ende(_bauwerk, art, start, x, y, FangRadius).Punkt;
        return art == BauteilArt.Fundament ? p with { Y = 0 } : p;
    }

    private int TiefeFuer(BauteilArt art) => art == BauteilArt.Fundament ? _tiefe : 0;

    /// <summary>Probebohrung: deckt einen Meter Boden bis 10 m Tiefe auf (Bauplan 4.6).</summary>
    private void Bohren(double x, double y)
    {
        int meter = (int)Math.Floor(x);
        if (y > 1.5 || meter < 0 || meter >= Raster.BaugelaendeBreiteMeter)
        {
            _ui.Meldung("Für eine Probebohrung auf den Boden klicken.", fehler: true);
            return;
        }
        bool neu = _bauwerk.Bohren(meter);
        _ui.Meldung($"Probebohrung bei {meter} m: " + _bauwerk.Boden.Beschreibung(meter + 0.5, _bauwerk.Regeln)
            + (neu ? "" : " (hier wurde schon gebohrt)"));
    }

    /// <summary>Bauteil, dessen gezeichnete Flaeche unter der Maus liegt (z. B. die untere Haelfte einer dicken Decke).</summary>
    private Bauteil? TrifftBild()
    {
        var welt = GetCanvasTransform().AffineInverse() * _mausBildschirm;
        float rand = 3 / _kamera.Faktor;
        return _bauwerk.Bauteile.LastOrDefault(b => BauAnsicht.Flaeche(b).Grow(rand).HasPoint(welt));
    }

    private void LinksLosgelassen()
    {
        if (_ziehStart is not { } start || ArtVon(_werkzeug) is not { } art) return;
        var (x, y) = MausMeter();
        var ende = EndPunkt(art, start, x, y);
        _ziehStart = null;
        _ansicht.Vorschau = null;
        if (start == ende)
        {
            _ansicht.QueueRedraw();
            return; // nur geklickt, nicht gezogen
        }
        var teil = _verlauf.Setzen(art, _material, start, ende, out var grund, TiefeFuer(art));
        if (teil is null) _ui.Meldung(grund ?? "Geht hier nicht.", fehler: true);
        else EinsturzMelden(_verlauf.LetzterEinsturz, "Das neue Teil war zu viel:");
        MausBewegt(_mausBildschirm);
    }

    private void MausBewegt(Vector2 bildschirm)
    {
        var art = ArtVon(_werkzeug);
        if (_werkzeug == Werkzeug.Bohrung)
        {
            _ansicht.Fang = null;
            _ansicht.Auflager = null;
            var (bx, _) = MausMeter();
            _ui.CursorHinweis($"Probebohrung bei {Math.Floor(bx):0} m", bildschirm, true);
            _ansicht.QueueRedraw();
            return;
        }
        if (_werkzeug == Werkzeug.Testlast)
        {
            var (lx, ly) = MausMeter();
            _ansicht.Fang = Fangen.Start(_bauwerk, BauteilArt.Traeger, lx, ly, FangRadius);
            _ansicht.Auflager = null;
            _ui.CursorHinweis($"Sandsäcke {Mass.Tonnen(_lastTonnen)}", bildschirm, true);
            _ansicht.QueueRedraw();
            return;
        }
        if (art is null)
        {
            _ansicht.Fang = null;
            _ansicht.Auflager = null;
            _ui.CursorHinweis(null, bildschirm, true);
            _ansicht.QueueRedraw();
            return;
        }
        var (x, y) = MausMeter();
        if (_ziehStart is { } start)
        {
            var fang = Fangen.Ende(_bauwerk, art.Value, start, x, y, FangRadius);
            var ende = EndPunkt(art.Value, start, x, y);
            _ansicht.Fang = fang;
            _ansicht.Auflager = null;
            if (start == ende)
            {
                _ansicht.Vorschau = null;
                _ui.CursorHinweis("Ziehen zum Bauen", bildschirm, true);
            }
            else
            {
                var (s, e) = Bauwerk.Ordnen(start, ende);
                var vorschau = new Bauteil(0, art.Value, _material, s, e, TiefeFuer(art.Value));
                var pruefung = _bauwerk.Pruefe(art.Value, _material, start, ende, tiefeMeter: TiefeFuer(art.Value));
                _ansicht.Vorschau = vorschau;
                _ansicht.VorschauErlaubt = pruefung.Erlaubt;
                if (!vorschau.IstSenkrecht && !vorschau.IstFundament)
                {
                    var liste = _bauwerk.Bauteile.ToList();
                    _ansicht.Auflager = Tragpruefung.Auflager(vorschau, liste, Tragpruefung.StehendeBauteile(liste));
                }
                _ui.CursorHinweis(pruefung.Erlaubt
                    ? $"{Mass.Meter(vorschau.LaengeMeter)}" + (vorschau.IstFundament ? $" breit, {vorschau.TiefeMeter} m tief" : "")
                      + $" · {Mass.Kurz(_katalog.Berechne(vorschau))}" + (vorschau.IstFundament ? "" : VorschauAuslastung(vorschau))
                    : pruefung.Grund, bildschirm, pruefung.Erlaubt);
            }
        }
        else
        {
            var fang = Fangen.Start(_bauwerk, art.Value, x, y, FangRadius);
            _ansicht.Fang = art == BauteilArt.Fundament ? fang with { Punkt = fang.Punkt with { Y = 0 } } : fang;
            _ansicht.Auflager = null;
            _ui.CursorHinweis(art == BauteilArt.Fundament ? $"Fundament {_tiefe} m tief: auf der Bodenlinie ziehen" : null, bildschirm, true);
        }
        _ansicht.QueueRedraw();
    }

    private void Taste(InputEventKey taste)
    {
        if (taste.CtrlPressed)
        {
            switch (taste.Keycode)
            {
                case Key.Z:
                    if (!_verlauf.Zurueck()) _ui.Meldung("Nichts mehr rückgängig zu machen.");
                    break;
                case Key.Y:
                    if (!_verlauf.Vor()) _ui.Meldung("Nichts zu wiederholen.");
                    break;
                case Key.S:
                    Speichern();
                    break;
            }
            return;
        }
        switch (taste.Keycode)
        {
            case Key.Delete:
                AuswahlAbreissen();
                break;
            case Key.T:
                StatikZeigen(!_ansicht.StatikAnsicht);
                break;
            case Key.V:
                VerformungZeigen(!_ansicht.VerformungZeigen);
                break;
            case Key.Space:
                ZumEreignis();
                break;
            case Key.Q: // Pause (Norman 09.12.2026: Q, nah an den Tempo-Ziffern)
                _zeit.PauseUmschalten();
                ZeigeUhr();
                _ui.Meldung(_zeit.Pausiert ? "Pause. Bauen geht weiter." : "Die Zeit läuft wieder.");
                break;
            case Key.Key1:
                _zeit.SetzeTempo(1);
                ZeigeUhr();
                break;
            case Key.Key2:
                _zeit.SetzeTempo(2);
                ZeigeUhr();
                break;
            case Key.Key3:
                _zeit.SetzeTempo(4);
                ZeigeUhr();
                break;
            case Key.Escape:
                _ziehStart = null;
                _ansicht.Vorschau = null;
                _ansicht.Auflager = null;
                _ansicht.AuswahlId = null;
                _ui.CursorHinweis(null, Vector2.Zero, true);
                Aktualisieren();
                break;
        }
    }

    // ---------- Statik (Stufe 0.2) ----------

    internal void StatikZeigen(bool an)
    {
        _ansicht.StatikAnsicht = an;
        _ui.SetzeStatik(an);
        Aktualisieren();
    }

    internal void VerformungZeigen(bool an)
    {
        _ansicht.VerformungZeigen = an;
        _ui.SetzeVerformung(an);
        Aktualisieren();
    }

    /// <summary>Voraussichtliche Auslastung des Teils, das gerade aufgezogen wird (Bauplan 0.2, Abschnitt 2, Punkt 4).</summary>
    private string VorschauAuslastung(Bauteil vorschau)
    {
        if (_vorschauStatik is { } alt && alt.Teil == vorschau) return alt.Text ?? "";
        string? text = null;
        if (_bauwerk.Statik.RechenzeitMs <= VorschauBudgetMs)
        {
            var neu = vorschau with { Id = _bauwerk.NaechsteId };
            var liste = _bauwerk.Bauteile.Append(neu).ToList();
            var ergebnis = Statikrechnung.Berechne(liste, _bauwerk.Testlasten.ToList(), _katalog, _bauwerk.Setzungen.Funktion(liste));
            if (ergebnis.Fuer(neu.Id) is { AufDemBoden: false } e)
                text = $"\nAuslastung etwa {Mass.Prozent(e.Auslastung)}" + (e.Auslastung > 1 ? " ⚠ überlastet" : "");
        }
        _vorschauStatik = (vorschau, text);
        return text ?? "";
    }

    private void TestlastKlick(double x, double y)
    {
        var vorhanden = _bauwerk.TestlastAm(x, y, 0.6);
        if (vorhanden is not null)
        {
            _bauwerk.TestlastEntfernen(vorhanden.Id);
            _ui.Meldung($"Sandsäcke ({Mass.Tonnen(vorhanden.Tonnen)}) weggenommen.");
            return;
        }
        var ort = Fangen.Start(_bauwerk, BauteilArt.Traeger, x, y, FangRadius).Punkt;
        if (_bauwerk.TestlastSetzen(ort, _lastTonnen, out var grund) is null)
        {
            _ui.Meldung(grund ?? "Geht hier nicht.", fehler: true);
            return;
        }
        if (!_ansicht.StatikAnsicht) StatikZeigen(true);
        // Ueber 150 % bricht es sofort (Bauplan 0.3, Abschnitt 3).
        EinsturzMelden(Versagensrechnung.Sofort(_bauwerk), "Die Sandsäcke waren zu viel:");
    }

    internal void BeispielLaden(int nummer)
    {
        var beispiel = Beispielbauten.Alle[nummer];
        try
        {
            Beispielbauten.Laden(_bauwerk, beispiel);
        }
        catch (InvalidOperationException ex)
        {
            _ui.Meldung("Beispiel ging nicht: " + ex.Message, fehler: true);
            return;
        }
        _verlauf.Leeren();
        _ansicht.AuswahlId = null;
        ZeitNeu();
        StatikZeigen(true);
        ZeigeGanzenBau();
        _ui.Meldung(beispiel.Erklaerung);
    }

    private void ZeigeGanzenBau()
    {
        if (_bauwerk.Anzahl == 0) return;
        var rahmen = _bauwerk.Bauteile.Where(b => !b.IstFundament).DefaultIfEmpty(_bauwerk.Bauteile.First())
            .Select(BauAnsicht.Flaeche).Aggregate((a, b) => a.Merge(b));
        // Platz fuer Sandsaecke oben und Pfeile unten.
        rahmen = rahmen.GrowIndividual(Mass.PixelJeMeter, 2 * Mass.PixelJeMeter, Mass.PixelJeMeter, 2 * Mass.PixelJeMeter);
        _kamera.Zeige(rahmen);
    }

    // ---------- Aktionen ----------

    private void AuswahlAbreissen()
    {
        if (_ansicht.AuswahlId is { } id) Abreissen(id);
        else _ui.Meldung("Erst ein Bauteil mit „Auswahl“ anklicken.");
    }

    /// <summary>Abriss; stuerzt etwas mit ein, fragt das Spiel vorher (Bauplan 0.3, A3).</summary>
    private void Abreissen(int id)
    {
        var mit = _bauwerk.MitEinsturz(id);
        if (mit.Count == 0)
        {
            AbreissenOhneFrage(id);
            return;
        }
        var teil = _bauwerk.Finde(id)!;
        _ui.Rueckfrage($"Wenn {Bauteil.ArtName(teil.Art)} Nr. {id} weg ist, stürzt mit ein:\n{Bauwerk.Aufzaehlen(mit)}.\n\n" +
            "Mit Strg+Z lässt sich das zurücknehmen.", () => AbreissenOhneFrage(id));
    }

    private void AbreissenOhneFrage(int id)
    {
        if (_ansicht.AuswahlId == id) _ansicht.AuswahlId = null;
        if (!_verlauf.Loeschen(id, out var grund)) _ui.Meldung(grund ?? "Geht nicht.", fehler: true);
        else EinsturzMelden(_verlauf.LetzterEinsturz, "Mit eingestürzt:");
    }

    private void EinsturzMelden(Einsturz einsturz, string anfang)
    {
        if (einsturz.Teile.Count == 0) return;
        var erstes = einsturz.Teile[0];
        var meldung = new Meldung(Meldungsart.Einsturz, $"Krach! {anfang} {Bauwerk.Aufzaehlen(einsturz.Teile)}.",
            erstes.Start.XMeter, erstes.Start.YMeter);
        _ui.Warnung(meldung, false);
        Merken(meldung);
    }

    private void Speichern()
    {
        try
        {
            string pfad = ProjectSettings.GlobalizePath(SpeicherDatei);
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            File.WriteAllText(pfad, Spielstand.Speichern(_bauwerk));
            _ui.Meldung($"Gespeichert ({_bauwerk.Anzahl} Bauteile).");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _ui.Meldung("Speichern ging nicht: " + ex.Message, fehler: true);
        }
    }

    private void Laden()
    {
        string pfad = ProjectSettings.GlobalizePath(SpeicherDatei);
        try
        {
            if (!File.Exists(pfad))
            {
                _ui.Meldung("Es gibt noch keinen gespeicherten Bau.", fehler: true);
                return;
            }
            Spielstand.Laden(_bauwerk, File.ReadAllText(pfad));
            _verlauf.Leeren();
            ZeitNeu();
            _ansicht.AuswahlId = null;
            _ui.Meldung($"Geladen ({_bauwerk.Anzahl} Bauteile).");
        }
        catch (SpielstandFehler ex)
        {
            _ui.Meldung(ex.Message, fehler: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _ui.Meldung("Laden ging nicht: " + ex.Message, fehler: true);
        }
        Aktualisieren();
    }

    private void Aktualisieren()
    {
        var haengend = Tragpruefung.HaengendeBauteile(_bauwerk.Bauteile);
        _ansicht.HaengendeIds = haengend;
        if (_ansicht.AuswahlId is { } id && _bauwerk.Finde(id) is null) _ansicht.AuswahlId = null;
        var auswahl = _ansicht.AuswahlId is { } a ? _bauwerk.Finde(a) : null;
        var statik = _bauwerk.Statik;
        _ansicht.Statik = statik;
        _vorschauStatik = null;
        _ansicht.Gewarnt = _zeit.Gewarnt;
        _ansicht.EinsinkenZeigen = !_bauwerk.Setzungen.Leer;
        _nachAenderung = true;
        var teilStatik = auswahl is null ? null : statik.Fuer(auswahl.Id);
        _ui.ZeigeInfo(auswahl, _katalog, auswahl is not null && haengend.Contains(auswahl.Id), teilStatik,
            auswahl is null ? null : VersagenText(auswahl, teilStatik), auswahl is null ? null : GruendungText(auswahl));
        _ui.ZeigeSumme(_bauwerk.Anzahl, _bauwerk.Summe(), haengend.Count, statik, _bauwerk.Truemmer.Count());
        _ui.ZeigeLegende(_ansicht.StatikAnsicht, _ansicht.VerformungZeigen, _ansicht.Ueberhoehung, statik);
        if (!statik.Berechnet) _ui.Meldung(statik.Fehler!, fehler: true);
        _ansicht.QueueRedraw();
    }

    /// <summary>„Hält noch etwa X Std.“ fuer ueberlastete Teile (Bauplan 0.3, Abschnitt 3).</summary>
    private string? VersagenText(Bauteil b, TeilErgebnis? e)
    {
        if (e is null || e.AufDemBoden) return null;
        if (Versagensrechnung.Wirksam(e, _bauwerk.Regeln) < _bauwerk.Regeln.WarnungAb) return null;
        double h = Versagensrechnung.RestStunden(_bauwerk, b, e);
        if (double.IsInfinity(h)) return null;
        return h < 1 ? "⚠ Hält nur noch weniger als eine Stunde." : $"⚠ Hält noch etwa {Math.Round(h):0} Std.";
    }

    /// <summary>Boden unter dem Fundament oder unter dem Fuss des Teils (Emre E-06).</summary>
    private string? GruendungText(Bauteil b)
    {
        var gruendungen = _bauwerk.Gruendungen();
        Gruendung? g = b.IstFundament
            ? gruendungen.FirstOrDefault(x => x.FundamentId == b.Id)
            : b.Start.Y == 0 && b.IstSenkrecht ? gruendungen.FirstOrDefault(x => x.Enthaelt(b.Start.X)) : null;
        if (g is null) return b.IstFundament ? "Trägt gerade nichts." : null;
        double setzung = g.FundamentId is { } fid
            ? Math.Max(_bauwerk.Setzungen.Fundament(fid).Links, _bauwerk.Setzungen.Fundament(fid).Rechts)
            : _bauwerk.Setzungen.Fuss(b.Start.X);
        bool bekannt = _ansicht.BodenZeigen;
        for (int m = g.XVon / 4; m <= (g.XBis - 1) / 4 && !bekannt; m++) bekannt = _bauwerk.Boden.IstGebohrt(m);
        if (g.XVon == g.XBis) bekannt = bekannt || _bauwerk.Boden.IstGebohrt(g.XVon / 4);
        return Oberflaeche.GruendungText(g, bekannt, setzung);
    }

    /// <summary>Fuer Probefotos: Auswahl setzen, ohne Maus.</summary>
    internal void Auswaehlen(int? id)
    {
        _ansicht.AuswahlId = id;
        Aktualisieren();
    }
}
