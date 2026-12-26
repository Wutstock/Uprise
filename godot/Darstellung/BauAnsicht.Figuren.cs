using Godot;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Paket „Figuren und Zimmer“ (Norman 25.12.2026, R41-2 „Zufall, ohne Wahl“): schlafende Gäste (Zzz über dem Bett),
/// Gepäck in belegten und zerwühlte Betten in noch nicht geputzten Zimmern, Abschiedsgesten (freuen, ärgern) und der
/// Arbeitstakt des Personals. Was gilt, rechnet der Kern (<see cref="Lebenszeichen"/>); hier wird nur gezeichnet.
/// </summary>
public partial class BauAnsicht
{
    /// <summary>Sauberkeitsstufe eines Raums (zerwühltes Bett); null = nicht zeigen.</summary>
    public Func<Raum, Uprise.Core.Betrieb.Sauberkeitsstufe?>? SauberStufe { get; set; }

    /// <summary>Läuft gerade eine Forschung (Forscher arbeitet am Tisch)?</summary>
    public Func<bool>? ForschungLaeuft { get; set; }

    private readonly List<(int RaumId, string Klasse, int Gast, Geste Geste, double BisMs)> _gesten = new();
    private ulong _aufenthalteBild = ulong.MaxValue;
    private IReadOnlyList<Aufenthalt> _aufenthalte = Array.Empty<Aufenthalt>();

    /// <summary>Wo jeder Gast ist, einmal je Bild gerechnet (Personal und Gäste brauchen es beide).</summary>
    private IReadOnlyList<Aufenthalt> AufenthalteJetzt()
    {
        if (Gaeste is null || Raeume is null) return Array.Empty<Aufenthalt>();
        ulong bild = Engine.GetProcessFrames();
        if (bild != _aufenthalteBild)
        {
            _aufenthalte = Aufenthalte.Berechnen(Gaeste, Raeume);
            _aufenthalteBild = bild;
        }
        return _aufenthalte;
    }

    /// <summary>Ein Gast reist ab: kurz freuen oder ärgern, mitten im Zimmer (Annahme Z-2).</summary>
    public void GesteZeigen(int raumId, string klasse, int gastId, Geste geste)
    {
        if (geste == Geste.Keine || Gaeste is null) return;
        _gesten.Add((raumId, klasse, gastId, geste, _spielfeldMs + Gaeste.Leben.GesteSekunden * 1000));
        QueueRedraw();
    }

    /// <summary>Für die Eingabeprobe und Prüffotos.</summary>
    internal int GestenAnzahl => _gesten.Count;

