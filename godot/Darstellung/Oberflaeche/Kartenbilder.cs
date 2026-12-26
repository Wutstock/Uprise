using Godot;
using Uprise.Core.Umgebung;

namespace Uprise.Darstellung;

/// <summary>
/// Bilder der Umgebungskarte aus <c>grafik/karte.png</c> (werkzeuge/grafik/karte.py): setzt aus der Landschaft ein Kartenblatt
/// zusammen, Unbekanntes bleibt leeres Papier. Rechnet nichts, malt nur.
/// </summary>
internal static class Kartenbilder
{
    /// <summary>Seitenlänge eines Felds und eines Zeichens im Bild (Pixel).</summary>
    public const int Feld = 8, Zeichen = 20;

    private const int Papier = 4; // Spaltenpaar im Bild, nach Wiese, Wald, Berg, Wasser
    private static readonly string[] Namen = { "haus", "dorf", "stadt", "flughafen", "see", "berg", "ruine", "fahne" };
    private static readonly Color Strasse = new("8a6a48"), Strassenrand = new("5c4430");

    private static Texture2D? _bogen;
    private static Texture2D Bogen => _bogen ??= GD.Load<Texture2D>("res://grafik/karte.png");

    public static void ZeichenMalen(CanvasItem ziel, string name, Rect2 wo, Color? ton = null) =>
        ziel.DrawTextureRectRegion(Bogen, wo, new Rect2(System.Array.IndexOf(Namen, name) * Zeichen, Feld, Zeichen, Zeichen), ton);

    /// <summary>Das ganze Kartenblatt, Norden oben.</summary>
    public static Image Blatt(Landschaft land, Func<double, double, bool> bekannt)
    {
        var quelle = Bogen.GetImage();
        if (quelle.IsCompressed()) quelle.Decompress();
        quelle.Convert(Image.Format.Rgba8);
        int n = land.Felder;
        var bild = Image.CreateEmpty(n * Feld, n * Feld, false, Image.Format.Rgba8);
        var klar = new bool[n, n];
        for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
            {
                var (xKm, yKm) = land.Mitte(x, y);
                klar[x, y] = bekannt(xKm, yKm);
                int art = klar[x, y] ? (int)land.Gelaende(x, y) : Papier;
                int fassung = (x * 7 + y * 13 + x * y) % 2;
                bild.BlitRect(quelle, new Rect2I((art * 2 + fassung) * Feld, 0, Feld, Feld), Ecke(n, x, y));
            }
        for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
                if (klar[x, y] && land.Strasse(x, y)) StrasseMalen(bild, land, x, y);
        return bild;
    }

    private static Vector2I Ecke(int n, int x, int y) => new(x * Feld, (n - 1 - y) * Feld);

    /// <summary>Ein Straßenfeld: Mitte und je ein Arm zu den Nachbarfeldern mit Straße.</summary>
    private static void StrasseMalen(Image bild, Landschaft land, int x, int y)
    {
        var e = Ecke(land.Felder, x, y);
        bool Da(int a, int b) => a < 0 || b < 0 || a >= land.Felder || b >= land.Felder ? a != x : land.Strasse(a, b);
        bool west = Da(x - 1, y), ost = Da(x + 1, y), nord = Da(x, y + 1), sued = Da(x, y - 1);
        foreach (var (farbe, rand) in new[] { (Strassenrand, 1), (Strasse, 0) })
        {
            void Fuellen(int a, int b, int breite, int hoehe) => bild.FillRect(new Rect2I(e.X + a, e.Y + b, breite, hoehe), farbe);
            int von = 3 - rand, dick = 2 + 2 * rand;
            Fuellen(von, von, dick, dick);
            if (west) Fuellen(0, von, 4, dick);
            if (ost) Fuellen(4, von, 4, dick);
            if (nord) Fuellen(von, 0, dick, 4);
            if (sued) Fuellen(von, 4, dick, 4);
        }
    }
}
