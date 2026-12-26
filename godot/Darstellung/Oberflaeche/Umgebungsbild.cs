using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Umgebung;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Das Kartenblatt der Umgebung im Holzrahmen (Norman R43, 26.12.2026): Landschaft, Nebel als leeres Papier, Haus und entdeckte
/// Orte. Ein Klick wählt eine Stelle; was damit geschieht, entscheidet die <see cref="Kartenansicht"/>.
/// </summary>
public partial class Umgebungsbild : Control
{
    private static readonly Color Tinte = new("2a1a10");
    private static readonly Color Band = new("f0e4c4", 0.92f);
    private static readonly Color BandAngebunden = new("cfe3a8", 0.95f);
    private Erkundung? _erkundung;
    private Ortsanbindung? _anbindung;
    private ImageTexture? _blatt;
    private float _zoom = 1;

    public event Action<double, double>? Gewaehlt;

    /// <summary>Klick auf einen entdeckten Ort.</summary>
    public event Action<Ort>? OrtGewaehlt;

    /// <summary>Angeklickte Stelle in Kilometern, mit Fähnchen gezeigt.</summary>
    public (double XKm, double YKm)? Ziel { get; private set; }

    public Umgebungsbild()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        ClipContents = true;
        MouseDefaultCursorShape = CursorShape.Cross;
    }

    /// <param name="zoom">1 = ganze Region, 2 = Nachbarschaft (halber Ausschnitt um das Haus).</param>
    public void Zeigen(Erkundung erkundung, Ortsanbindung anbindung, float zoom)
    {
        _erkundung = erkundung;
        _anbindung = anbindung;
        _zoom = zoom;
        BlattErneuern();
    }

    /// <summary>Der Nebel hat sich geändert: Blatt neu malen.</summary>
    public void BlattErneuern()
    {
        if (_erkundung is null) return;
        _blatt = ImageTexture.CreateFromImage(Kartenbilder.Blatt(_erkundung.Landschaft, _erkundung.Bekannt));
        QueueRedraw();
    }

    public void ZielSetzen((double XKm, double YKm)? ziel)
    {
        Ziel = ziel;
        QueueRedraw();
    }

    // ---------- Maßstab ----------

    /// <summary>Bildpunkte je Kilometer.</summary>
    private float Massstab => _erkundung is { } e ? Size.X * _zoom / (float)(e.Landschaft.Felder * e.Landschaft.FeldKm) : 1;

    internal Vector2 Punkt(double xKm, double yKm) => Size / 2 + new Vector2((float)xKm, -(float)yKm) * Massstab;

    private (double XKm, double YKm) Km(Vector2 p) => ((p.X - Size.X / 2) / Massstab, -(p.Y - Size.Y / 2) / Massstab);

    // ---------- Zeichnen ----------

    public override void _Draw()
    {
        if (_erkundung is not { } e || _blatt is null) return;
        DrawTextureRect(_blatt, new Rect2(Size / 2 * (1 - _zoom), Size * _zoom), false);
        Eintrag("haus", T("Dein Haus"), Punkt(0, 0), namenOben: true); // Orte schreiben unten, so bleibt das nahe Dorf lesbar
        foreach (var o in e.Bekannte) Eintrag(o.Bild, _anbindung!.IstAngebunden(o) ? "✓ " + o.Name : o.Name, Punkt(o.XKm, o.YKm), angebunden: _anbindung.IstAngebunden(o));
        if (e.Unterwegs is { } a) Fahne(Punkt(a.XKm, a.YKm), unterwegs: true);
        if (Ziel is { } z) Fahne(Punkt(z.XKm, z.YKm), unterwegs: false);
        // Kilometerleiste unten rechts (links stehen kurze Meldungen)
        float km5 = 5 * Massstab;
        var links = new Vector2(Size.X - km5 - 16, Size.Y - 16);
        DrawRect(new Rect2(links - new Vector2(6, 22), new Vector2(km5 + 12, 30)), Band);
        DrawLine(links, links + new Vector2(km5, 0), Tinte, 3);
        DrawString(Stilthema.Textschrift, links - new Vector2(0, 6), T("5 km"), HorizontalAlignment.Left, -1, Schrift(14), Tinte);
    }

    private void Eintrag(string bild, string name, Vector2 ort, bool namenOben = false, bool angebunden = false)
    {
        float g = Kartenbilder.Zeichen * 1.5f;
        Kartenbilder.ZeichenMalen(this, bild, new Rect2((ort - new Vector2(g, g) / 2).Round(), new Vector2(g, g)));
        int schrift = Schrift(14);
        var masse = Stilthema.Textschrift.GetStringSize(name, HorizontalAlignment.Left, -1, schrift);
        var feld = new Rect2(ort + new Vector2(-masse.X / 2 - 5, namenOben ? -g / 2 - masse.Y - 1 : g / 2 + 1), new Vector2(masse.X + 10, masse.Y));
        feld.Position = new Vector2(Math.Clamp(feld.Position.X, 2, Math.Max(2, Size.X - feld.Size.X - 2)), Math.Min(feld.Position.Y, Size.Y - feld.Size.Y - 2));
        DrawRect(feld, angebunden ? BandAngebunden : Band);
        DrawString(Stilthema.Textschrift, feld.Position + new Vector2(5, Stilthema.Textschrift.GetAscent(schrift)), name, HorizontalAlignment.Left, -1, schrift, Tinte);
    }

    private void Fahne(Vector2 ort, bool unterwegs)
    {
        float g = Kartenbilder.Zeichen * 1.5f;
        if (unterwegs) DrawDashedLine(Punkt(0, 0), ort, Tinte, 3, 9);
        Kartenbilder.ZeichenMalen(this, "fahne", new Rect2(ort - new Vector2(g * 0.3f, g * 0.9f), new Vector2(g, g)));
    }

    public override void _GuiInput(InputEvent ereignis)
    {
        if (ereignis is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } klick) return;
        var ort = _erkundung?.Bekannte.Where(o => Punkt(o.XKm, o.YKm).DistanceTo(klick.Position) <= Kartenbilder.Zeichen * 1.5f)
            .MinBy(o => Punkt(o.XKm, o.YKm).DistanceTo(klick.Position));
        var (x, y) = Km(klick.Position);
        if (ort is not null) OrtGewaehlt?.Invoke(ort);
        else Gewaehlt?.Invoke(x, y);
        AcceptEvent();
    }
}
