using Godot;
using Uprise.Core.Belegschaft;

namespace Uprise.Darstellung;

/// <summary>
/// Malt das kleine Pixelbild einer Person für die Personalakte (Norman 10.12.2026, T-77: „ein Bild im selben
/// Grafikstil“): 16 × 20 Pixel, dunkle Kontur, Kleidung in der Farbe der Aufgabe. Aussehen kommt aus dem Kern
/// (<see cref="Aussehen"/>), daher bleibt das Bild einer Person immer gleich. Bilder werden einmal gemalt und gemerkt.
/// </summary>
public static class Portraitmaler
{
    public const int Breite = 16, Hoehe = 20;

    private static readonly Color Kontur = new("1e1612");
    private static readonly Color[] Haut = { new("f1c9a5"), new("e0ac80"), new("c68a5a"), new("9c6338"), new("6e4226") };
    private static readonly Color[] Haar = { new("2b2018"), new("5a3a20"), new("a8742e"), new("d9c27a"), new("8a8a8a"), new("7a2e1e") };
    private static readonly Dictionary<string, (Color Kleidung, Color Hintergrund)> Rollen = new()
    {
        ["rezeption"] = (new("b8402a"), new("e8c88a")),
        ["hausmeister"] = (new("3a5a8a"), new("b8c4cc")),
        ["imbiss"] = (new("e8e8e0"), new("e8b07a")),
        ["forscher"] = (new("4a7a4a"), new("c8dcb0")),
    };
    private static readonly Dictionary<(int, string), ImageTexture> Gemerkt = new();

    public static ImageTexture Bild(Mitarbeiter m)
    {
        if (Gemerkt.TryGetValue((m.Aussehen, m.Rolle), out var t)) return t;
        t = ImageTexture.CreateFromImage(Malen(Aussehen.Aus(m.Aussehen), m.Rolle));
        Gemerkt[(m.Aussehen, m.Rolle)] = t;
        return t;
    }

    private static Image Malen(Aussehen a, string rolle)
    {
        var (kleidung, hintergrund) = Rollen.GetValueOrDefault(rolle, (new Color("7a7a7a"), new Color("c8c8c8")));
        var bild = Image.CreateEmpty(Breite, Hoehe, false, Image.Format.Rgba8);
        bild.Fill(hintergrund);
        var haut = Haut[a.Haut % Haut.Length];
        var haar = Haar[a.Haarfarbe % Haar.Length];

        // Schultern und Oberkörper
        Rechteck(bild, 2, 15, 13, 19, kleidung);
        Rahmen(bild, 2, 15, 13, 19);
        if (rolle == "imbiss") Rechteck(bild, 6, 16, 9, 19, new Color("c8c8c0")); // Schürze
        if (rolle == "hausmeister") { bild.SetPixel(5, 16, new Color("d8b040")); bild.SetPixel(10, 16, new Color("d8b040")); } // Knöpfe
        // Hals
        Rechteck(bild, 6, 13, 9, 15, haut.Darkened(0.12f));
        // Kopf (abgerundet)
        Rechteck(bild, 4, 5, 11, 12, haut);
        Rechteck(bild, 5, 4, 10, 13, haut);
        foreach (var (x, y) in new[] { (4, 4), (11, 4), (4, 13), (11, 13) }) bild.SetPixel(x, y, hintergrund);
        for (int x = 5; x <= 10; x++) { bild.SetPixel(x, 3, Kontur); bild.SetPixel(x, 14, Kontur); }
        for (int y = 5; y <= 12; y++) { bild.SetPixel(3, y, Kontur); bild.SetPixel(12, y, Kontur); }
        foreach (var (x, y) in new[] { (4, 4), (11, 4), (4, 13), (11, 13) }) bild.SetPixel(x, y, Kontur);
        // Gesicht
        bild.SetPixel(6, 8, Kontur);
        bild.SetPixel(9, 8, Kontur);
        bild.SetPixel(7, 11, haut.Darkened(0.35f));
        bild.SetPixel(8, 11, haut.Darkened(0.35f));
        if (a.Brille)
        {
            var glas = new Color("2a2a3a");
            foreach (int x in new[] { 5, 7, 8, 10 }) bild.SetPixel(x, 8, glas);
            bild.SetPixel(6, 7, glas); bild.SetPixel(9, 7, glas); bild.SetPixel(6, 9, glas); bild.SetPixel(9, 9, glas);
        }
        // Haare
        switch (a.Frisur % Aussehen.Frisuren)
        {
            case 0: // kurz
                Rechteck(bild, 4, 3, 11, 5, haar);
                break;
            case 1: // lang
                Rechteck(bild, 4, 3, 11, 5, haar);
                Rechteck(bild, 3, 5, 3, 13, haar);
                Rechteck(bild, 12, 5, 12, 13, haar);
                break;
            case 2: // Dutt
                Rechteck(bild, 4, 3, 11, 5, haar);
                Rechteck(bild, 6, 1, 9, 2, haar);
                break;
            default: // Seiten, oben licht
                Rechteck(bild, 3, 6, 4, 9, haar);
                Rechteck(bild, 11, 6, 12, 9, haar);
                break;
        }
        return bild;
    }

    private static void Rechteck(Image bild, int x0, int y0, int x1, int y1, Color farbe)
    {
        for (int x = Math.Max(0, x0); x <= Math.Min(Breite - 1, x1); x++)
            for (int y = Math.Max(0, y0); y <= Math.Min(Hoehe - 1, y1); y++)
                bild.SetPixel(x, y, farbe);
    }

    private static void Rahmen(Image bild, int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++) bild.SetPixel(x, y0, Kontur);
        for (int y = y0; y <= y1; y++) { bild.SetPixel(x0, y, Kontur); bild.SetPixel(x1, y, Kontur); }
    }
}