    private void ZeichneGesten()
    {
        _gesten.RemoveAll(g => g.BisMs < _spielfeldMs);
        if (Raeume is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        foreach (var g in _gesten)
        {
            if (Raeume.Finde(g.RaumId) is not { } r || !ImBild(r)) continue;
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            var boden = new Vector2(f.GetCenter().X, f.End.Y);
            ZeichneGastBild(boden, g.Klasse, g.Gast, false, null, null, g.Geste == Geste.Freuen ? "freuen" : "aergern");
        }
    }

    /// <summary>Zzz über dem Kopfende des Betts; ohne Bettlage mitten im Zimmer.</summary>
    private void ZeichneSchlaf(Raum r, Rect2 f)
    {
        var bett = Grafik?.Bett(r.ArtId, r.BisM - r.VonM, r.Id % Grafik.VariantenVon(r.ArtId));
        float x = bett is { } b ? f.Position.X + b.X + (b.KopfLinks ? 10 : b.Breite - 10) : f.GetCenter().X;
        int phase = (int)(_spielfeldMs / 700) % 3;
        var farbe = new Color(0.85f, 0.9f, 1f, 0.9f);
        for (int i = 0; i <= phase; i++)
            Text(new Vector2(x + 7 * i, f.End.Y - 26 - 10 * i), i == 0 ? "z" : "Z", 13 + 3 * i, farbe);
    }

    /// <summary>Gepäck in belegten Zimmern, zerwühltes Bett in freien, noch nicht geputzten (R41-2).</summary>
    private void ZeichneZimmerspuren()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null || Grafik is null || StatikAnsicht || VersorgungAnsicht) return;
        int h = Raeume.Katalog.RaumhoeheM;
        var belegt = Gaeste.BelegteZimmer;
        foreach (var r in Raeume.Raeume.Where(r => r.Benutzbar && r.ArtId.StartsWith("zimmer_") && ImBild(r)))
        {
            if (Grafik.Bett(r.ArtId, r.BisM - r.VonM, r.Id % Grafik.VariantenVon(r.ArtId)) is not { } bett) continue;
            var stufe = SauberStufe?.Invoke(r) ?? Uprise.Core.Betrieb.Sauberkeitsstufe.Sauber;
            var spur = Lebenszeichen.Spur(belegt.Contains(r.Id), stufe);
            if (spur == Zimmerspur.Keine) continue;
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            float bx = f.Position.X + bett.X, fy = f.End.Y;
            if (spur == Zimmerspur.Gepaeck)
            {
                string? klasse = Gaeste.Gaeste.FirstOrDefault(g => g.ZimmerId == r.Id)?.KlasseId;
                float gx = bett.KopfLinks ? bx + bett.Breite + 1 : bx - 11; // am Fußende vor dem Bett
                Gepaeck(new Vector2(gx, fy), klasse);
            }
            else Zerwuehlt(bx, fy, bett.Breite, bett.KopfLinks);
        }
    }

    private void Gepaeck(Vector2 boden, string? klasse)
    {
        var kontur = new Color("2a1a10");
        if (klasse == "rucksack")
        {
            var gruen = new Color("3a6a3a");
            DrawRect(new Rect2(boden.X + 1, boden.Y - 12, 8, 12), kontur);
            DrawRect(new Rect2(boden.X + 2, boden.Y - 11, 6, 11), gruen);
            DrawRect(new Rect2(boden.X + 3, boden.Y - 6, 4, 3), gruen.Darkened(0.25f));
            return;
        }
        var farbe = klasse switch { "vip" => new Color("1a1a1e"), "premium" => new Color("a8703a"), "geschaeft" => new Color("3a3a42"), _ => new Color("8a3a2a") };
        DrawRect(new Rect2(boden.X, boden.Y - 9, 11, 9), klasse == "vip" ? new Color("d8b040") : kontur);
        DrawRect(new Rect2(boden.X + 1, boden.Y - 8, 9, 8), farbe);
        DrawRect(new Rect2(boden.X + 4, boden.Y - 11, 3, 2), new Color("8a8e92"));
    }

    private void Zerwuehlt(float bx, float fy, int breite, bool kopfLinks)
    {
        // Decke zurückgeschlagen und zerknittert, Kissen schief: helle Falten über der Matratze.
        var hell = new Color("e8e2d4");
        var schatten = new Color("a89e8c");
        float y = fy - 13;
        float von = bx + (kopfLinks ? 14 : 4), bis = bx + breite - (kopfLinks ? 4 : 14);
        // Knäuel aus ungleich hohen Pixelsäulen statt glatter Fläche, unten ein Schattenstrich.
        for (float x = von; x < bis; x += 2)
        {
            int h = 2 + (int)(((x - von) * 7) % 5) / 2;
            DrawRect(new Rect2(x, y - h, 2, h + 2), hell);
            if (((int)(x - von) / 2) % 3 == 1) DrawRect(new Rect2(x, y - h + 1, 1, h), schatten);
        }
        DrawRect(new Rect2(von, y + 2, bis - von, 1), schatten);
        float kx = kopfLinks ? bx + 2 : bx + breite - 12;
        DrawRect(new Rect2(kx, y - 5, 9, 4), hell);
        DrawRect(new Rect2(kx, y - 1, 9, 1), schatten);
    }

    /// <summary>Arbeitstakt am Tresen: drei von vier Sekunden arbeiten (zwei Bilder im Wechsel), dann kurz umschauen.</summary>
    private string? Arbeitsbild(int nummer)
    {
        const double TaktMs = 4000, BildMs = 350;
        double t = (_spielfeldMs + nummer * 997) % TaktMs;
        if (t >= 3000) return null;
        return (int)(t / BildMs) % 2 == 0 ? "arbeit0" : "arbeit1";
    }
}
