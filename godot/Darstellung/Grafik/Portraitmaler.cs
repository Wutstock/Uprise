using Godot;
using Uprise.Core.Belegschaft;

namespace Uprise.Darstellung;

/// <summary>
/// Malt das Pixelbild einer Person für die Personalakte (Norman 10.12.2026, T-77: „ein Bild im selben Grafikstil“).
/// Seit 11.12.2026 (Emre, Gesichter verbessert) 32 × 40 Pixel: Gesicht mit Licht- und Schattenseite, Augen mit Weiß
/// und Pupille, Brauen, Nase, Ohren, Mund (freundliche Kräfte lächeln), Haar mit Glanzlicht, Bart, ab 55 graues Haar
/// und Falten, Kleidung mit Merkmalen der Aufgabe. Erst wird die Figur gemalt, dann bekommt sie automatisch eine
/// dunkle Kontur (wie die Figuren im Spiel). Aussehen kommt aus dem Kern (<see cref="Aussehen"/>), Bilder werden gemerkt.
/// </summary>
public static class Portraitmaler
{
    public const int Breite = 32, Hoehe = 40;

    private static readonly Color Kontur = new("1e1612");
    private static readonly Color[] Haut = { new("f1c9a5"), new("e0ac80"), new("c68a5a"), new("9c6338"), new("6e4226") };
    private static readonly Color[] Haar = { new("2b2018"), new("5a3a20"), new("a8742e"), new("d9c27a"), new("8a8a8a"), new("7a2e1e") };
    private static readonly Color[] Augen = { new("3a2a1a"), new("2e5a8a"), new("3a6a3a") };
    private static readonly Color Grau = new("b8b4ae");
    private static readonly Dictionary<string, (Color Kleidung, Color Hintergrund)> Rollen = new()
    {
        ["rezeption"] = (new("a8382a"), new("e8c88a")),
        ["hausmeister"] = (new("3a5a8a"), new("b8c4cc")),
        ["imbiss"] = (new("ecebe4"), new("e8b07a")),
        ["forscher"] = (new("4a7a4a"), new("c8dcb0")),
        ["reinigung"] = (new("3f8f8a"), new("c4e0dc")), // Stufe 0.6: türkiser Kasack
    };
    private static readonly Dictionary<(int, string, bool, bool, bool), ImageTexture> Gemerkt = new();

    /// <param name="muede">Überlastet (Stufe 0.6): Augenringe, hängende Mundwinkel statt Lächeln.</param>
    public static ImageTexture Bild(Mitarbeiter m, bool muede = false)
    {
        bool alt = m.Alter >= Aussehen.GrauAb, freundlich = m.Eigenschaft == "freundlich";
        var schluessel = (m.Aussehen, m.Rolle, alt, freundlich, muede);
        if (Gemerkt.TryGetValue(schluessel, out var t)) return t;
        t = ImageTexture.CreateFromImage(Malen(Aussehen.Aus(m.Aussehen), m.Rolle, alt, freundlich, muede));
        Gemerkt[schluessel] = t;
        return t;
    }

    /// <summary>Das ganze Bild: Hintergrund mit hellerer Mitte, Figur mit Kontur, Rahmen.</summary>
    internal static Image Malen(Aussehen a, string rolle, bool alt, bool freundlich, bool muede = false)
    {
        if (rolle == "koch") rolle = "imbiss"; // Stufe 0.9: Küche im Restaurant trägt dieselbe Kochjacke
        var (kleidung, hintergrund) = Rollen.GetValueOrDefault(rolle, (new Color("7a7a7a"), new Color("c8c8c8")));
        var bild = Image.CreateEmpty(Breite, Hoehe, false, Image.Format.Rgba8);
        for (int x = 0; x < Breite; x++)
            for (int y = 0; y < Hoehe; y++)
            {
                float d = new Vector2((x - 15.5f) / 16, (y - 16) / 22f).Length();
                bild.SetPixel(x, y, hintergrund.Lightened(Math.Max(0, 0.18f - 0.18f * d)).Darkened(Math.Max(0, d - 0.8f) * 0.25f));
            }
        var figur = new Leinwand();
        Koerper(figur, rolle, kleidung, Haut[a.Haut % Haut.Length]);
        Kopf(figur, a, alt, freundlich, muede);
        Haube(figur, rolle);
        figur.Konturieren(Kontur);
        bild.BlendRect(figur.Bild, new Rect2I(0, 0, Breite, Hoehe), Vector2I.Zero);
        for (int x = 0; x < Breite; x++) { bild.SetPixel(x, 0, Kontur); bild.SetPixel(x, Hoehe - 1, Kontur); }
        for (int y = 0; y < Hoehe; y++) { bild.SetPixel(0, y, Kontur); bild.SetPixel(Breite - 1, y, Kontur); }
        return bild;
    }

