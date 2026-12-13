using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Gemeinsame Farben und Schrift der Verwaltungs-Grafiken (T-92). Farben: feste Reihenfolge, für dunklen Grund
/// geprüft (8 Farbtöne, gut unterscheidbar auch bei Farbschwäche); Text immer in Schriftfarbe, nie in Reihenfarbe.
/// </summary>
public static class Diagrammfarben
{
    public static readonly Color[] Reihen =
    {
        // Ruhigere Töne (Norman 12.12.2026, T-148: „etwas weniger grelle Farben“), gleiche Reihenfolge der Farbtöne.
        new("6f9bc9"), new("c98a5e"), new("5fa596"), new("bfa15e"), new("b9809c"), new("79a873"), new("9a90c9"), new("c78787"),
    };

    /// <summary>Einnahmen und Ausgaben, gedämpft statt Ampelgrün/-rot.</summary>
    public static readonly Color Gewinn = new("74a982"), Verlust = new("c4776c");

    public static readonly Color Sonstiges = new("8a8a8a");
    public static readonly Color Schrift = new("efefef");
    public static readonly Color Leise = new("9c9c9c");
    public static readonly Color Gitter = new(1, 1, 1, 0.08f);
    public static readonly Color Achse = new(1, 1, 1, 0.22f);
    public static readonly Color Grund = new(0.07f, 0.09f, 0.11f, 0.85f);

    /// <summary>Feste Farbe einer Sache (−1 = Sonstiges).</summary>
    public static Color Fuer(int nummer) => nummer < 0 ? Sonstiges : Reihen[nummer % Reihen.Length];

    internal static Font Font => ThemeDB.FallbackFont;
}

/// <summary>
/// Liniendiagramm: ein Wert je Spieltag, mehrere Linien auf EINER Achse (nie zwei Skalen). Legende oben,
/// beim Überfahren mit der Maus eine senkrechte Linie mit allen Werten dieses Tages.
/// </summary>
public partial class Liniendiagramm : Control
{
    public sealed record Linie(Datenreihe Reihe, Color Farbe);

    private const float Links = 60, Rechts = 12, Oben = 26, Unten = 22;
    private IReadOnlyList<Linie> _linien = Array.Empty<Linie>();
    private int _von = 1, _bis = 1;
    private double _max = 1;
    private Func<double, string> _format = v => v.ToString("0");
    private string _leer = "";
    private float? _mausX;

    public Liniendiagramm()
    {
        CustomMinimumSize = new Vector2(580, 180);
        MouseFilter = MouseFilterEnum.Pass;
    }

    /// <param name="festMax">Feste Obergrenze (z. B. 100 bei Prozent); sonst eine runde Zahl über dem größten Wert.</param>
    public void Setzen(int von, int bis, IReadOnlyList<Linie> linien, Func<double, string> format, string leer, double? festMax = null)
    {
        (_von, _bis, _linien, _format, _leer) = (von, Math.Max(von, bis), linien, format, leer);
        double groesster = linien.SelectMany(l => l.Reihe.Punkte).Select(p => p.Wert).DefaultIfEmpty(0).Max();
        _max = festMax ?? RundNachOben(groesster);
        QueueRedraw();
    }

    /// <summary>Anzahl gezeichneter Punkte (für die Probe).</summary>
    internal int Punkte => _linien.Sum(l => l.Reihe.Punkte.Count);

