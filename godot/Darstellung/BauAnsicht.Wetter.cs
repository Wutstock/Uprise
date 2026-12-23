using Godot;
using Uprise.Core.Wetter;

namespace Uprise.Darstellung;

/// <summary>
/// Wetter im Bild (Paket Wetter, Teil F): Himmel grauer bei Regen, dunkel bei Sturm, hell bei Schnee; Pixel-Regentropfen,
/// schräger Regen bei Sturm, langsame Schneeflocken. Die Tropfen hängen an der Spielfeldzeit, in der Pause stehen sie.
/// In Statik-, Versorgungs- und Zustandsansicht bleibt es klar, damit man alles erkennt.
/// </summary>
public partial class BauAnsicht
{
    /// <summary>Wetterlage jetzt (null: kein Wetter, z. B. im Sandkasten).</summary>
    public Func<Wetterlage>? WetterJetzt { get; set; }

    private static readonly Color Regenschleier = new(0.35f, 0.4f, 0.48f, 0.18f);
    private static readonly Color Sturmschleier = new(0.12f, 0.14f, 0.2f, 0.32f);
    private static readonly Color Schneeschleier = new(0.85f, 0.9f, 0.95f, 0.12f);
    private static readonly Color Tropfen = new(0.75f, 0.85f, 1f, 0.55f);
    private static readonly Color Flocke = new(1f, 1f, 1f, 0.85f);

    /// <summary>Schneehöhe in cm und die Dachmeter (oberstes waagerechtes Bauteil je Meter), Paket Wetter Teil F.</summary>
    public Func<(double Cm, IReadOnlyList<(int Meter, Uprise.Core.Bauteil Dach)> Dach)>? Schneedecke { get; set; }

    private static readonly Color Schneeweiss = new(0.95f, 0.97f, 1f);
    private static readonly Color Schneeschatten = new(0.78f, 0.84f, 0.92f);

    /// <summary>Weiße Schneeschicht auf jedem Dachmeter, so dick wie der Schnee (60 cm = 0,6 m); auch in der Statik-Ansicht sichtbar.</summary>
    private void ZeichneSchneeAufDaechern()
    {
        if (Schneedecke is null || Kamera is null) return;
        var (cm, dach) = Schneedecke();
        if (cm < 0.5) return;
        float dicke = Mathf.Max(2 / Kamera.Faktor, (float)(cm / 100) * Mass.PixelJeMeter);
        foreach (var (meter, teil) in dach)
        {
            var f = Flaeche(teil);
            float x0 = Mathf.Max(f.Position.X, meter * Mass.PixelJeMeter), x1 = Mathf.Min(f.End.X, (meter + 1) * Mass.PixelJeMeter);
            if (x1 <= x0) continue;
            DrawRect(new Rect2(x0, f.Position.Y - dicke, x1 - x0, dicke), Schneeweiss);
            DrawRect(new Rect2(x0, f.Position.Y - 1 / Kamera.Faktor, x1 - x0, 1 / Kamera.Faktor), Schneeschatten);
        }
    }

    /// <summary>Regnet oder schneit es gerade (dann zeichnet die Ansicht laufend neu)?</summary>
    internal bool Niederschlag => WetterJetzt?.Invoke() is Wetterlage.Regen or Wetterlage.Schnee or Wetterlage.Sturm;

    private void ZeichneWetter(Rect2 sicht)
    {
        if (WetterJetzt is null || Kamera is null || StatikAnsicht || VersorgungAnsicht || ZustandAnsicht) return;
        var lage = WetterJetzt();
        if (lage == Wetterlage.Sonne) return;
        // Nur über der Erde: Regen und Schnee hören an der Bodenlinie auf.
        float boden = Mass.ZuPixel(new Uprise.Core.Punkt(0, 0)).Y;
        if (sicht.Position.Y >= boden) return;
        sicht = new Rect2(sicht.Position, new Vector2(sicht.Size.X, Mathf.Min(sicht.Size.Y, boden - sicht.Position.Y)));
        DrawRect(sicht, lage switch { Wetterlage.Sturm => Sturmschleier, Wetterlage.Schnee => Schneeschleier, _ => Regenschleier });
        float k = Kamera.Faktor;
        float sek = (float)(_spielfeldMs / 1000);
        int anzahl = lage switch { Wetterlage.Sturm => 420, Wetterlage.Schnee => 180, _ => 240 };
        // Größe der Tropfen in Bildschirmpixeln, unabhängig vom Zoom.
        float breite = sicht.Size.X, hoehe = sicht.Size.Y;
        for (int i = 0; i < anzahl; i++)
        {
            float a = Hash(i, 1), b = Hash(i, 2), c = Hash(i, 3);
            if (lage == Wetterlage.Schnee)
            {
                float fall = (40 + 30 * c) / k; // Pixel je Sekunde, langsam
                float y = (b * hoehe + sek * fall) % hoehe;
                float x = (a * breite + Mathf.Sin(sek * (0.6f + c) + i) * 12 / k + breite) % breite;
                float g = (1.5f + 1.5f * c) / k;
                DrawRect(new Rect2(sicht.Position + new Vector2(x, y), new Vector2(g, g)), Flocke);
            }
            else
            {
                bool sturm = lage == Wetterlage.Sturm;
                float fall = (sturm ? 900 : 600) * (0.8f + 0.4f * c) / k;
                float schraeg = sturm ? 0.45f : 0.08f;
                float y = (b * hoehe + sek * fall) % hoehe;
                float x = (a * breite + y * schraeg) % breite;
                var start = sicht.Position + new Vector2(x, y);
                float laenge = (sturm ? 16 : 11) / k;
                DrawLine(start, start + new Vector2(laenge * schraeg, laenge), Tropfen, 1.2f / k);
            }
        }
    }

    /// <summary>Feste Pseudo-Zufallszahl 0–1 je Tropfen (gleiches Bild in jedem Durchlauf).</summary>
    private static float Hash(int i, int salz)
    {
        uint h = (uint)(i * 374761393 + salz * 668265263);
        h = (h ^ (h >> 13)) * 1274126177;
        return (h ^ (h >> 16)) % 10000 / 10000f;
    }
}
