using System.Text.Json;
using Godot;

namespace Uprise.Darstellung;

/// <summary>Ein Ausschnitt aus einem Bildbogen.</summary>
public readonly record struct Bildausschnitt(Texture2D Bild, Rect2 Bereich);

/// <summary>
/// Die gezeichnete Pixelgrafik (Stufe 0.4, Emre): liest das Verzeichnis <c>res://grafik/grafik.json</c>, das
/// <c>werkzeuge/grafik/grafik_zeichnen.py</c> erzeugt, und liefert die passenden Bildausschnitte. Entscheidet keine
/// Spielregel: Welche Zustandsstufe gezeigt wird, ist reine Darstellung (Schwellen stehen im Verzeichnis).
/// Fehlt die Grafik, liefert <see cref="Laden"/> null und die Ansicht zeichnet die alten Platzhalter.
/// </summary>
public sealed class Grafiksatz
{
    public const string Pfad = "res://grafik/";

    private readonly Verzeichnis _v;
    private readonly Dictionary<string, Texture2D> _bilder = new();

    private Grafiksatz(Verzeichnis v) => _v = v;

    public int PixelJeMeter => _v.PixelJeMeter;

    public static Grafiksatz? Laden(string verzeichnisDatei = Pfad + "grafik.json")
    {
        if (!Godot.FileAccess.FileExists(verzeichnisDatei)) return null;
        var v = JsonSerializer.Deserialize<Verzeichnis>(Godot.FileAccess.GetFileAsString(verzeichnisDatei),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return v is null ? null : new Grafiksatz(v);
    }

    /// <summary>Zustandsstufe fuer die Anzeige: kaputt, sonst die erste Stufe, deren Schwelle der Zustand erreicht.</summary>
    public int Stufe(double zustand, bool kaputt)
    {
        if (kaputt) return _v.Stufen.IndexOf("kaputt");
        foreach (string s in _v.Stufen)
            if (_v.StufenAbZustand.TryGetValue(s, out double ab) && zustand >= ab) return _v.Stufen.IndexOf(s);
        return _v.Stufen.Count - 1;
    }

    /// <summary>
    /// Bild fuer einen Raum: der vorgezeichnete Raum (hoechstens so breit wie vorgezeichnet) und, falls der Raum
    /// breiter ist, Wandstuecke fuer den Rest. Null, wenn die Raumart (noch) keine Grafik hat.
    /// </summary>
    public IReadOnlyList<Bildausschnitt>? Raum(string artId, int breiteM, int variante, int stufe)
    {
        if (!_v.Raeume.TryGetValue(artId, out var r) || r.SpaltenX.Count == 0) return null;
        int maxBreite = r.SpaltenX.Keys.Select(int.Parse).Max();
        int bildBreite = Math.Min(breiteM, maxBreite);
        if (!r.SpaltenX.TryGetValue(bildBreite.ToString(), out int x)) return null;
        var bild = Bild(r.Datei);
        float h = _v.RaumHoehePx, m = _v.PixelJeMeter;
        float y = (variante % (r.Varianten ?? _v.Varianten) * _v.Stufen.Count + stufe) * h;
        var teile = new List<Bildausschnitt> { new(bild, new Rect2(x, y, bildBreite * m, h)) };
        for (int i = bildBreite; i < breiteM; i++) teile.Add(new(bild, new Rect2(r.WandstueckX, y, m, h)));
        return teile;
    }

    /// <summary>Bild der Raumart, mit Heizkörper statt Holzofen, wenn es das gibt (Paket Heizarten, 26.12.2026).</summary>
    public string Raumbild(string artId, bool heizkoerper) =>
        heizkoerper && _v.Raeume.ContainsKey(artId + "_heizkoerper") ? artId + "_heizkoerper" : artId;

    public int Varianten => _v.Varianten;

    /// <summary>Einrichtungen einer Raumart (Gästezimmer seit R41-2: 4, sonst <see cref="Varianten"/>).</summary>
    public int VariantenVon(string artId) => _v.Raeume.TryGetValue(artId, out var r) ? r.Varianten ?? _v.Varianten : _v.Varianten;

    /// <summary>Lage des Betts im Zimmerbild (Pixel ab linker Raumkante, Breite, Kopf links?); null ohne Bett.</summary>
    public (int X, int Breite, bool KopfLinks)? Bett(string artId, int breiteM, int variante)
    {
        if (!_v.Raeume.TryGetValue(artId, out var r) || r.Betten is null) return null;
        if (!r.Betten.TryGetValue((variante % (r.Varianten ?? _v.Varianten)).ToString(), out var jeBreite) || jeBreite.Count == 0) return null;
        int b = Math.Min(breiteM, jeBreite.Keys.Select(int.Parse).Max());
        return jeBreite.TryGetValue(b.ToString(), out var w) && w.Length >= 3 ? (w[0], w[1], w[2] == 1) : null;
    }

    /// <summary>Abstand von der linken Zellkante bis zur Mitte zwischen den Fuessen einer Gastfigur (Pixel).</summary>
    public float GastFussX => _v.Gaeste?.FussX ?? 0;

    /// <summary>Laufbilder je Figur (Daumenkino, DR 1.5); 0 = nur Stehbilder.</summary>
    public int Laufbilder => _v.Gaeste?.Laufbilder ?? 0;

    /// <summary>
    /// Figur eines Gasts oder einer Kraft (Klasse = Gästeklasse oder Rolle), Füße an der Unterkante, Blick nach rechts.
    /// Bogen seit 11.12.2026 (Emre): je Person eine Zeile, Spalte 0 = Stehbild, danach die Laufbilder.
    /// </summary>
    /// <param name="laufbild">null = Stehbild, sonst Laufbild 0..Laufbilder-1.</param>
    /// <param name="haltung">Paket Figuren und Zimmer (R41-2): „sitzen“, „arbeit0“, „arbeit1“, „freuen“, „aergern“; null = stehen/laufen.</param>
    public Bildausschnitt? Gast(string klasseId, int nummer, int? laufbild = null, string? haltung = null)
    {
        var g = _v.Gaeste;
        if (g is null || !g.Zeilen.TryGetValue(klasseId, out int klasse)) return null;
        int zeile = klasse * g.JeKlasse + Math.Abs(nummer) % g.JeKlasse;
        int spalte = haltung is not null && g.Haltungen?.TryGetValue(haltung, out int h) == true ? h
            : laufbild is { } b && g.Laufbilder > 0 ? 1 + Math.Abs(b) % g.Laufbilder : 0;
        return new Bildausschnitt(Bild(g.Datei), new Rect2(spalte * g.ZelleB, zeile * g.ZelleH, g.ZelleB, g.ZelleH));
    }

    /// <summary>Kachel fuer ein Bauteil: Form ist „senkrecht“, „waagrecht“, „decke“ oder „fundament“.</summary>
    public Texture2D? Bauteil(string materialId, string form) =>
        _v.Bauteile.TryGetValue(materialId, out var formen) && formen.TryGetValue(form, out var datei) ? Bild(datei) : null;

    public Texture2D Geruest => Bild(_v.Geruest);
    public Texture2D Erde => Bild(_v.Erde);
    public Texture2D Gras => Bild(_v.Gras);
    public Texture2D Landschaft => Bild(_v.Landschaft);

    /// <summary>Bilder der Versorgung (Stufe 0.5): zwischendecke, hausanschluss, russ; null = (noch) nicht gezeichnet.</summary>
    public Texture2D? Versorgung(string name) =>
        _v.Versorgung is { } v && v.TryGetValue(name, out var datei) ? Bild(datei) : null;

    /// <summary>Bild eines Technik-Einbaus in dieser Stufe (Bauplan 0.8); fehlt die Stufe, das Bild der Stufe darunter.</summary>
    public Texture2D? Einbau(string artId, int stufe)
    {
        for (int s = stufe; s >= 1; s--)
            if (_v.Einbauten is { } e && e.TryGetValue($"{artId}_{s}", out var datei)) return Bild(datei);
        return null;
    }

    /// <summary>Bauarbeiter-Bogen (werkzeuge/grafik/arbeiter.py, Paket „Lebendige Baustelle und Klangwelt“): 4 Leute je Zeile,
    /// Spalte 0 Stehbild, 1–6 Laufbilder mit Brett, 7–10 Hämmern. Null, wenn die Datei fehlt.</summary>
    public Bildausschnitt? Arbeiter(int nummer, int spalte)
    {
        if (!ResourceLoader.Exists(Pfad + "arbeiter.png")) return null;
        var bild = Bild("arbeiter.png");
        int zeilen = Math.Max(1, bild.GetHeight() / ArbeiterH);
        return new Bildausschnitt(bild, new Rect2(Math.Clamp(spalte, 0, 10) * ArbeiterB, Math.Abs(nummer) % zeilen * ArbeiterH, ArbeiterB, ArbeiterH));
    }

    public const int ArbeiterB = 30, ArbeiterH = 60, ArbeiterFussX = 14, ArbeiterLaufbilder = 6;

    /// <summary>Größe eines Fundbilds in funde.png (Paket Welt und Untergrund, Teil H; werkzeuge/grafik/funde.py).</summary>
    public const int FundGroesse = 24;

    /// <summary>Bild des Funds an dieser Stelle der Fundliste (Reihenfolge wie funde.json); null = nicht gezeichnet.</summary>
    public Bildausschnitt? Fund(int index)
    {
        if (index < 0 || !ResourceLoader.Exists(Pfad + "funde.png")) return null;
        var bild = Bild("funde.png");
        if ((index + 1) * FundGroesse > bild.GetWidth()) return null;
        return new Bildausschnitt(bild, new Rect2(index * FundGroesse, 0, FundGroesse, FundGroesse));
    }

    private Texture2D Bild(string datei)
    {
        if (!_bilder.TryGetValue(datei, out var t))
            _bilder[datei] = t = GD.Load<Texture2D>(Pfad + datei);
        return t;
    }

    private sealed record Verzeichnis(
        int PixelJeMeter, int RaumHoehePx, int Varianten, List<string> Stufen, Dictionary<string, double> StufenAbZustand,
        Dictionary<string, Raumbogen> Raeume, Figurenbogen? Gaeste, Dictionary<string, Dictionary<string, string>> Bauteile,
        string Geruest, string Erde, string Gras, string Landschaft, Dictionary<string, string>? Versorgung = null,
        Dictionary<string, string>? Einbauten = null);

    private sealed record Raumbogen(string Datei, Dictionary<string, int> SpaltenX, int WandstueckX, int? Varianten = null,
        Dictionary<string, Dictionary<string, int[]>>? Betten = null);

    private sealed record Figurenbogen(string Datei, int ZelleB, int ZelleH, int FussX, int JeKlasse, Dictionary<string, int> Zeilen, int Laufbilder = 0,
        Dictionary<string, int>? Haltungen = null);
}
