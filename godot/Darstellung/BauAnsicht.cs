using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>
/// Zeichnet Himmel-Raster, Boden, Bauteile, Vorschau und Auswahl (Stufe 0.1, F2: einfache Bauteile in
/// Materialfarben der Probe v2 mit dunkler Kontur, keine Verlaeufe). Liest nur aus dem Kern, aendert nichts.
/// </summary>
public partial class BauAnsicht : Node2D
{
    private static readonly Color Kontur = new("2a1d14");
    private static readonly Color Haengend = new("d23a2a");
    private static readonly Color AuswahlFarbe = new("ffd84a");
    private static readonly Color Erde = new("6b4f35");
    private static readonly Color ErdeDunkel = new("4e3926");
    private static readonly Color Grasnarbe = new("5d7a3a");
    private static readonly Color LinieMeter = new(1, 1, 1, 0.32f);
    private static readonly Color LinieStockwerk = new(0.13f, 0.29f, 0.40f, 0.55f);
    private static readonly Color LinieViertel = new(1, 1, 1, 0.15f);
    private static readonly Color AussenSchatten = new(0.1f, 0.15f, 0.2f, 0.18f);

    public Bauwerk? Bauwerk { get; set; }
    public Kamera? Kamera { get; set; }
    public IReadOnlySet<int> HaengendeIds { get; set; } = new HashSet<int>();
    public int? AuswahlId { get; set; }

    /// <summary>Bauteil, das gerade aufgezogen wird (noch nicht gesetzt).</summary>
    public Bauteil? Vorschau { get; set; }
    public bool VorschauErlaubt { get; set; }

    /// <summary>Eingerasteter Punkt unter der Maus beim Bauen.</summary>
    public Punkt? Fangpunkt { get; set; }

    public override void _Draw()
    {
        if (Bauwerk is null || Kamera is null) return;
        var sicht = SichtbarerBereich();
        ZeichneUmgebung(sicht);
        ZeichneRaster(sicht);
        foreach (var b in Bauwerk.Bauteile)
            ZeichneBauteil(b, HaengendeIds.Contains(b.Id) ? Haengend : null, 1f);
        if (AuswahlId is { } id && Bauwerk.Finde(id) is { } auswahl)
            DrawRect(Flaeche(auswahl).Grow(2 / Kamera.Faktor), AuswahlFarbe, false, 2 / Kamera.Faktor);
        if (Vorschau is not null)
        {
            ZeichneBauteil(Vorschau, VorschauErlaubt ? null : Haengend, 0.6f);
        }
        if (Fangpunkt is { } fp)
        {
            var p = Mass.ZuPixel(fp);
            float r = 5 / Kamera.Faktor;
            DrawLine(p + new Vector2(-r, 0), p + new Vector2(r, 0), AuswahlFarbe, -1);
            DrawLine(p + new Vector2(0, -r), p + new Vector2(0, r), AuswahlFarbe, -1);
        }
    }

    private Rect2 SichtbarerBereich()
    {
        var groesse = GetViewportRect().Size / Kamera!.Faktor;
        return new Rect2(Kamera.Position - groesse / 2, groesse).Grow(Mass.PixelJeMeter);
    }

    private void ZeichneUmgebung(Rect2 sicht)
    {
        // Erde unter der Bodenlinie, mit etwas Grasnarbe und Schichtstreifen.
        float links = sicht.Position.X, rechts = sicht.End.X;
        if (sicht.End.Y > 0)
        {
            DrawRect(new Rect2(links, 0, rechts - links, sicht.End.Y), Erde);
            for (float y = Mass.PixelJeMeter * 2; y < sicht.End.Y; y += Mass.PixelJeMeter * 3)
                DrawRect(new Rect2(links, y, rechts - links, 4), ErdeDunkel);
            DrawRect(new Rect2(links, 0, rechts - links, 4), Grasnarbe);
        }
        // Ausserhalb des Baugelaendes leicht abgedunkelt.
        float breite = Raster.BaugelaendeBreiteMeter * Mass.PixelJeMeter;
        float hoehe = Raster.BaugelaendeHoeheMeter * Mass.PixelJeMeter;
        float oben = Math.Min(sicht.Position.Y, -hoehe);
        if (links < 0) DrawRect(new Rect2(links, oben, -links, -oben), AussenSchatten);
        if (rechts > breite) DrawRect(new Rect2(breite, oben, rechts - breite, -oben), AussenSchatten);
        if (sicht.Position.Y < -hoehe) DrawRect(new Rect2(0, sicht.Position.Y, breite, -hoehe - sicht.Position.Y), AussenSchatten);
    }

