using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Stufe 0.6 im Bild (Emre): Schmutzflecken in schmutzigen Räumen, Müllsäcke in der Sammelstelle (und stinkend daneben,
/// wenn sie voll ist) und der Müllwagen am Morgen der Abfuhr. Alles aus Kern-Werten, keine eigene Spiellogik.
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color Fleck = new("5a4428");
    private static readonly Color FleckDunkel = new("3a2a18");
    private static readonly Color Sack = new("2e3a2a");
    private static readonly Color SackLicht = new("4a5a44");
    private static readonly Color Gestank = new(0.55f, 0.75f, 0.3f, 0.8f);

    /// <summary>Sauberkeit eines Raums (0–1); null = kein Schmutz im Bild.</summary>
    public Func<Raum, double?>? Sauberkeit { get; set; }

    /// <summary>Müllsäcke je Sammelstelle (drin, daneben).</summary>
    public Func<IReadOnlyDictionary<int, (int Drin, int Daneben)>>? Saecke { get; set; }

    /// <summary>Wo die Reinigungskraft gerade putzt (null = niemand zu sehen).</summary>
    public Func<Raum?>? Putzraum { get; set; }

    /// <summary>Steht gerade der Müllwagen am Haus?</summary>
    public Func<bool>? Muellwagen { get; set; }

    private void ZeichneBetrieb()
    {
        if (Raeume is null || Kamera is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        var saecke = Saecke?.Invoke();
        foreach (var r in Raeume.Raeume.Where(r => r.Benutzbar && ImBild(r)))
        {
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            if (Sauberkeit?.Invoke(r) is double s && s < 0.6) ZeichneSchmutz(f, r.Id, s < 0.3 ? 10 : 5);
            if (saecke is not null && saecke.TryGetValue(r.Id, out var n) && n.Drin + n.Daneben > 0) ZeichneSaecke(f, n.Drin, n.Daneben);
        }
        if (Muellwagen?.Invoke() == true && Raeume.Raeume.Any()) ZeichneMuellwagen(Raeume.Raeume.Min(r => r.VonM));
    }

    /// <summary>Flecken an Wand und Boden, immer an denselben Stellen je Raum (gleicher Raum = gleiche Flecken).</summary>
    private void ZeichneSchmutz(Rect2 f, int raumId, int anzahl)
    {
        float m = Mass.PixelJeMeter;
        // Grauschleier über dem ganzen Raum: je schmutziger, desto trüber.
        DrawRect(f, FleckDunkel with { A = anzahl > 5 ? 0.22f : 0.12f });
        for (int i = 0; i < anzahl; i++)
        {
            uint z = (uint)(raumId * 7919 + i * 104729) * 2654435761u;
            float x = f.Position.X + f.Size.X * (0.08f + 0.84f * (z % 1000) / 1000f);
            bool boden = (z >> 10) % 3 != 0;
            float y = boden ? f.End.Y - 0.08f * m : f.Position.Y + f.Size.Y * (0.35f + 0.45f * ((z >> 12) % 100) / 100f);
            float b = (0.3f + 0.35f * ((z >> 20) % 10) / 10f) * m;
            float hoehe = boden ? 0.12f * m : b * 0.7f;
            DrawRect(new Rect2(x - b / 2, y - hoehe, b, hoehe), Fleck with { A = 0.85f });
            DrawRect(new Rect2(x - b / 4, y - hoehe * 0.7f, b / 2, hoehe * 0.5f), FleckDunkel with { A = 0.9f });
        }
    }

    /// <summary>Säcke am Boden, nebeneinander und bis zu drei übereinander; Überlauf steht rechts neben dem Raum und stinkt.</summary>
    private void ZeichneSaecke(Rect2 f, int drin, int daneben)
    {
        float m = Mass.PixelJeMeter, b = 0.42f * m, hs = 0.42f * m;
        int spalten = Math.Max(1, (int)((f.Size.X - 0.2f * m) / b));
        for (int i = 0; i < Math.Min(drin, spalten * 3); i++)
            EinSack(new Vector2(f.Position.X + 0.1f * m + (i % spalten) * b + b / 2 + (i / spalten) * b * 0.25f, f.End.Y - (i / spalten) * hs * 0.8f), b, hs);
        for (int i = 0; i < Math.Min(daneben, 6); i++)
            EinSack(new Vector2(f.End.X + 0.1f * m + (i % 3) * b + b / 2, f.End.Y - (i / 3) * hs * 0.8f), b, hs);
        if (daneben > 0)
            for (int k = 0; k < 3; k++)
            {
                // Gestank: drei grüne Schlangenlinien über den Säcken
                float x0 = f.End.X + 0.2f * m + k * b;
                var punkte = Enumerable.Range(0, 6).Select(j => new Vector2(x0 + (j % 2 == 0 ? -2 : 2) / Kamera!.Faktor, f.End.Y - 1.1f * m - j * 0.12f * m)).ToArray();
                DrawPolyline(punkte, Gestank, 1.5f / Kamera!.Faktor);
            }
    }

    private void EinSack(Vector2 boden, float b, float h)
    {
        var koerper = new Rect2(boden.X - b / 2, boden.Y - h * 0.8f, b * 0.95f, h * 0.8f);
        DrawRect(koerper, Sack);
        DrawRect(new Rect2(koerper.Position.X + b * 0.12f, koerper.Position.Y + h * 0.1f, b * 0.2f, h * 0.4f), SackLicht);
        DrawRect(new Rect2(boden.X - b * 0.12f, boden.Y - h, b * 0.22f, h * 0.22f), Sack); // Knoten
        DrawRect(koerper, Kontur, false, 1 / Kamera!.Faktor);
    }

    /// <summary>Müllwagen auf der Straße links neben dem Haus (grün, Führerhaus links, zwei Räder).</summary>
    private void ZeichneMuellwagen(int linksM)
    {
        float m = Mass.PixelJeMeter;
        var boden = Mass.ZuPixel(linksM - 0.5, 0);
        var aufbau = new Rect2(boden.X - 4.2f * m, boden.Y - 2.6f * m, 3f * m, 2.1f * m);
        var kabine = new Rect2(boden.X - 5.4f * m, boden.Y - 2.0f * m, 1.3f * m, 1.5f * m);
        DrawRect(aufbau, new Color("4a8a3a"));
        DrawRect(new Rect2(aufbau.Position.X, aufbau.Position.Y + 0.9f * m, aufbau.Size.X, 0.15f * m), new Color("e0c040"));
        DrawRect(kabine, new Color("e8e4d8"));
        DrawRect(new Rect2(kabine.Position.X + 0.15f * m, kabine.Position.Y + 0.15f * m, 0.8f * m, 0.6f * m), new Color("8ab8d8"));
        DrawRect(aufbau, Kontur, false, 1 / Kamera!.Faktor);
        DrawRect(kabine, Kontur, false, 1 / Kamera.Faktor);
        foreach (float x in new[] { kabine.Position.X + 0.6f * m, aufbau.End.X - 0.7f * m })
        {
            DrawCircle(new Vector2(x, boden.Y - 0.35f * m), 0.35f * m, new Color("1e1e22"));
            DrawCircle(new Vector2(x, boden.Y - 0.35f * m), 0.14f * m, new Color("8a8a8a"));
        }
    }
}
