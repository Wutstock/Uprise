using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Turmuebersicht am rechten Rand (UI-Konzept 2 F, F-UI-07): der ganze Turm im Kleinen, ein Rahmen fuer den sichtbaren
/// Ausschnitt, Probleme als rote Punkte. Klick = dorthin springen. Zeichnet nur neu, wenn sich etwas aendert (Pruefung F-06).
/// </summary>
public partial class Turmuebersicht : Control
{
    public const float Breite = 120, Oben = 152, FreiUnten = 130;
    private const float Rand = 6, MindestHoeheM = 15, LuftObenM = 6;

    private static readonly Color Himmel = new(0.11f, 0.15f, 0.19f, 0.85f);
    private static readonly Color Erde = new("5a4430");
    private static readonly Color Tragwerk = new("d8c8a8");
    private static readonly Color Rot = new("ff4a3a");
    private static readonly Color Rahmen = new(1, 0.85f, 0.3f);

    private readonly List<(Rect2 Flaeche, Color Farbe)> _raeume = new();
    private readonly List<(Vector2 A, Vector2 B)> _teile = new();
    private readonly List<(Vector2 Ort, string Grund)> _probleme = new();
    private double _breiteM = 30, _hoeheM = MindestHoeheM;
    private Rect2 _sichtM;

    /// <summary>Gewuenschte Stelle in Metern.</summary>
    public event Action<double, double>? Springen;

    public Turmuebersicht()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        OffsetLeft = -Breite - 12;
        OffsetRight = -12;
        OffsetTop = Oben;
        OffsetBottom = Oben + 80;
        MouseFilter = MouseFilterEnum.Stop;
        TooltipText = T("Der ganze Turm im Kleinen. Klick = dorthin springen. Rote Punkte = Probleme.");
        Visible = false;
    }

    /// <summary>Neu aufbauen nach einer Aenderung am Turm.</summary>
    public void Zeigen(Bauwerk bw, Raumplan plan, IReadOnlySet<int> gewarnt)
    {
        _breiteM = Math.Max(1, bw.Grundstueck.BreiteMeter);
        double hoechste = bw.Bauteile.Select(b => Math.Max(b.Start.YMeter, b.Ende.YMeter)).DefaultIfEmpty(0).Max();
        _hoeheM = Math.Max(MindestHoeheM, hoechste + LuftObenM);
        // So hoch wie der Turm es braucht (Breite fest), hoechstens bis ueber die Werkzeugleiste.
        float hoehe = (float)(_hoeheM * (Breite - 2 * Rand) / _breiteM) + 2 * Rand;
        OffsetBottom = Oben + Math.Min(hoehe, Math.Max(80, GetViewportRect().Size.Y - Oben - FreiUnten));
        int h = plan.Katalog.RaumhoeheM;
        _raeume.Clear();
        _teile.Clear();
        _probleme.Clear();
        foreach (var r in plan.Raeume)
        {
            var farbe = new Color(plan.Katalog[r.ArtId].Farbe);
            if (r.ImBau) farbe = farbe with { A = 0.4f };
            _raeume.Add((new Rect2(r.VonM, r.BodenM(h), r.BreiteM, h), farbe));
            string? grund = r.Kaputt ? T("kaputt") : r.Zustand < 0.4 ? T("dringend reparieren")
                : !r.ImBau && !plan.Erreichbar(r) ? T("nicht erreichbar") : null;
            if (grund is not null) _probleme.Add((new Vector2((r.VonM + r.BisM) / 2f, r.BodenM(h) + h / 2f), grund));
        }
        foreach (var b in bw.Bauteile.Where(b => !b.IstFundament))
        {
            _teile.Add((new Vector2((float)b.Start.XMeter, (float)b.Start.YMeter), new Vector2((float)b.Ende.XMeter, (float)b.Ende.YMeter)));
            if (gewarnt.Contains(b.Id))
                _probleme.Add((new Vector2((float)(b.Start.XMeter + b.Ende.XMeter) / 2, (float)(b.Start.YMeter + b.Ende.YMeter) / 2), T("überlastet")));
        }
        QueueRedraw();
    }

    /// <summary>Sichtbarer Ausschnitt in Metern (links unten, Breite, Hoehe).</summary>
    public void Ausschnitt(Rect2 meter)
    {
        if (meter == _sichtM) return;
        _sichtM = meter;
        QueueRedraw();
    }

    internal int Probleme => _probleme.Count;

    private float Massstab => Math.Min((Size.X - 2 * Rand) / (float)_breiteM, (Size.Y - 2 * Rand) / (float)_hoeheM);

    private Vector2 Punkt(double xM, double yM)
    {
        float m = Massstab;
        float links = (Size.X - (float)_breiteM * m) / 2;
        return new Vector2(links + (float)xM * m, Size.Y - Rand - (float)yM * m);
    }

    internal (double X, double Y) Meter(Vector2 lokal)
    {
        float m = Massstab;
        float links = (Size.X - (float)_breiteM * m) / 2;
        return ((lokal.X - links) / m, (Size.Y - Rand - lokal.Y) / m);
    }

    internal Vector2 GlobalVon(double xM, double yM) => GlobalPosition + Punkt(xM, yM);

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Himmel);
        var boden = Punkt(0, 0);
        DrawRect(new Rect2(0, boden.Y, Size.X, Size.Y - boden.Y), Erde);
        float m = Massstab;
        foreach (var (f, farbe) in _raeume)
        {
            var obenLinks = Punkt(f.Position.X, f.Position.Y + f.Size.Y);
            DrawRect(new Rect2(obenLinks, new Vector2(f.Size.X * m, f.Size.Y * m)), farbe);
        }
        foreach (var (a, b) in _teile) DrawLine(Punkt(a.X, a.Y), Punkt(b.X, b.Y), Tragwerk, 1);
        foreach (var (ort, _) in _probleme) DrawCircle(Punkt(ort.X, ort.Y), 3.5f, Rot);
        if (_sichtM.Size != Vector2.Zero)
        {
            var a = Punkt(_sichtM.Position.X, _sichtM.Position.Y + _sichtM.Size.Y);
            var b = Punkt(_sichtM.Position.X + _sichtM.Size.X, _sichtM.Position.Y);
            var r = new Rect2(a, b - a).Intersection(new Rect2(Vector2.Zero, Size));
            DrawRect(r, Rahmen, filled: false, width: 1.5f);
        }
        DrawRect(new Rect2(Vector2.Zero, Size), PanelRand, filled: false, width: 2);
    }

    public override void _GuiInput(InputEvent ereignis)
    {
        if (ereignis is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } klick) return;
        var (x, y) = Meter(klick.Position);
        Springen?.Invoke(Math.Clamp(x, 0, _breiteM), Math.Clamp(y, 0, _hoeheM));
        AcceptEvent();
    }
}
