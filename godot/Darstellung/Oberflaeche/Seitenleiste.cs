using Godot;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Symbolleiste am rechten Rand (Norman 22.12.2026, Vorbild Strategiespiele): zweigeteilt. Oben die Rubriken der Übersicht
/// (Wird gebaut, Wird geforscht, Personal) mit eigenen Icons – ein Klick klappt genau diese Rubrik links daneben aus, ein zweiter
/// wieder zu. Kurz abgesetzt darunter das Baumenü (Räume, Tragwerk, Wege, Versorgung, Werkzeuge); dessen Einträge stehen weiter
/// in der Hauptleiste unten. Ersetzt die Lasche der Übersicht (T-66).
/// </summary>
public partial class Seitenleiste : PanelContainer
{
    /// <summary>Breite der Leiste in Bildschirmpixeln (die Übersicht klappt links daneben aus).</summary>
    public const float Breite = 154;

    /// <summary>Oberkante ohne Turmübersicht (Sandkasten, Karte); sonst steht die Leiste unter ihr (<see cref="Oberflaeche"/>).</summary>
    public const float Oben = Turmuebersicht.Oben;

    private const float Knopfbreite = 134;
    private const double Takt = 0.5;
    private readonly Seitenuebersicht _seite;
    private readonly List<Button> _rubriken = new();
    private readonly Control _abstand = Luecke(), _abstandEbenen = Luecke();
    private double _bisNaechstes;
    private readonly VBoxContainer _spalte = new();
    private readonly Control _baugruppen, _ebenen;

    private static Control Luecke() => new() { CustomMinimumSize = new Vector2(0, 14) };

    private static readonly (string Name, string Tipp)[] Rubriken =
    {
        (T("Im Bau"), T("Wird gebaut: die Bauliste mit Fortschritt (Klick klappt sie aus oder zu)")),
        (T("Im Labor"), T("Wird geforscht: die Forschungsschlange (Klick klappt sie aus oder zu)")),
        (T("Personal"), T("Personal: wer gerade arbeitet (Klick klappt es aus oder zu)")),
    };

    public Seitenleiste(Seitenuebersicht seite, Control baugruppen, Control ebenen)
    {
        _seite = seite;
        Gestalten(this, Rahmenart.Planke);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        GrowHorizontal = GrowDirection.Begin;
        OffsetTop = Oben;
        OffsetRight = 0;
        CustomMinimumSize = new Vector2(Breite, 0);
        _baugruppen = baugruppen;
        _ebenen = ebenen;
        var spalte = _spalte;
        spalte.AddThemeConstantOverride("separation", 4);
        AddChild(spalte);
        for (int i = 0; i < Rubriken.Length; i++)
        {
            int rubrik = i;
            var k = Symbolknopf(Leistenbilder.Bild(i), Rubriken[i].Name, Rubriken[i].Tipp, () => { _seite.Rubrik(rubrik); Auffrischen(); });
            k.ToggleMode = true;
            _rubriken.Add(k);
            spalte.AddChild(k);
        }
        Baugruppen(true);
    }

    /// <summary>Leiste rechts: hier stehen unter den Rubriken die Baugruppen und, noch einmal abgesetzt, die Ebenen (Karte, Verwaltung,
    /// Forschung; Norman 30.12.2026, T-216); unten: die Hauptleiste hat beide (Optionen).</summary>
    public void Baugruppen(bool rechts)
    {
        if (rechts)
            foreach (var teil in new[] { _abstand, _baugruppen, _abstandEbenen, _ebenen })
            {
                teil.GetParent()?.RemoveChild(teil);
                _spalte.AddChild(teil);
            }
        Auffrischen();
    }

    /// <summary>Knopf mit Icon und Namen daneben (Norman 30.12.2026: Icons allein erklären sich nicht von selbst).</summary>
    public static Button Symbolknopf(Texture2D? bild, string name, string tipp, Action gedrueckt)
    {
        var k = Knopf(name, tipp, gedrueckt);
        k.Icon = bild;
        k.ExpandIcon = true;
        k.Alignment = HorizontalAlignment.Left;
        k.AddThemeConstantOverride("icon_max_width", 30);
        k.AddThemeConstantOverride("h_separation", 8);
        SchriftSetzen(k, 13);
        k.TextureFilter = TextureFilterEnum.Nearest;
        k.CustomMinimumSize = new Vector2(Knopfbreite, 40);
        return k;
    }

    public override void _Process(double delta)
    {
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0) return;
        _bisNaechstes = Takt;
        Auffrischen();
    }

    public void Auffrischen()
    {
        bool motel = _seite.Welt is { Art: Spielart.Motel } && _seite.IsProcessing();
        _abstand.Visible = motel && _baugruppen.GetParent() == _spalte;
        _abstandEbenen.Visible = _abstand.Visible;
        for (int i = 0; i < _rubriken.Count; i++)
        {
            _rubriken[i].Visible = motel;
            _rubriken[i].SetPressedNoSignal(_seite.Ausgeklappt && _seite.Offen(i));
        }
    }

    /// <summary>Oberkante der Leiste, bei der die Ebenen-Knöpfe allein (Karte) an derselben Stelle stehen wie jetzt.</summary>
    public float ObenFuerEbenen => _ebenen.GetParent() == _spalte ? Position.Y + _ebenen.Position.Y : Oben;

    /// <summary>Für die Eingabeprobe.</summary>
    internal Vector2 RubrikMitte(int i) => _rubriken[i].GetGlobalRect().GetCenter();

    internal bool RubrikSichtbar(int i) => _rubriken[i].IsVisibleInTree();
}

/// <summary>Icons der Seitenleiste aus <c>grafik/leiste.png</c> (werkzeuge/grafik/leiste.py): 0–2 Rubriken, 3–8 Baugruppen, 9–12 Ebenen.</summary>
public static class Leistenbilder
{
    public const int Groesse = 20;
    public const int Karte = 9, Verwaltung = 10, Forschung = 11, Turm = 12;
    private static Texture2D? _bogen;

    public static Texture2D? Bild(int index)
    {
        _bogen ??= ResourceLoader.Exists("res://grafik/leiste.png") ? GD.Load<Texture2D>("res://grafik/leiste.png") : null;
        return _bogen is null ? null : new AtlasTexture { Atlas = _bogen, Region = new Rect2(index * Groesse, 0, Groesse, Groesse) };
    }
}

/// <summary>Icons der Forschungen (T-206) aus <c>grafik/forschung.png</c> (werkzeuge/grafik/forschung_icons.py), in der
/// Reihenfolge von forschung.json.</summary>
public static class Forschungsbilder
{
    private static Texture2D? _bogen;
    private static Dictionary<string, int>? _platz;

    public static Texture2D? Bild(string forschungId)
    {
        _bogen ??= ResourceLoader.Exists("res://grafik/forschung.png") ? GD.Load<Texture2D>("res://grafik/forschung.png") : null;
        _platz ??= Uprise.Core.Wissen.Forschungsregeln.Standard().Projekte.Select((p, i) => (p.Id, i)).ToDictionary(x => x.Id, x => x.i);
        if (_bogen is null || !_platz.TryGetValue(forschungId, out int i) || (i + 1) * Leistenbilder.Groesse > _bogen.GetWidth()) return null;
        return new AtlasTexture { Atlas = _bogen, Region = new Rect2(i * Leistenbilder.Groesse, 0, Leistenbilder.Groesse, Leistenbilder.Groesse) };
    }
}
