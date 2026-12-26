using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Abzeichen ★ Erfolge in der zentralen Infoleiste oben (Norman 25.12.2026: Meilensteine und Belohnungen wie die anderen
/// Hinweise, als eigene Kategorie mit eigenem Icon; R41-1). Zeigt die wartenden Belohnungen; ein Klick auf eine Zeile holt
/// sie ab, „Alle abholen“ alle. Nur Anzeige: was wartet, sagt <see cref="Belohnungen"/>.
/// </summary>
public partial class Erfolgsanzeige : PanelContainer
{
    private readonly VBoxContainer _liste = new();
    private readonly Button _knopf;
    private readonly List<(Button Zeile, string Id)> _zeilen = new();
    private int _gezeigt;

    /// <summary>Klick auf eine Zeile: diese Belohnung abholen (Meilenstein-Id).</summary>
    public event Action<string>? Abholen;

    /// <summary>„Alle abholen“.</summary>
    public event Action? AlleAbholen;

    /// <summary>Die Liste geht auf: andere Listen (⚠, Neuigkeiten) schließen.</summary>
    public event Action? Geoeffnet;

    /// <summary>Abstand der Nachbarknöpfe von der Bildmitte: das ⚠ mit Icon und Zahl ist etwa 90 px breit.</summary>
    public const float AbstandMitte = 52;

    /// <summary>Gold der Erfolge.</summary>
    public static readonly Color Gold = new("ffd34d");

    public Erfolgsanzeige()
    {
        Gestalten(this);
        Infoanzeige.Unter(this);
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        var kopf = new Label { Text = T("Erfolge · Klick auf eine Zeile = Belohnung abholen (sonst nach {0} Tagen von selbst)", Meilensteine.AbholenNachTagen) };
        SchriftSetzen(kopf, 13);
        kopf.AddThemeColorOverride("font_color", Warnung);
        spalte.AddChild(kopf);
        spalte.AddChild(_liste);
        spalte.AddChild(Knopf(T("Alle abholen"), "", () => AlleAbholen?.Invoke()));

        _knopf = Knopf("0", T("Erfolge: erreichte Meilensteine mit Belohnung. Klick öffnet die Liste."), Umschalten);
        Infoanzeige.Rund(_knopf, new Color(0.42f, 0.30f, 0.05f), Gold);
        Infoleiste.Schmuecken(_knopf, Infoleiste.Erfolge);
        _knopf.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        _knopf.GrowHorizontal = GrowDirection.Begin;
        _knopf.OffsetRight = -AbstandMitte; // links neben dem ⚠
        _knopf.OffsetLeft = -AbstandMitte;
        _knopf.OffsetTop = Infoanzeige.KnopfOben;
        _knopf.Visible = false;
    }

    /// <summary>Der runde Knopf; die Oberfläche hängt ihn links neben das ⚠.</summary>
    internal Button Knopf => _knopf;

    /// <summary>Darf der Knopf erscheinen (nur im Motel)?</summary>
    public bool Erlaubt { get; set; }

    /// <summary>Liste neu aus den wartenden Belohnungen.</summary>
    public void Auffrischen(Belohnungen b)
    {
        foreach (var (z, _) in _zeilen) z.QueueFree();
        _zeilen.Clear();
        foreach (var w in b.Wartend.OrderByDescending(x => x.Tag))
        {
            string id = w.MeilensteinId;
            var z = Knopf(T("★ {0} – {1}", w.Text, w.Belohnung.Beschreiben(Mass.Euro)), T("Klick: abholen"), () => Abholen?.Invoke(id));
            Zeilenstil(z);
            SchriftSetzen(z, 14);
            z.AddThemeColorOverride("font_color", Stilthema.Text);
            _liste.AddChild(z);
            _zeilen.Add((z, id));
        }
        int n = _zeilen.Count;
        _knopf.Text = n.ToString();
        _knopf.Visible = Erlaubt && n > 0;
        if (n == 0) Visible = false;
        if (n > _gezeigt && _knopf.IsInsideTree() && _knopf.Visible) Infoleiste.Aufleuchten(_knopf);
        _gezeigt = n;
    }

    public void Umschalten()
    {
        Visible = !Visible && _zeilen.Count > 0;
        if (Visible) Geoeffnet?.Invoke();
    }

    /// <summary>Für die Eingabeprobe.</summary>
    internal int Anzahl => _zeilen.Count;
    internal Vector2 KnopfMitte => _knopf.GetGlobalRect().GetCenter();
    internal Vector2 ZeileMitte(int i) => _zeilen[i].Zeile.GetGlobalRect().GetCenter();
}

/// <summary>
/// Gemeinsames der zentralen Infoleiste oben (Norman 25.12.2026): eigene Pixel-Icons je Kategorie aus
/// <c>grafik/infoleiste.png</c> (werkzeuge/grafik/infoleiste.py) und das kurze Aufleuchten bei Neuem.
/// </summary>
public static class Infoleiste
{
    public const int Probleme = 0, Neuigkeiten = 1, Erfolge = 2;
    private static Texture2D? _bogen;

    public static Texture2D? Bild(int index)
    {
        _bogen ??= ResourceLoader.Exists("res://grafik/infoleiste.png") ? GD.Load<Texture2D>("res://grafik/infoleiste.png") : null;
        return _bogen is null ? null : new AtlasTexture { Atlas = _bogen, Region = new Rect2(index * 20, 0, 20, 20) };
    }

    /// <summary>Icon links auf den runden Knopf, pixelscharf und doppelt groß; die Zahl steht daneben.</summary>
    public static void Schmuecken(Button k, int index)
    {
        if (Bild(index) is not { } bild) return;
        var img = bild.GetImage();
        img.Resize(32, 32, Image.Interpolation.Nearest); // passt in den 56-px-Knopf, Liste bleibt direkt darunter
        k.Icon = ImageTexture.CreateFromImage(img);
        k.AddThemeConstantOverride("h_separation", 4);
        k.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
    }

    public static void Aufleuchten(Button k)
    {
        k.PivotOffset = k.Size / 2;
        var t = k.CreateTween();
        t.TweenProperty(k, "scale", new Vector2(1.25f, 1.25f), 0.12);
        t.TweenProperty(k, "scale", Vector2.One, 0.2);
    }
}
