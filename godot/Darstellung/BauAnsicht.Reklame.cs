using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Reklame- und Neonschilder am Haus (Paket Fassade, Norman 25.12.2026, R38): Holzschild, Leuchtkasten und Neon-Dachschrift
/// mit dem Hausnamen (R38-2). Tagsüber und unbeleuchtet unter dem Nachtschleier; was Strom hat, leuchtet nachts darüber mit
/// weichem Schein. Alte Neonschrift flackert, einzelne Buchstaben fallen aus. Regeln im Kern (<see cref="Uprise.Core.Welt.Reklame"/>).
/// </summary>
public partial class BauAnsicht
{
    public Reklame? Reklame { get; set; }

    /// <summary>Name des Hauses für die Schilder.</summary>
    public Func<string>? Hausname { get; set; }

    /// <summary>Vorschau beim Bauen eines Schilds: Lage und ob es dort geht.</summary>
    public (Schildlage Lage, bool Erlaubt)? SchildVorschau { get; set; }

    private static readonly Color HolzHell = new("a8743c"), HolzDunkel = new("5a3a1c"), HolzSchrift = new("f4e2b8");
    private static readonly Color Kastenrahmen = new("4a4e58"), KastenFlaeche = new("e8e2d0"), KastenLicht = new("fff6d8"), KastenSchrift = new("2a2620");
    private static readonly Color Eisen = new("3a3e48");

    private static Color Neonfarbe(string farbe) => farbe switch
    {
        "blau" => new Color("4ab4ff"),
        "gruen" => new Color("5aff8a"),
        "pink" => new Color("ff5ab4"),
        _ => new Color("ff4a5a"),
    };

    private Rect2 Flaeche(Schildlage l)
    {
        var a = Mass.ZuPixel(l.VonM, l.ObenM);
        var b = Mass.ZuPixel(l.BisM, l.UntenM);
        return new Rect2(a, b - a);
    }

    /// <summary>Schrift, die in die Breite passt (Weltpixel), notfalls gekürzt.</summary>
    private (string Text, int Groesse) SchildSchrift(string text, float breite, float hoehe)
    {
        var schrift = ThemeDB.FallbackFont;
        for (int g = (int)Math.Min(24, hoehe * 0.7f); g >= 7; g--)
            if (schrift.GetStringSize(text, HorizontalAlignment.Left, -1, g).X <= breite) return (text, g);
        for (int n = text.Length - 1; n > 1; n--)
        {
            string kurz = text[..n].TrimEnd() + "…";
            if (schrift.GetStringSize(kurz, HorizontalAlignment.Left, -1, 7).X <= breite) return (kurz, 7);
        }
        return ("", 7);
    }

    /// <summary>Hausname mittig aufs Schild; ist er einzeilig zu klein, auf zwei Zeilen (am mittleren Leerzeichen).</summary>
    private void Schrift(Rect2 f, string text, Color farbe, float rand = 5)
    {
        var schrift = ThemeDB.FallbackFont;
        var (t, g) = SchildSchrift(text, f.Size.X - 2 * rand, f.Size.Y);
        int mitte = text.Length / 2, teil = -1;
        for (int d = 0; d <= mitte && teil < 0; d++)
            teil = mitte + d < text.Length && text[mitte + d] == ' ' ? mitte + d : mitte - d >= 0 && text[mitte - d] == ' ' ? mitte - d : -1;
        if (teil > 0)
        {
            var (a, ga) = SchildSchrift(text[..teil], f.Size.X - 2 * rand, f.Size.Y / 2);
            var (b, gb) = SchildSchrift(text[(teil + 1)..], f.Size.X - 2 * rand, f.Size.Y / 2);
            int g2 = Math.Min(ga, gb);
            if (g2 >= g + 1 && !a.EndsWith('…') && !b.EndsWith('…'))
            {
                Zeile(f, a, g2, f.Position.Y + f.Size.Y * 0.5f - g2 * 0.12f, farbe);
                Zeile(f, b, g2, f.Position.Y + f.Size.Y * 0.5f + g2 * 0.88f, farbe);
                return;
            }
        }
        Zeile(f, t, g, f.Position.Y + f.Size.Y / 2 + g * 0.36f, farbe);
    }

    private void Zeile(Rect2 f, string t, int g, float grundlinie, Color farbe)
    {
        var schrift = ThemeDB.FallbackFont;
        float breite = schrift.GetStringSize(t, HorizontalAlignment.Left, -1, g).X;
        DrawString(schrift, new Vector2(f.Position.X + (f.Size.X - breite) / 2, grundlinie), t, HorizontalAlignment.Left, -1, g, farbe);
    }