    private static void Koerper(Leinwand l, string rolle, Color kleidung, Color haut)
    {
        // Hals mit Schatten unter dem Kinn
        l.Rechteck(13, 25, 18, 30, haut.Darkened(0.1f));
        l.Waagrecht(13, 18, 26, haut.Darkened(0.25f));
        // Schultern: oben abgerundet, rechte Seite im Schatten
        for (int y = 30; y < Hoehe; y++)
        {
            int rand = y == 30 ? 7 : y == 31 ? 4 : y == 32 ? 3 : 2;
            l.Waagrecht(1 + rand, Breite - 2 - rand, y, kleidung);
            l.Waagrecht(Breite - 6 - (y == 30 ? 4 : 0), Breite - 2 - rand, y, kleidung.Darkened(0.18f));
        }
        l.Waagrecht(10, 21, 30, kleidung.Lightened(0.15f));
        switch (rolle)
        {
            case "rezeption": // Blazer mit hellem Hemd im V-Ausschnitt und goldenem Namensschild
                for (int i = 0; i < 6; i++) l.Waagrecht(13 + i / 2, 18 - i / 2, 30 + i, new Color("f2efe6"));
                l.Senkrecht(15, 31, 36, kleidung.Darkened(0.35f)); l.Senkrecht(16, 31, 36, kleidung.Darkened(0.35f));
                l.Rechteck(20, 34, 23, 35, new Color("e0b040"));
                break;
            case "hausmeister": // Latzhose mit Trägern und Knöpfen über grauem Hemd
                l.Rechteck(4, 32, 27, 39, new Color("8a8e92"));
                l.Rechteck(9, 34, 22, 39, kleidung);
                l.Senkrecht(9, 31, 34, kleidung); l.Senkrecht(10, 31, 34, kleidung);
                l.Senkrecht(21, 31, 34, kleidung); l.Senkrecht(22, 31, 34, kleidung);
                l.Punkt(10, 35, new Color("e0b040")); l.Punkt(21, 35, new Color("e0b040"));
                l.Rechteck(14, 36, 17, 38, kleidung.Darkened(0.2f)); // Brusttasche
                break;
            case "imbiss": // Kochjacke mit Doppelknopfleiste und rotem Halstuch
                l.Waagrecht(12, 19, 30, new Color("c83a2e")); l.Waagrecht(13, 18, 31, new Color("c83a2e"));
                foreach (int y in new[] { 33, 36 }) { l.Punkt(12, y, new Color("8a8a84")); l.Punkt(19, y, new Color("8a8a84")); }
                break;
            case "forscher": // weißer Kittel über grünem Hemd, Stift in der Brusttasche
                l.Rechteck(3, 32, 11, 39, new Color("eeeeea")); l.Rechteck(20, 32, 28, 39, new Color("e0e0dc"));
                l.Waagrecht(4, 11, 31, new Color("eeeeea")); l.Waagrecht(20, 27, 31, new Color("e0e0dc"));
                l.Rechteck(22, 35, 25, 37, new Color("d4d4d0")); l.Senkrecht(23, 33, 35, new Color("3a5a9a"));
                break;
        }
    }

