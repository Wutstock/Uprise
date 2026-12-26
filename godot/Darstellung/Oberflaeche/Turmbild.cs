using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Oberflaeche;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Farben der Turmübersicht für die gewählte Ansicht; null je Raum oder Bauteil = gewöhnliche Farbe.</summary>
public sealed record Uebersichtsfarben(Func<Raum, Color?> Raum, Func<Bauteil, Color?> Teil);

/// <summary>
/// Das Bild in der <see cref="Turmuebersicht"/>: Räume als Kästchen samt Keller, Tragwerk als Linien, Rahmen für den sichtbaren
/// Ausschnitt, Probleme und Neuigkeiten mit denselben Zeichen wie in der Infoleiste. Klicken springt, Ziehen nimmt die Kamera mit.
/// Zeichnet nur neu, wenn sich etwas ändert (Prüfung F-06); in einer Ansicht außerdem jede Sekunde.
/// </summary>
public partial class Turmbild : Control
{
    private const double Takt = 1;
    private const float ZeichenPx = 14;

    private static readonly Color Himmel = new("a9c9d2");
    private static readonly Color Erde = new("7d5a3a");
    private static readonly Color Gras = new("5f8a3c");
    private static readonly Color Tragwerk = new("4a2e1c");
    private static readonly Color Rahmen = new("fff3c4");
    private static readonly Color RahmenKontur = new("2a1a10");

    private readonly List<(Raum Raum, Rect2 Flaeche, Color Farbe)> _raeume = new();
    private readonly List<(Vector2 A, Vector2 B, Color Farbe)> _teile = new();
    private readonly List<(Vector2 Ort, string Grund)> _probleme = new();
    private List<Uprise.Core.Hilfe.Problem> _warnungen = new();
    private (Bauwerk Bauwerk, Raumplan Plan, IReadOnlySet<int> Gewarnt)? _quelle;
    private Rect2 _sichtM;
    private bool _zieht;
    private double _bisNaechstes;

    /// <summary>Gewünschte Stelle in Metern.</summary>
    public event Action<double, double>? Springen;

    /// <summary>Farben der gewählten Ansicht; liefert null in der normalen Ansicht.</summary>
    public Func<Uebersichtsfarben?> Farben { get; set; } = () => null;

    /// <summary>Orte der Neuigkeiten (Meter), für den kleinen Brief.</summary>
    public Func<IEnumerable<(double X, double Y)>> Neuigkeiten { get; set; } = () => Array.Empty<(double, double)>();

    public Turmmassstab Massstab { get; private set; } = Turmmassstab.Fuer(30, 0, 0);

    public Turmbild()
    {
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        TextureFilter = TextureFilterEnum.Nearest;
        TooltipText = " "; // der Text kommt aus _GetTooltip
    }

    public void Zeigen(Bauwerk bw, Raumplan plan, IReadOnlySet<int> gewarnt)
    {
        _quelle = (bw, plan, gewarnt);
        Aufbauen();
    }

    /// <summary>Ansicht gewechselt: gleich neu einfärben.</summary>
    public void Auffrischen() => Aufbauen();

    private void Aufbauen()
    {
        if (_quelle is not var (bw, plan, gewarnt)) return;
        int h = plan.Katalog.RaumhoeheM;
        var teile = bw.Bauteile.Where(b => !b.IstFundament).ToList();
        double hoechste = teile.Select(b => Math.Max(b.Start.YMeter, b.Ende.YMeter)).DefaultIfEmpty(0).Max();
        double tiefste = plan.Raeume.Select(r => (double)r.BodenM(h)).Concat(teile.Select(b => Math.Min(b.Start.YMeter, b.Ende.YMeter))).DefaultIfEmpty(0).Min();
        Massstab = Turmmassstab.Fuer(bw.Grundstueck.BreiteMeter, hoechste, tiefste);
        var farben = Farben();
        _raeume.Clear();
        _teile.Clear();
        _probleme.Clear();
        foreach (var r in plan.Raeume)
        {
            var farbe = farben is null ? new Color(plan.Katalog[r.ArtId].Farbe) : farben.Raum(r) ?? new Color(0.45f, 0.43f, 0.42f);
            if (r.ImBau) farbe = farbe with { A = 0.4f };
            _raeume.Add((r, new Rect2(r.VonM, r.BodenM(h), r.BreiteM, h), farbe));
            if (Problem(plan, r) is { } grund) _probleme.Add((new Vector2((r.VonM + r.BisM) / 2f, r.BodenM(h) + h / 2f), grund));
        }
        foreach (var b in teile)
        {
            var (a, e) = (new Vector2((float)b.Start.XMeter, (float)b.Start.YMeter), new Vector2((float)b.Ende.XMeter, (float)b.Ende.YMeter));
            _teile.Add((a, e, farben?.Teil(b) ?? Tragwerk));
            if (gewarnt.Contains(b.Id)) _probleme.Add(((a + e) / 2, T("überlastet")));
        }
        QueueRedraw();
    }