    /// <summary>1, 2 oder 5 mal eine Zehnerpotenz, mindestens 10.</summary>
    public static double RundNachOben(double wert)
    {
        if (wert <= 10) return 10;
        double stelle = Math.Pow(10, Math.Floor(Math.Log10(wert)));
        foreach (double f in new[] { 1.0, 2, 2.5, 5, 10 }) if (f * stelle >= wert) return f * stelle;
        return 10 * stelle;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { _mausX = m.Position.X; QueueRedraw(); }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationMouseExit) { _mausX = null; QueueRedraw(); }
    }

    private Rect2 Flaeche => new(Links, Oben, Size.X - Links - Rechts, Size.Y - Oben - Unten);

    private float X(int tag) => _bis == _von ? Flaeche.GetCenter().X : Flaeche.Position.X + Flaeche.Size.X * (tag - _von) / (_bis - _von);

    private float Y(double wert) => Flaeche.End.Y - Flaeche.Size.Y * (float)Math.Clamp(wert / _max, 0, 1);

    public override void _Draw()
    {
        var f = Diagrammfarben.Font;
        int gross = UiBaukasten.Schrift(13), klein = UiBaukasten.Schrift(11);
        DrawRect(new Rect2(Vector2.Zero, Size), Diagrammfarben.Grund);
        // Legende oben links: Farbfeld + Name (Text in Schriftfarbe).
        float lx = Links;
        foreach (var l in _linien)
        {
            DrawRect(new Rect2(lx, 8, 12, 12), l.Farbe);
            DrawString(f, new Vector2(lx + 17, 19), l.Reihe.Name, HorizontalAlignment.Left, -1, gross, Diagrammfarben.Schrift);
            lx += 17 + f.GetStringSize(l.Reihe.Name, HorizontalAlignment.Left, -1, gross).X + 18;
        }
        // Gitter und Achsenbeschriftung, zurückhaltend.
        for (int i = 0; i <= 4; i++)
        {
            float y = Y(_max * i / 4);
            DrawLine(new Vector2(Links, y), new Vector2(Size.X - Rechts, y), i == 0 ? Diagrammfarben.Achse : Diagrammfarben.Gitter, 1);
            DrawString(f, new Vector2(4, y + 4), _format(_max * i / 4), HorizontalAlignment.Right, Links - 10, klein, Diagrammfarben.Leise);
        }
        int schritt = Math.Max(1, (int)Math.Ceiling((_bis - _von + 1) / 7.0));
        for (int tag = _von; tag <= _bis; tag += schritt)
            DrawString(f, new Vector2(X(tag) - 30, Size.Y - 5), T("Tag {0}", tag), HorizontalAlignment.Center, 60, klein, Diagrammfarben.Leise);
        if (Punkte == 0)
        {
            DrawString(f, new Vector2(Links, Flaeche.GetCenter().Y), _leer, HorizontalAlignment.Center, Flaeche.Size.X, gross, Diagrammfarben.Leise);
            return;
        }
        // Linien 2 px, Punkte mit Ring in Grundfarbe, damit sich Überlappungen abheben.
        foreach (var l in _linien)
        {
            var p = l.Reihe.Punkte.Select(t => new Vector2(X(t.Tag), Y(t.Wert))).ToArray();
            if (p.Length > 1) DrawPolyline(p, l.Farbe, 2, true);
            foreach (var q in p) { DrawCircle(q, 5, Diagrammfarben.Grund); DrawCircle(q, 3.5f, l.Farbe); }
        }
        Hover(f, gross);
    }

    /// <summary>Senkrechte Linie am nächsten Tag und ein Kästchen mit allen Werten dieses Tages.</summary>
    private void Hover(Font f, int groesse)
    {
        if (_mausX is not { } mx || mx < Links - 10 || mx > Size.X - Rechts + 10) return;
        int tag = _bis == _von ? _von : Math.Clamp((int)Math.Round(_von + (mx - Links) / Flaeche.Size.X * (_bis - _von)), _von, _bis);
        float x = X(tag);
        DrawLine(new Vector2(x, Oben), new Vector2(x, Flaeche.End.Y), Diagrammfarben.Leise, 1);
        var zeilen = new List<(string Text, Color? Farbe)> { (T("Tag {0}", tag), null) };
        foreach (var l in _linien)
        {
            var p = l.Reihe.Punkte.FirstOrDefault(t => t.Tag == tag);
            zeilen.Add(($"{l.Reihe.Name}: {(p is null ? "–" : _format(p.Wert))}", l.Farbe));
        }
        float zh = groesse + 6, breite = zeilen.Max(z => f.GetStringSize(z.Text, HorizontalAlignment.Left, -1, groesse).X) + 34;
        float bx = x + 10 + breite > Size.X ? x - 10 - breite : x + 10;
        var kasten = new Rect2(bx, Oben + 4, breite, zeilen.Count * zh + 8);
        DrawRect(kasten, new Color(0.04f, 0.05f, 0.06f, 0.95f));
        DrawRect(kasten, Diagrammfarben.Achse, false, 1);
        for (int i = 0; i < zeilen.Count; i++)
        {
            float y = kasten.Position.Y + 4 + (i + 1) * zh - 6;
            if (zeilen[i].Farbe is { } c) DrawRect(new Rect2(bx + 8, y - groesse + 3, 10, 10), c);
            DrawString(f, new Vector2(bx + (zeilen[i].Farbe is null ? 8 : 24), y), zeilen[i].Text, HorizontalAlignment.Left, -1, groesse, Diagrammfarben.Schrift);
        }
    }
}

/// <summary>
/// Kuchendiagramm mit Legende rechts (Name, Betrag, Anteil in %), damit man es auch ohne Farben lesen kann.
/// Feste Farbe je Sache; Stücke durch eine schmale Fuge getrennt; die Maus hebt ein Stück und seine Zeile hervor.
/// </summary>
public partial class Kuchendiagramm : Control
{
    private IReadOnlyList<Anteil> _anteile = Array.Empty<Anteil>();
    private Func<double, string> _format = v => v.ToString("0");
    private string _leer = "";
    private int _hervor = -1;
    private const float Zeilenhoehe = 22;

