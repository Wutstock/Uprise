using Godot;
using Uprise.Core;
using Uprise.Core.Versorgung;

namespace Uprise.Darstellung;

/// <summary>
/// Leitungen und Zwischendecken zeichnen (Bauplan 0.5, Teil B): Strom gelb, Wasser blau, Baustellen halb durchsichtig.
/// Mehrere Leitungen im selben Bauteil liegen leicht versetzt nebeneinander, damit man sie zaehlen kann.
/// Die eigene Versorgungsansicht mit Auslastungsfarben folgt in Teil E.
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color StromFarbe = new(0.95f, 0.78f, 0.25f);
    private static readonly Color WasserFarbe = new(0.30f, 0.60f, 0.95f);
    private static readonly Color ZwischendeckeFarbe = new(0.72f, 0.70f, 0.66f);

    /// <summary>Abstand nebeneinanderliegender Leitungen in Metern.</summary>
    private const float LeitungsAbstand = 0.07f;

    public Leitungsplan? Leitungen { get; set; }

    /// <summary>Leitung, die gerade gezogen wird (rot, wenn sie so nicht geht).</summary>
    public Leitung? LeitungVorschau { get; set; }

    public bool LeitungVorschauErlaubt { get; set; }

    /// <summary>Einrastpunkt des Leitungswerkzeugs.</summary>
    public Punkt? LeitungsFang { get; set; }

    public static Color Farbe(Medium m) => m == Medium.Strom ? StromFarbe : WasserFarbe;

    private void ZeichneZwischendecken()
    {
        if (Raeume is null) return;
        int hoehe = Raeume.Katalog.RaumhoeheM;
        foreach (var r in Raeume.Raeume.Where(r => r.Zwischendecke))
        {
            var a = Mass.ZuPixel(r.VonM, r.DeckeM(hoehe) - 0.25);
            var e = Mass.ZuPixel(r.BisM, r.DeckeM(hoehe) - 0.25);
            float d = 0.08f * Mass.PixelJeMeter;
            DrawRect(new Rect2(a.X, a.Y - d / 2, e.X - a.X, d), ZwischendeckeFarbe);
            DrawLine(new Vector2(a.X, a.Y + d / 2), new Vector2(e.X, e.Y + d / 2), ZwischendeckeFarbe.Darkened(0.4f), -1);
        }
    }

    private void ZeichneLeitungen()
    {
        if (Leitungen is null || Kamera is null) return;
        var liste = Leitungen.Alle;
        foreach (var l in liste)
        {
            int platz = liste.Count(x => x.Id < l.Id && x.IstSenkrecht == l.IstSenkrecht && Gemeinsam(x, l));
            ZeichneLeitung(l, platz, l.Fertig ? 1f : 0.45f, null);
        }
        if (LeitungVorschau is { } v)
            ZeichneLeitung(v, liste.Count(x => x.IstSenkrecht == v.IstSenkrecht && Gemeinsam(x, v)), 0.8f,
                LeitungVorschauErlaubt ? null : Haengend);
        if (LeitungsFang is { } f)
        {
            var p = Mass.ZuPixel(f);
            DrawCircle(p, 4 / Kamera.Faktor, new Color(1, 0.95f, 0.4f));
        }
    }

    /// <summary>Liegen zwei Leitungen auf derselben Linie und ueberschneiden sich?</summary>
    private static bool Gemeinsam(Leitung a, Leitung b) => a.IstSenkrecht
        ? a.Start.X == b.Start.X && a.Start.Y < b.Ende.Y && b.Start.Y < a.Ende.Y
        : a.Start.Y == b.Start.Y && a.Start.X < b.Ende.X && b.Start.X < a.Ende.X;

    private void ZeichneLeitung(Leitung l, int platz, float deckkraft, Color? farbe)
    {
        var a = Mass.ZuPixel(l.Start);
        var e = Mass.ZuPixel(l.Ende);
        float m = Mass.PixelJeMeter;
        Vector2 versatz;
        if (l.IstSenkrecht) versatz = new Vector2((-0.1f + platz * LeitungsAbstand) * m, 0);
        else if (l.Start.Y % Punkt.ViertelJeMeter == 0) versatz = new Vector2(0, (0.1f + platz * LeitungsAbstand) * m); // in der Decke (haengt nach unten)
        else versatz = new Vector2(0, (-0.03f + platz * 0.03f) * m); // Zwischendecke
        var f = (farbe ?? Farbe(l.Medium)) with { A = deckkraft };
        float breite = Math.Max(2f, 0.05f * m);
        DrawLine(a + versatz, e + versatz, f.Darkened(0.5f), breite + 2 / (Kamera?.Faktor ?? 1));
        DrawLine(a + versatz, e + versatz, f, breite);
    }
}