    private static void Kopf(Leinwand l, Aussehen a, bool alt, bool freundlich, bool muede)
    {
        var haut = Haut[a.Haut % Haut.Length];
        var haar = Haar[a.Haarfarbe % Haar.Length];
        if (alt) haar = haar.Lerp(Grau, 0.7f);
        var schatten = haut.Darkened(0.16f);
        // Ohren
        l.Rechteck(8, 16, 9, 21, schatten); l.Rechteck(22, 16, 23, 21, haut.Darkened(0.22f));
        l.Punkt(9, 18, haut.Darkened(0.32f)); l.Punkt(22, 18, haut.Darkened(0.38f));
        // Gesicht: oval, rechts Schatten, Stirn oben links heller
        l.Rechteck(10, 9, 21, 22, haut);
        l.Waagrecht(11, 20, 8, haut); l.Waagrecht(11, 20, 23, haut); l.Waagrecht(12, 19, 24, haut); l.Waagrecht(13, 18, 25, haut.Darkened(0.06f));
        l.Senkrecht(20, 10, 23, schatten); l.Senkrecht(21, 9, 22, schatten);
        l.Rechteck(11, 9, 13, 11, haut.Lightened(0.12f));
        // Brauen, Augen (Weiß + Pupille), Lidschatten
        var braue = (alt ? haar : Haar[a.Haarfarbe % Haar.Length]).Darkened(0.2f);
        l.Waagrecht(11, 14, 14, braue); l.Waagrecht(17, 20, 14, braue);
        l.Waagrecht(12, 14, 16, new Color("f4f2ee")); l.Waagrecht(17, 19, 16, new Color("e8e6e2"));
        l.Punkt(13, 16, Augen[a.Augen % Augen.Length]); l.Punkt(18, 16, Augen[a.Augen % Augen.Length]);
        l.Waagrecht(12, 14, 15, haut.Darkened(0.12f)); l.Waagrecht(17, 19, 15, haut.Darkened(0.18f));
        // Nase: Schattenkante rechts und Nasenloch
        l.Senkrecht(16, 17, 19, haut.Darkened(0.2f)); l.Punkt(15, 20, haut.Darkened(0.28f)); l.Punkt(16, 20, haut.Darkened(0.32f));
        // Mund: freundliche Kräfte lächeln (Eigenschaft „freundlich“)
        var mund = haut.Darkened(0.45f);
        if (muede)
        {
            // Überlastet: Augenringe, Lider halb zu, Mundwinkel hängen (Stufe 0.6, Teil E)
            l.Waagrecht(12, 14, 17, haut.Darkened(0.3f)); l.Waagrecht(17, 19, 17, haut.Darkened(0.34f));
            l.Waagrecht(12, 14, 15, haut.Darkened(0.25f)); l.Waagrecht(17, 19, 15, haut.Darkened(0.3f));
            l.Waagrecht(14, 17, 22, mund); l.Punkt(13, 23, mund); l.Punkt(18, 23, mund);
        }
        else if (freundlich) { l.Waagrecht(14, 17, 22, mund); l.Punkt(13, 21, mund); l.Punkt(18, 21, mund); l.Waagrecht(14, 17, 23, haut.Darkened(0.08f)); }
        else l.Waagrecht(14, 17, 22, mund);
        if (alt) { l.Punkt(11, 18, schatten); l.Punkt(20, 18, haut.Darkened(0.28f)); l.Waagrecht(13, 15, 12, schatten); }
        if (a.Bart > 0)
        {
            var b = a.Bart == 1 ? haut.Lerp(haar, 0.45f) : haar;
            l.Waagrecht(13, 18, 21, b);
            if (a.Bart == 2) { l.Rechteck(11, 22, 20, 23, b); l.Waagrecht(12, 19, 24, b); l.Waagrecht(13, 18, 25, b); l.Waagrecht(14, 17, 22, haut.Darkened(0.45f)); }
            else { l.Waagrecht(11, 20, 23, b); l.Waagrecht(12, 19, 24, b); }
        }
        if (a.Brille)
        {
            // Dünnes Gestell, Gläser leicht getönt, Augen bleiben sichtbar.
            var gestell = new Color("3a3a48");
            foreach (int x0 in new[] { 11, 16 })
            {
                l.Waagrecht(x0, x0 + 4, 15, gestell);
                l.Punkt(x0, 16, gestell); l.Punkt(x0 + 4, 16, gestell);
                l.Waagrecht(x0 + 1, x0 + 3, 17, new Color(0.7f, 0.85f, 1f, 0.35f));
            }
            l.Punkt(10, 15, gestell); l.Punkt(21, 15, gestell);
        }
        Frisur(l, a.Frisur % Aussehen.Frisuren, haar);
    }

