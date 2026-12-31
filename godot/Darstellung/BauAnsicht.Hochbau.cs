using Godot;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Paket Hochbau mit Stahl (R45-1): Streben des Windverbands und der Baukran neben dem Turm (Emre).</summary>
public partial class BauAnsicht
{
    /// <summary>Sichtbare Breite einer Strebe.</summary>
    public const float StrebeDickeMeter = 0.12f;

    private const float KranbreiteM = 1.2f, KranAbstandM = 1.5f, KranUeberDachM = 6, KranMindesthoeheM = 15, GegenauslegerM = 5;
    private static readonly Color KranGelb = new("e8b030");
    private static readonly Color KranDunkel = new("8a6418");
    private static readonly Color Betonklotz = new("8f8f88");

    /// <summary>Der Baukran des Motels; gezeichnet, solange er steht.</summary>
    public Baukran? Kran { get; set; }

    /// <summary>Zwei gekreuzte Streben mit Kontur und Knotenblech in der Mitte.</summary>
    private void ZeichneStreben(Bauteil b, Color farbe)
    {
        var f = Flaeche(b);
        float dicke = Math.Max(StrebeDickeMeter * Mass.PixelJeMeter, 1.5f / Kamera!.Faktor);
        var kontur = Kontur with { A = farbe.A };
        var streben = new[] { (f.Position, f.End), (new Vector2(f.Position.X, f.End.Y), new Vector2(f.End.X, f.Position.Y)) };
        foreach (var (von, bis) in streben) DrawLine(von, bis, kontur, dicke + 2 / Kamera.Faktor);
        foreach (var (von, bis) in streben) DrawLine(von, bis, farbe, dicke);
        var blech = Vector2.One * dicke * 1.6f;
        DrawRect(new Rect2(f.GetCenter() - blech / 2, blech), farbe.Darkened(0.2f));
    }

    /// <summary>Turmdrehkran links neben dem Haus (rechts, wenn links kein Platz ist); er wächst mit dem Turm.</summary>
    private void ZeichneKran()
    {
        if (Kran is not { Steht: true } || Bauwerk is null) return;
        var teile = Bauwerk.Bauteile;
        double von = teile.Select(b => b.Start.XMeter).DefaultIfEmpty(10).Min(), bis = teile.Select(b => b.Ende.XMeter).DefaultIfEmpty(16).Max();
        bool links = von >= KranbreiteM + KranAbstandM;
        float seite = links ? 1 : -1; // Richtung des Auslegers: zum Haus
        float x = (float)(links ? von - KranAbstandM - KranbreiteM / 2 : bis + KranAbstandM + KranbreiteM / 2);
        float hoehe = Math.Max(KranMindesthoeheM, (float)Bauwerk.HoeheMeter + KranUeberDachM);
        float ausleger = (float)(bis - von) + KranAbstandM + KranbreiteM;

        Gitter(new Vector2(x, 0), new Vector2(x, hoehe), KranbreiteM);                                  // Mast
        Gitter(new Vector2(x - seite * GegenauslegerM, hoehe), new Vector2(x + seite * ausleger, hoehe), 0.8f);
        Vector2 P(float mx, float my) => Mass.ZuPixel(mx, my);
        float strich = Math.Max(3, 1.2f / Kamera!.Faktor);
        var spitze = P(x, hoehe + 4);
        DrawLine(P(x - 0.4f, hoehe), spitze, KranGelb, strich);
        DrawLine(P(x + 0.4f, hoehe), spitze, KranGelb, strich);
        DrawLine(spitze, P(x + seite * ausleger * 0.7f, hoehe + 0.4f), KranDunkel, strich / 2);          // Abspannseile
        DrawLine(spitze, P(x - seite * (GegenauslegerM - 1), hoehe + 0.4f), KranDunkel, strich / 2);
        float m = Mass.PixelJeMeter;
        DrawRect(new Rect2(P(x - seite * (GegenauslegerM - 1) - 0.8f, hoehe), new Vector2(1.6f, 1.6f) * m), Betonklotz);
        DrawRect(new Rect2(P(x - 0.7f, hoehe - 0.4f), new Vector2(1.4f, 1.5f) * m), KranGelb);            // Kabine
        DrawRect(new Rect2(P(x - 0.4f, hoehe - 0.7f), new Vector2(0.8f, 0.7f) * m), new Color("9cd0f0"));
        DrawRect(new Rect2(P(x - 1.2f, 0.5f), new Vector2(2.4f, 0.5f) * m), Betonklotz);                  // Fuß
        float haken = x + seite * ausleger * 0.55f;
        DrawLine(P(haken, hoehe - 0.4f), P(haken, hoehe - 3), KranDunkel, Math.Max(strich / 2, 1 / Kamera.Faktor));
        DrawRect(new Rect2(P(haken - 0.4f, hoehe - 3), new Vector2(0.8f, 0.6f) * m), KranDunkel);
    }

    /// <summary>Gitterträger zwischen zwei Punkten (Meter), waagerecht oder senkrecht: zwei Gurte und Zickzack dazwischen.</summary>
    private void Gitter(Vector2 von, Vector2 bis, float breiteM)
    {
        float laenge = von.DistanceTo(bis);
        var richtung = (bis - von) / laenge;
        var quer = new Vector2(-richtung.Y, richtung.X) * breiteM / 2;
        float strich = Math.Max(3, 1.2f / Kamera!.Faktor);
        Vector2 P(float weg, float s) => Mass.ZuPixel(von.X + richtung.X * weg + quer.X * s, von.Y + richtung.Y * weg + quer.Y * s);
        float schritt = breiteM;
        float seite = -1;
        for (float w = 0; w < laenge; w += schritt, seite = -seite)
            DrawLine(P(w, seite), P(Math.Min(w + schritt, laenge), -seite), KranDunkel, strich / 2);
        DrawLine(P(0, -1), P(laenge, -1), KranGelb, strich);
        DrawLine(P(0, 1), P(laenge, 1), KranGelb, strich);
    }
}