    /// <summary>Grundbild aller Schilder (vor dem Nachtschleier).</summary>
    private void ZeichneReklame()
    {
        if (Reklame is null || StatikAnsicht || VersorgungAnsicht) return;
        string name = Hausname?.Invoke() ?? "";
        foreach (var s in Reklame.Schilder)
        {
            if (Reklame.Lage(s) is not { } l) continue;
            var f = Flaeche(l);
            if (!_sicht.Grow(60).Intersects(f)) continue;
            switch (s.ArtId)
            {
                case "holzschild":
                    Ausleger(f, s.Seite, HolzDunkel);
                    DrawRect(f, HolzHell);
                    DrawRect(f, HolzDunkel, false, 2);
                    for (float y = f.Position.Y + 8; y < f.End.Y - 2; y += 8) DrawLine(new(f.Position.X + 2, y), new(f.End.X - 2, y), HolzDunkel with { A = 0.35f }, 1);
                    Schrift(f, name, HolzSchrift);
                    break;
                case "leuchtkasten":
                    Ausleger(f, s.Seite, Eisen);
                    DrawRect(f, Kastenrahmen);
                    DrawRect(f.Grow(-3), KastenFlaeche);
                    Schrift(f.Grow(-3), name, KastenSchrift);
                    break;
                default: // Neon-Dachschrift: Gestell auf dem Dach, Röhren unbeleuchtet blass
                    float fussY = f.End.Y + 0.3f * Mass.PixelJeMeter;
                    for (float x = f.Position.X + 10; x < f.End.X; x += (f.Size.X - 20) / 3)
                        DrawLine(new(x, f.End.Y), new(x, fussY), Eisen, 3);
                    DrawLine(new(f.Position.X + 4, f.End.Y), new(f.End.X - 4, f.End.Y), Eisen, 3);
                    DrawLine(new(f.Position.X, f.End.Y - 2), new(f.End.X, f.End.Y - 2), Eisen, 2); // Schiene, an der die Röhren hängen
                    Schrift(f, name, Neonfarbe(s.Farbe).Darkened(0.55f));
                    break;
            }
        }
    }

    /// <summary>Halter an der Wand: ein Arm aus der Wand und zwei Ketten.</summary>
    private void Ausleger(Rect2 f, Schildseite seite, Color farbe)
    {
        float armY = f.Position.Y - 6;
        DrawLine(new(f.Position.X, armY), new(f.End.X, armY), farbe, 3);
        DrawLine(new(f.Position.X + 6, armY), new(f.Position.X + 6, f.Position.Y), farbe, 1.5f);
        DrawLine(new(f.End.X - 6, armY), new(f.End.X - 6, f.Position.Y), farbe, 1.5f);
        float wand = seite == Schildseite.Links ? f.End.X : f.Position.X;
        DrawLine(new(wand, armY - 4), new(wand, armY + 10), farbe, 4);
    }

    /// <summary>Licht der Schilder mit Strom (nach dem Nachtschleier): Schein und helle Schrift.</summary>
    private void ZeichneReklameLicht()
    {
        if (Reklame is null || StatikAnsicht || VersorgungAnsicht) return;
        float dunkel = Gaeste is { Aktiv: true } g ? (float)g.Leben.Dunkelheit(g.Uhrzeit) : 0;
        string name = Hausname?.Invoke() ?? "";
        double sek = Time.GetTicksMsec() / 1000.0;
        foreach (var s in Reklame.Schilder)
        {
            if (!Reklame.Leuchtet(s) || Reklame.Lage(s) is not { } l) continue;
            var f = Flaeche(l);
            if (!_sicht.Grow(60).Intersects(f)) continue;
            bool flackert = Reklame.Flackert(s);
            if (flackert) _hatteRauchOderFunken = true; // laufend neu zeichnen
            int takt = (int)Math.Floor(sek * 5);
            if (flackert && Hash(s.Id, takt, 0) % 7 == 0) continue; // ganz kurz aus
            if (s.ArtId == "leuchtkasten")
            {
                if (dunkel > 0.05f)
                {
                    DrawRect(f.Grow(10), KastenLicht with { A = 0.10f * dunkel });
                    DrawRect(f.Grow(-3), KastenLicht with { A = 0.85f * dunkel });
                    Schrift(f.Grow(-3), name, KastenSchrift);
                }
                continue;
            }
            // Neon: tags kräftig, nachts mit Schein
            var farbe = Neonfarbe(s.Farbe);
            string text = flackert ? Ausfall(name, s.Id, takt) : name;
            if (dunkel > 0.05f)
            {
                DrawRect(f.Grow(14), farbe with { A = 0.05f * dunkel });
                DrawRect(f.Grow(6), farbe with { A = 0.10f * dunkel });
                var unten = Mass.ZuPixel(l.VonM, l.UntenM);
                DrawRect(new Rect2(f.Position.X - 10, unten.Y, f.Size.X + 20, 0.6f * Mass.PixelJeMeter), farbe with { A = 0.12f * dunkel }); // Schein aufs Dach
            }
            foreach (var d in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) })
                Schrift(new Rect2(f.Position + d * 1.5f, f.Size), text, farbe with { A = 0.35f + 0.3f * dunkel });
            Schrift(f, text, farbe.Lightened(0.45f));
        }
        if (SchildVorschau is { } v) DrawRect(Flaeche(v.Lage), v.Erlaubt ? new Color(0.4f, 1, 0.5f, 0.8f) : new Color(1, 0.35f, 0.35f, 0.8f), false, 2);
    }

    private static int Hash(int a, int b, int c) => Math.Abs(HashCode.Combine(a * 7919, b * 104729, c));

    /// <summary>Alte Neonschrift: einzelne Buchstaben fallen aus („PEN ION“).</summary>
    private static string Ausfall(string text, int id, int takt)
    {
        var zeichen = text.ToCharArray();
        for (int i = 0; i < zeichen.Length; i++)
            if (zeichen[i] != ' ' && Hash(id, i, takt / 3) % 4 == 0) zeichen[i] = ' ';
        return new string(zeichen);
    }
}