    private static void Frisur(Leinwand l, int frisur, Color haar)
    {
        var glanz = haar.Lightened(0.25f);
        var tief = haar.Darkened(0.25f);
        switch (frisur)
        {
            case 0: // kurz mit Seitenscheitel
                l.Waagrecht(11, 20, 5, haar); l.Rechteck(10, 6, 21, 9, haar); l.Waagrecht(10, 13, 10, haar);
                l.Senkrecht(10, 10, 13, haar); l.Senkrecht(21, 9, 12, tief);
                l.Waagrecht(12, 15, 6, glanz); l.Punkt(16, 7, tief);
                break;
            case 1: // lang, fällt über die Schultern
                l.Waagrecht(11, 20, 5, haar); l.Rechteck(9, 6, 22, 9, haar);
                l.Rechteck(7, 9, 9, 29, haar); l.Rechteck(22, 9, 24, 29, tief);
                l.Waagrecht(10, 12, 10, haar); l.Waagrecht(19, 21, 10, haar);
                l.Waagrecht(12, 16, 6, glanz); l.Senkrecht(8, 12, 24, glanz);
                break;
            case 2: // Dutt
                l.Rechteck(13, 2, 18, 4, haar); l.Waagrecht(14, 17, 2, glanz);
                l.Waagrecht(11, 20, 5, haar); l.Rechteck(10, 6, 21, 8, haar); l.Senkrecht(10, 9, 12, haar); l.Senkrecht(21, 9, 12, tief);
                l.Waagrecht(12, 16, 6, glanz);
                break;
            default: // oben licht, Haarkranz an den Seiten
                l.Rechteck(9, 11, 10, 16, haar); l.Rechteck(21, 11, 22, 16, tief);
                l.Waagrecht(12, 14, 9, Colors.White with { A = 0.35f }); // Glanz auf der Glatze
                break;
        }
    }

    /// <summary>Kopfbedeckung der Aufgabe: Imbiss trägt eine kleine Papiermütze.</summary>
    private static void Haube(Leinwand l, string rolle)
    {
        if (rolle != "imbiss") return;
        l.Rechteck(10, 3, 21, 7, new Color("f4f4f0"));
        l.Waagrecht(10, 21, 7, new Color("d8d8d2"));
        l.Waagrecht(11, 20, 2, new Color("f4f4f0"));
    }

    /// <summary>Durchsichtige Malfläche; <see cref="Konturieren"/> zieht um alles Gemalte eine 1-Pixel-Kontur.</summary>
    private sealed class Leinwand
    {
        public Image Bild { get; } = Image.CreateEmpty(Breite, Hoehe, false, Image.Format.Rgba8);

        public void Punkt(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= Breite || y >= Hoehe) return;
            Bild.SetPixel(x, y, c.A >= 1 ? c : Bild.GetPixel(x, y).Blend(c));
        }

        public void Rechteck(int x0, int y0, int x1, int y1, Color c)
        {
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) Punkt(x, y, c);
        }

        public void Waagrecht(int x0, int x1, int y, Color c) => Rechteck(x0, y, x1, y, c);

        public void Senkrecht(int x, int y0, int y1, Color c) => Rechteck(x, y0, x, y1, c);

        public void Konturieren(Color kontur)
        {
            var rand = new List<Vector2I>();
            for (int x = 0; x < Breite; x++)
                for (int y = 0; y < Hoehe; y++)
                {
                    if (Bild.GetPixel(x, y).A > 0) continue;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < Breite && ny < Hoehe && Bild.GetPixel(nx, ny).A > 0) { rand.Add(new(x, y)); break; }
                    }
                }
            foreach (var p in rand) Bild.SetPixel(p.X, p.Y, kontur);
        }
    }
}
