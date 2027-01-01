using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Sonnen an freien Zimmerseiten beim Ziehen und die Lichterkette der Terrassen (Paket Bauformen, Norman R46/R47-1).</summary>
public partial class BauAnsicht
{
    private static readonly Color SonneHell = new("ffd23f");
    private static readonly Color SonneRand = new("b8730a");
    private static readonly Color Gluehbirne = new("ffe08a");

    /// <summary>Freie Seiten des gezogenen Zimmers: dort steht eine kleine Sonne.</summary>
    public (bool Links, bool Rechts) Sonnen { get; set; }

    private void ZeichneSonnen(Rect2 rahmen)
    {
        float s = 1 / Kamera!.Faktor;
        if (Sonnen.Links) ZeichneSonne(new Vector2(rahmen.Position.X - 20 * s, rahmen.Position.Y + 18 * s), s);
        if (Sonnen.Rechts) ZeichneSonne(new Vector2(rahmen.End.X + 20 * s, rahmen.Position.Y + 18 * s), s);
    }

    /// <summary>Sonne mit acht Strahlen, auf dem Bildschirm immer gleich groß.</summary>
    private void ZeichneSonne(Vector2 mitte, float s)
    {
        for (int i = 0; i < 8; i++)
        {
            var richtung = Vector2.Right.Rotated(i * Mathf.Pi / 4);
            DrawLine(mitte + richtung * 9 * s, mitte + richtung * 15 * s, SonneRand, 5 * s);
            DrawLine(mitte + richtung * 9 * s, mitte + richtung * 14 * s, SonneHell, 3 * s);
        }
        DrawCircle(mitte, 8.5f * s, SonneRand);
        DrawCircle(mitte, 7 * s, SonneHell);
    }

    /// <summary>Abends leuchten die Birnen der Terrassen über dem Nachtschleier. Ihre Plätze kommen aus derselben Formel wie im
    /// Bild (werkzeuge/grafik/raeume.py, lichterkette_punkte).</summary>
    private void ZeichneLichterketten()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null || StatikAnsicht || VersorgungAnsicht || ZustandAnsicht) return;
        if (!Gaeste.Leben.BetriebLeuchtet(Gaeste.Uhrzeit)) return;
        foreach (var r in Raeume.Raeume.Where(r => r.Benutzbar && Raeume.Katalog[r.ArtId].IstTerrasse))
        {
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, Raeume.Katalog.RaumhoeheM);
            if (!_sicht.Intersects(f)) continue;
            float hoch = f.Size.Y / Terrassenbild;
            for (int x = 8; x < (int)f.Size.X - 4; x += 12)
            {
                float t = x / f.Size.X;
                var birne = new Vector2(f.Position.X + x + 1, f.Position.Y + (15.5f + Mathf.Round(40 * t * (1 - t))) * hoch);
                DrawCircle(birne, 9, Gluehbirne with { A = 0.16f });
                DrawCircle(birne, 4.5f, Gluehbirne with { A = 0.3f });
                DrawRect(new Rect2(birne.X - 1, birne.Y - 1.5f, 2, 3), Gluehbirne);
            }
        }
    }

    /// <summary>Höhe des Raumbilds in Pixeln.</summary>
    private const float Terrassenbild = 80;
}