    private static string? Problem(Raumplan plan, Raum r) => r.Kaputt ? T("kaputt") : r.Zustand < 0.4 ? T("dringend reparieren")
        : !r.ImBau && !plan.Erreichbar(r) ? T("nicht erreichbar") : null;

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0) return;
        _bisNaechstes = Takt;
        if (Farben() is not null) Aufbauen();
        else QueueRedraw(); // Neuigkeiten kommen und gehen
    }

    /// <summary>Sichtbarer Ausschnitt in Metern (links unten, Breite, Höhe).</summary>
    public void Ausschnitt(Rect2 meter)
    {
        if (meter == _sichtM) return;
        _sichtM = meter;
        QueueRedraw();
    }

    /// <summary>Warnungen aus der Infoleiste, die eine Stelle im Turm haben.</summary>
    public void WarnungenSetzen(IEnumerable<Uprise.Core.Hilfe.Problem> warnungen)
    {
        var neu = warnungen.Where(p => p.XMeter is not null && p.YMeter is not null).ToList();
        if (neu.SequenceEqual(_warnungen)) return;
        _warnungen = neu;
        QueueRedraw();
    }

    /// <summary>Stellen mit Warnzeichen; meinen zwei Quellen dieselbe Stelle, steht dort nur eines.</summary>
    internal List<Vector2> Warnorte()
    {
        var orte = _probleme.Select(p => p.Ort).ToList();
        foreach (var w in _warnungen)
        {
            var ort = new Vector2((float)w.XMeter!.Value, (float)w.YMeter!.Value);
            if (!orte.Any(o => o.DistanceTo(ort) < 1)) orte.Add(ort);
        }
        return orte;
    }

    private Vector2 Punkt(double xM, double yM)
    {
        var (x, y) = Massstab.ZuBild(xM, yM, Size.X, Size.Y);
        return new Vector2((float)x, (float)y);
    }

    internal (double X, double Y) Meter(Vector2 lokal) => Massstab.ZuMeter(lokal.X, lokal.Y, Size.X, Size.Y);

    internal Vector2 GlobalVon(double xM, double yM) => GlobalPosition + Punkt(xM, yM);

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Himmel);
        float boden = Punkt(0, 0).Y;
        DrawRect(new Rect2(0, boden, Size.X, Size.Y - boden), Erde);
        float m = (float)Massstab.PixelJeMeter(Size.X, Size.Y);
        foreach (var (_, f, farbe) in _raeume)
            DrawRect(new Rect2(Punkt(f.Position.X, f.Position.Y + f.Size.Y), new Vector2(f.Size.X * m, f.Size.Y * m)), farbe);
        DrawLine(new Vector2(0, boden), new Vector2(Size.X, boden), Gras, 2);
        foreach (var (a, b, farbe) in _teile) DrawLine(Punkt(a.X, a.Y), Punkt(b.X, b.Y), farbe, farbe == Tragwerk ? 1 : 2);
        foreach (var (x, y) in Neuigkeiten()) Zeichen(Punkt(x, y), Infoleiste.Neuigkeiten);
        foreach (var ort in Warnorte()) Zeichen(Punkt(ort.X, ort.Y), Infoleiste.Probleme);
        if (_sichtM.Size != Vector2.Zero)
        {
            var a = Punkt(_sichtM.Position.X, _sichtM.Position.Y + _sichtM.Size.Y);
            var b = Punkt(_sichtM.Position.X + _sichtM.Size.X, _sichtM.Position.Y);
            var r = new Rect2(a, b - a).Intersection(new Rect2(Vector2.Zero, Size)).Grow(-1.5f);
            if (r.HasArea())
            {
                DrawRect(r, RahmenKontur, filled: false, width: 3);
                DrawRect(r, Rahmen, filled: false, width: 1.5f);
            }
        }
        DrawRect(new Rect2(Vector2.Zero, Size), RahmenKontur, filled: false, width: 2);
    }

    /// <summary>Zeichen der Infoleiste, ganz im Bild; ohne Grafik ein roter Punkt.</summary>
    private void Zeichen(Vector2 mitte, int index)
    {
        float halb = ZeichenPx / 2;
        mitte = mitte.Clamp(new Vector2(halb, halb), new Vector2(Math.Max(halb, Size.X - halb), Math.Max(halb, Size.Y - halb)));
        if (Infoleiste.Bild(index) is { } bild)
            DrawTextureRect(bild, new Rect2((mitte - new Vector2(halb, halb)).Round(), new Vector2(ZeichenPx, ZeichenPx)), false);
        else DrawCircle(mitte, 3.5f, new Color("ff4a3a"));
    }

    public override string _GetTooltip(Vector2 atPosition)
    {
        var (x, y) = Meter(atPosition);
        string hilfe = T("Klick = dorthin springen, ziehen = Kamera mitnehmen.");
        if (_quelle is not var (_, plan, _) || plan.RaumAm(x, y) is not { } r) return hilfe;
        string name = plan.Katalog[r.ArtId].Name;
        return (Problem(plan, r) is { } p ? $"{name}: {p}" : name) + "\n" + hilfe;
    }

    public override void _GuiInput(InputEvent ereignis)
    {
        if (ereignis is InputEventMouseButton { ButtonIndex: MouseButton.Left } klick) _zieht = klick.Pressed;
        else if (ereignis is not InputEventMouseMotion || !_zieht) return;
        if (_zieht)
        {
            var (x, y) = Meter(((InputEventMouse)ereignis).Position);
            Springen?.Invoke(x, y);
        }
        AcceptEvent();
    }
}
