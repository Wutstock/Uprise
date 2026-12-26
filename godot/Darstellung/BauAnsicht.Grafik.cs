using Godot;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Pixelgrafik statt Platzhalter (Stufe 0.4, Emre): Raeume, Gaeste, Bauteile, Geruest, Erde und Landschaft aus dem
/// <see cref="Grafiksatz"/>. Jede Methode gibt false zurueck, wenn es keine passende Grafik gibt; dann zeichnet die
/// Ansicht wie bisher. Kacheln liegen weltfest (an vollen Kachelgroessen ausgerichtet), damit nichts beim Verschieben
/// der Kamera „schwimmt“.
/// </summary>
public partial class BauAnsicht
{
    /// <summary>Gezeichnete Grafik; null = Platzhalter wie bis Teil H.</summary>
    public Grafiksatz? Grafik { get; set; }

    public override void _Ready() => TextureRepeat = TextureRepeatEnum.Enabled;

    private bool ZeichneUmgebungGrafik(Rect2 sicht)
    {
        if (Grafik is null) return false;
        float links = sicht.Position.X, rechts = sicht.End.X;
        if (sicht.End.Y > 0) Gekachelt(Grafik.Erde, links, rechts, 0, sicht.End.Y);
        var land = Grafik.Landschaft;
        float lh = land.GetHeight();
        if (sicht.Position.Y < 0 && sicht.End.Y > -lh) Gekachelt(land, links, rechts, -lh, lh);
        var gras = Grafik.Gras;
        // Halme stehen 2 px in die Erde hinein, damit keine Fuge zur Bodenlinie bleibt.
        Gekachelt(gras, links, rechts, -gras.GetHeight() + 2, gras.GetHeight());
        return true;
    }

    /// <summary>Kachel ueber die ganze Breite, links auf ein Vielfaches der Kachelbreite ausgerichtet.</summary>
    private void Gekachelt(Texture2D kachel, float links, float rechts, float oben, float hoehe)
    {
        float b = kachel.GetWidth();
        float x0 = MathF.Floor(links / b) * b;
        DrawTextureRect(kachel, new Rect2(x0, oben, rechts - x0, hoehe), true);
    }

    private bool ZeichneBauteilKachel(Bauteil b, Rect2 r, float deckkraft, bool verwittert)
    {
        if (Grafik is null) return false;
        string form = b.IstFundament ? "fundament" : b.Art == BauteilArt.Decke ? "decke"
            : b.Art == BauteilArt.Installationswand ? "installationswand" : b.IstSenkrecht ? "senkrecht" : "waagrecht";
        var kachel = Grafik.Bauteil(b.MaterialId, form);
        if (kachel is null) return false;
        float hell = verwittert ? VerwittertHelligkeit : 1f;
        DrawTextureRect(kachel, r, true, new Color(hell, hell, hell, deckkraft));
        return true;
    }

    /// <summary>Bauteile unter 40 % Zustand werden dunkler gezeigt (wie bisher, bis Moos-Grafik je Bauteil kommt, OF-041).</summary>
    private const float VerwittertHelligkeit = 0.65f;

    /// <summary>Raumbild passend zu Art, Breite, Einrichtung (nach Raum-Nummer) und Zustand.</summary>
    private bool ZeichneRaumBild(Raum r, Rect2 f)
    {
        if (Grafik is null) return false;
        var teile = Grafik.Raum(Grafik.Raumbild(r.ArtId, r.Heizkoerper != Heizkoerper.Keiner), r.BisM - r.VonM, r.Id % Grafik.VariantenVon(r.ArtId), Grafik.Stufe(r.Zustand, r.Kaputt));
        if (teile is null) return false;
        float x = f.Position.X;
        foreach (var t in teile)
        {
            DrawTextureRectRegion(t.Bild, new Rect2(x, f.Position.Y, t.Bereich.Size.X, f.Size.Y), t.Bereich);
            x += t.Bereich.Size.X;
        }
        return true;
    }

    /// <summary>Rohbau mit Baugeruest statt Bauzaun-Streifen. Das Gerüst wächst von unten mit dem Fortschritt (Paket
    /// „Lebendige Baustelle“, Norman 25.12.2026); <paramref name="anteil"/> 0–1 der Raumhöhe.</summary>
    private bool ZeichneBaustelleGrafik(Rect2 f, float anteil = 1f)
    {
        if (Grafik is null) return false;
        DrawRect(f, Rohbau);
        float h = f.Size.Y * Mathf.Clamp(anteil, 0, 1);
        DrawTextureRect(Grafik.Geruest, new Rect2(f.Position.X, f.End.Y - h, f.Size.X, h), true);
        return true;
    }

    private static readonly Color Rohbau = new("2b2420");

    /// <summary>Gastfigur, Fuesse mittig auf <paramref name="boden"/>; gespiegelt schaut sie nach links.</summary>
    private bool ZeichneGastBild(Vector2 boden, string klasseId, int nummer, bool gespiegelt, Color? toenung = null, int? laufbild = null,
        string? haltung = null)
    {
        if (Grafik?.Gast(klasseId, nummer, laufbild, haltung) is not { } g) return false;
        var z = g.Bereich.Size;
        var ziel = new Rect2(boden.X - Grafik.GastFussX, boden.Y - z.Y, z.X, z.Y);
        if (gespiegelt) DrawSetTransformMatrix(new Transform2D(0, new Vector2(-1, 1), 0, new Vector2(2 * boden.X, 0)));
        DrawTextureRectRegion(g.Bild, ziel, g.Bereich, toenung ?? Colors.White);
        if (gespiegelt) DrawSetTransformMatrix(Transform2D.Identity);
        return true;
    }
}