    private void ZeichneRaster(Rect2 sicht)
    {
        bool viertel = Kamera!.Faktor >= 2f;
        int maxX = Raster.MaxX, maxY = Raster.MaxY;
        int x0 = Math.Max(0, (int)Math.Floor(sicht.Position.X / Mass.PixelJeMeter * 4));
        int x1 = Math.Min(maxX, (int)Math.Ceiling(sicht.End.X / Mass.PixelJeMeter * 4));
        int y0 = Math.Max(0, (int)Math.Floor(-sicht.End.Y / Mass.PixelJeMeter * 4));
        int y1 = Math.Min(maxY, (int)Math.Ceiling(-sicht.Position.Y / Mass.PixelJeMeter * 4));
        float oben = -maxY / 4f * Mass.PixelJeMeter, unten = 0, links = 0, rechts = maxX / 4f * Mass.PixelJeMeter;

        for (int x = x0; x <= x1; x++)
        {
            Color? farbe = x % 4 == 0 ? LinieMeter : viertel ? LinieViertel : null;
            if (farbe is { } f)
            {
                float px = x / 4f * Mass.PixelJeMeter;
                DrawLine(new Vector2(px, oben), new Vector2(px, unten), f, -1);
            }
        }
        for (int y = y0; y <= y1; y++)
        {
            bool stockwerk = y % (4 * Raster.StockwerkMeter) == 0;
            Color? farbe = stockwerk ? LinieStockwerk
                : y % 4 == 0 ? LinieMeter : viertel ? LinieViertel : null;
            if (farbe is { } f)
            {
                float py = -y / 4f * Mass.PixelJeMeter;
                // Stockwerkslinien 2 Bildschirmpixel stark, damit man die Geschosse sofort sieht.
                DrawLine(new Vector2(links, py), new Vector2(rechts, py), f, stockwerk ? 2 / Kamera.Faktor : -1);
            }
        }
    }

    /// <summary>Rechteck eines Bauteils in Pixeln: 0,25 m dick, mittig auf seiner Linie.</summary>
    public static Rect2 Flaeche(Bauteil b)
    {
        float d = Mass.BauteilDickeMeter * Mass.PixelJeMeter;
        var a = Mass.ZuPixel(b.Start);
        var e = Mass.ZuPixel(b.Ende);
        return b.IstSenkrecht
            ? new Rect2(a.X - d / 2, e.Y, d, a.Y - e.Y)
            : new Rect2(a.X, a.Y - d / 2, e.X - a.X, d);
    }

    private void ZeichneBauteil(Bauteil b, Color? warnFarbe, float deckkraft)
    {
        if (Bauwerk is null || !Bauwerk.Katalog.Gibt(b.MaterialId)) return;
        var material = Bauwerk.Katalog[b.MaterialId];
        var grund = new Color(material.Farbe) with { A = deckkraft };
        var r = Flaeche(b);
        DrawRect(r, grund);
        ZeichneMuster(b, r, grund);
        if (warnFarbe is { } warn)
        {
            // Haengt in der Luft: rot schraffiert mit kraeftigem Rand (anders als jedes Material).
            DrawRect(r, warn with { A = 0.35f * deckkraft });
            ZeichneSchraffur(b, r, new Color(1, 0.93f, 0.85f, 0.9f * deckkraft));
            DrawRect(r, warn with { A = deckkraft }, false, 2 / Kamera!.Faktor);
            return;
        }
        DrawRect(r, Kontur with { A = deckkraft }, false, -1);
    }

    private void ZeichneSchraffur(Bauteil b, Rect2 r, Color farbe)
    {
        float d = Mass.BauteilDickeMeter * Mass.PixelJeMeter;
        if (b.IstSenkrecht)
            for (float y = r.Position.Y; y + d <= r.End.Y; y += d)
                DrawLine(new Vector2(r.Position.X, y + d), new Vector2(r.End.X, y), farbe, -1);
        else
            for (float x = r.Position.X; x + d <= r.End.X; x += d)
                DrawLine(new Vector2(x, r.End.Y), new Vector2(x + d, r.Position.Y), farbe, -1);
    }

    /// <summary>Kleines Muster je Material, damit man es auch ohne Farbe erkennt.</summary>
    private void ZeichneMuster(Bauteil b, Rect2 r, Color grund)
    {
        var hell = grund.Lightened(0.18f);
        var dunkel = grund.Darkened(0.25f);
        float m = Mass.PixelJeMeter;
        switch (b.MaterialId)
        {
            case "holz":
                // Maserung: Streifen entlang des Bauteils.
                if (b.IstSenkrecht) DrawLine(new Vector2(r.Position.X + 3, r.Position.Y), new Vector2(r.Position.X + 3, r.End.Y), hell, -1);
                else DrawLine(new Vector2(r.Position.X, r.Position.Y + 3), new Vector2(r.End.X, r.Position.Y + 3), hell, -1);
                if (b.Art == BauteilArt.Wand)
                    for (float y = r.Position.Y + m / 2; y < r.End.Y; y += m / 2)
                        DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), dunkel, -1);
                break;
            case "mauerwerk":
                // Fugen: alle 0,25 m eine Lagerfuge.
                for (float y = r.Position.Y + m / 4; y < r.End.Y; y += m / 4)
                    DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), hell, -1);
                break;
            case "stahl":
                // Steg in der Mitte (wie ein I-Profil von der Seite).
                if (b.IstSenkrecht) DrawLine(new Vector2(r.GetCenter().X, r.Position.Y), new Vector2(r.GetCenter().X, r.End.Y), dunkel, -1);
                else DrawLine(new Vector2(r.Position.X, r.GetCenter().Y), new Vector2(r.End.X, r.GetCenter().Y), dunkel, -1);
                break;
            case "stahlbeton":
                // Schalungsstoesse alle 1 m.
                if (b.IstSenkrecht)
                    for (float y = r.End.Y - m; y > r.Position.Y; y -= m)
                        DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), dunkel, -1);
                else
                    for (float x = r.Position.X + m; x < r.End.X; x += m)
                        DrawLine(new Vector2(x, r.Position.Y), new Vector2(x, r.End.Y), dunkel, -1);
                break;
        }
    }
}