    public Kuchendiagramm()
    {
        CustomMinimumSize = new Vector2(580, 160);
        MouseFilter = MouseFilterEnum.Pass;
    }

    public void Setzen(IReadOnlyList<Anteil> anteile, Func<double, string> format, string leer)
    {
        (_anteile, _format, _leer) = (anteile, format, leer);
        _hervor = -1;
        QueueRedraw();
    }

    internal int Stuecke => _anteile.Count;

    private float Radius => Math.Min(Size.Y / 2 - 8, 72);

    private Vector2 Mitte => new(Radius + 14, Size.Y / 2);

    private double Summe => _anteile.Sum(a => a.Wert);

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseMotion m) return;
        int neu = StueckBei(m.Position);
        if (neu != _hervor) { _hervor = neu; QueueRedraw(); }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationMouseExit && _hervor >= 0) { _hervor = -1; QueueRedraw(); }
    }

    /// <summary>Stück unter der Maus: im Kuchen nach Winkel, in der Legende nach Zeile.</summary>
    private int StueckBei(Vector2 p)
    {
        if (_anteile.Count == 0) return -1;
        var d = p - Mitte;
        if (d.Length() <= Radius)
        {
            double winkel = (Math.Atan2(d.Y, d.X) + Math.PI / 2 + 2 * Math.PI) % (2 * Math.PI), lauf = 0;
            for (int i = 0; i < _anteile.Count; i++)
            {
                lauf += _anteile[i].Wert / Summe * 2 * Math.PI;
                if (winkel <= lauf) return i;
            }
            return _anteile.Count - 1;
        }
        float lx = Mitte.X + Radius + 24, oben = LegendeOben;
        int zeile = (int)Math.Floor((p.Y - oben) / Zeilenhoehe);
        return p.X >= lx && zeile >= 0 && zeile < _anteile.Count ? zeile : -1;
    }

    private float LegendeOben => Math.Max(4, Size.Y / 2 - _anteile.Count * Zeilenhoehe / 2);

    public override void _Draw()
    {
        var f = Diagrammfarben.Font;
        int gross = UiBaukasten.Schrift(13);
        DrawRect(new Rect2(Vector2.Zero, Size), Diagrammfarben.Grund);
        if (_anteile.Count == 0 || Summe <= 0)
        {
            DrawString(f, new Vector2(0, Size.Y / 2), _leer, HorizontalAlignment.Center, Size.X, gross, Diagrammfarben.Leise);
            return;
        }
        double start = -Math.PI / 2;
        for (int i = 0; i < _anteile.Count; i++)
        {
            double bogen = _anteile[i].Wert / Summe * 2 * Math.PI;
            float r = i == _hervor ? Radius + 5 : Radius;
            int schritte = Math.Max(2, (int)(bogen * 24));
            var punkte = new List<Vector2> { Mitte };
            for (int s = 0; s <= schritte; s++)
            {
                double w = start + bogen * s / schritte;
                punkte.Add(Mitte + new Vector2((float)Math.Cos(w), (float)Math.Sin(w)) * r);
            }
            if (_anteile.Count == 1) punkte.RemoveAt(0);
            DrawColoredPolygon(punkte.ToArray(), Diagrammfarben.Fuer(_anteile[i].Farbe));
            start += bogen;
        }
        // Fugen zwischen den Stücken in Grundfarbe (2 px).
        if (_anteile.Count > 1)
        {
            start = -Math.PI / 2;
            foreach (var a in _anteile)
            {
                DrawLine(Mitte, Mitte + new Vector2((float)Math.Cos(start), (float)Math.Sin(start)) * (Radius + 6), Diagrammfarben.Grund, 2);
                start += a.Wert / Summe * 2 * Math.PI;
            }
        }
        // Legende: Farbfeld, Name, Betrag und Prozent – Text in Schriftfarbe.
        float lx = Mitte.X + Radius + 24, oben = LegendeOben;
        for (int i = 0; i < _anteile.Count; i++)
        {
            var a = _anteile[i];
            float y = oben + i * Zeilenhoehe;
            if (i == _hervor) DrawRect(new Rect2(lx - 6, y, Size.X - lx, Zeilenhoehe), UiBaukasten.ZeileHover);
            DrawRect(new Rect2(lx, y + 5, 12, 12), Diagrammfarben.Fuer(a.Farbe));
            DrawString(f, new Vector2(lx + 18, y + 16), a.Name, HorizontalAlignment.Left, 200, gross, Diagrammfarben.Schrift);
            DrawString(f, new Vector2(lx + 220, y + 16), _format(a.Wert), HorizontalAlignment.Right, 100, gross, Diagrammfarben.Schrift);
            DrawString(f, new Vector2(lx + 330, y + 16), Mass.Prozent(a.Wert / Summe), HorizontalAlignment.Right, 56, gross, Diagrammfarben.Leise);
        }
    }
}
