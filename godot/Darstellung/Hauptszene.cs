using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>
/// Stufe 0.1 Bau-Sandkasten: verbindet Kern (Bauwerk, Verlauf, Pruefung, Spielstand) mit Kamera, Ansicht und Leisten.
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

    public override void _Ready()
    {
        _katalog = Materialkatalog.Standard();
        _bauwerk = new Bauwerk(_katalog);
        _verlauf = new Verlauf(_bauwerk);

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

        WaehleWerkzeug(Werkzeug.Stuetze);
        _ui.WaehleMaterial(_material);
        _ui.ZeigeZoom(_kamera.Faktor);
        Aktualisieren();
        _ui.Meldung("Willkommen im Bau-Sandkasten. 1 Kästchen = 1 m, ein Stockwerk = 3 Kästchen.");

        Probefoto.StartenFallsGewuenscht(this, _verlauf, _kamera);
    }

    // ---------- Werkzeuge ----------

    private static BauteilArt? ArtVon(Werkzeug wz) => wz switch
    {
        Werkzeug.Stuetze => BauteilArt.Stuetze,
        Werkzeug.Traeger => BauteilArt.Traeger,
        Werkzeug.Decke => BauteilArt.Decke,
        Werkzeug.Wand => BauteilArt.Wand,
        _ => null,
    };

    private void WaehleWerkzeug(Werkzeug wz)
    {
        _werkzeug = wz;
        _ziehStart = null;
        _ansicht.Vorschau = null;
        _ui.WaehleWerkzeug(wz);
        var art = ArtVon(wz);
        _ui.MaterialienFuer(art, _katalog);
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

    private void LinksGedrueckt()
    {
        var (x, y) = MausMeter();
        if (ArtVon(_werkzeug) is { } art)
        {
            _ziehStart = Fangen.Start(_bauwerk, art, x, y, FangRadius).Punkt;
            MausBewegt(_mausBildschirm);
            return;
        }
        var getroffen = TrifftBild() ?? _bauwerk.AmPunkt(x, y, AuswahlAbstandMeter);
        if (_werkzeug == Werkzeug.Abriss)
        {
            if (getroffen is not null) Abreissen(getroffen.Id);
            return;
        }
        _ansicht.AuswahlId = getroffen?.Id;
        Aktualisieren();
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
        var ende = Fangen.Ende(_bauwerk, art, start, x, y, FangRadius).Punkt;
        _ziehStart = null;
        _ansicht.Vorschau = null;
        if (start == ende)
        {
            _ansicht.QueueRedraw();
            return; // nur geklickt, nicht gezogen
        }
        var teil = _verlauf.Setzen(art, _material, start, ende, out var grund);
        if (teil is null) _ui.Meldung(grund ?? "Geht hier nicht.", fehler: true);
        MausBewegt(_mausBildschirm);
    }

    private void MausBewegt(Vector2 bildschirm)
    {
        var art = ArtVon(_werkzeug);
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
            var ende = fang.Punkt;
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
                var vorschau = new Bauteil(0, art.Value, _material, s, e);
                var pruefung = _bauwerk.Pruefe(art.Value, _material, start, ende);
                _ansicht.Vorschau = vorschau;
                _ansicht.VorschauErlaubt = pruefung.Erlaubt;
                if (!vorschau.IstSenkrecht)
                {
                    var liste = _bauwerk.Bauteile.ToList();
                    _ansicht.Auflager = Tragpruefung.Auflager(vorschau, liste, Tragpruefung.StehendeBauteile(liste));
                }
                _ui.CursorHinweis(pruefung.Erlaubt
                    ? $"{Mass.Meter(vorschau.LaengeMeter)} · {Mass.Kurz(_katalog.Berechne(vorschau))}"
                    : pruefung.Grund, bildschirm, pruefung.Erlaubt);
            }
        }
        else
        {
            _ansicht.Fang = Fangen.Start(_bauwerk, art.Value, x, y, FangRadius);
            _ansicht.Auflager = null;
            _ui.CursorHinweis(null, bildschirm, true);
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

    // ---------- Aktionen ----------

    private void AuswahlAbreissen()
    {
        if (_ansicht.AuswahlId is { } id) Abreissen(id);
        else _ui.Meldung("Erst ein Bauteil mit „Auswahl“ anklicken.");
    }

    private void Abreissen(int id)
    {
        if (_ansicht.AuswahlId == id) _ansicht.AuswahlId = null;
        if (!_verlauf.Loeschen(id, out var grund)) _ui.Meldung(grund ?? "Geht nicht.", fehler: true);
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
        _ui.ZeigeInfo(auswahl, _katalog, auswahl is not null && haengend.Contains(auswahl.Id));
        _ui.ZeigeSumme(_bauwerk.Anzahl, _bauwerk.Summe(), haengend.Count);
        _ansicht.QueueRedraw();
    }

    /// <summary>Fuer Probefotos: Auswahl setzen, ohne Maus.</summary>
    internal void Auswaehlen(int? id)
    {
        _ansicht.AuswahlId = id;
        Aktualisieren();
    }
}
