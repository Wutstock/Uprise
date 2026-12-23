using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>
/// Code-Prüfung 0.9, D-03: misst, wie lange das Zeichnen bei einem großen Turm dauert (--zeichenmessung=Stockwerke).
/// Baut im Sandkasten einen Stahlbetonrahmen (30 m breit, Stützen alle 3 m) mit Räumen auf jedem Stockwerk, lässt die Zeit mit 4× laufen und
/// schreibt Mittel und Höchstwert der Zeichenzeit je Bild in die Konsole.
/// </summary>
public static class Zeichenmessung
{
    public static async Task Laufen(Hauptszene szene, int stockwerke)
    {
        var w = szene.Welt;
        w.Forschung.AllesFrei = true;
        Punkt M(double x, double y) => Punkt.AusMetern(x, y);
        for (int k = 1; k <= stockwerke; k++)
        {
            for (int x = 0; x <= 30; x += 3)
                w.Bauwerk.Hinzufuegen(BauteilArt.Stuetze, "stahlbeton", M(x, 3 * (k - 1)), M(x, 3 * k), out _);
            w.Bauwerk.Hinzufuegen(BauteilArt.Decke, "stahlbeton", M(0, 3 * k), M(30, 3 * k), out _);
        }
        int raeume = 0;
        for (int k = 0; k < stockwerke; k++)
            for (int x = 1; x + 3 <= 29; x += 3)
            {
                string art = x == 13 ? "aufzug" : x % 12 == 1 ? "gemeinschaftsbad" : "zimmer_einfach";
                int bis = art == "aufzug" ? x + 1 : x + 3;
                if (w.Raumplan.Einrichten(art, x, bis, k, out _, imBau: true) is { } r) { w.Raumplan.Fertigstellen(r.Id); raeume++; }
            }
        szene.TempoSetzen(4);
        for (int i = 0; i < 60; i++) await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
        Zeichenzeit.Zuruecksetzen();
        var uhr = Stopwatch.StartNew();
        int bilder = 0;
        while (uhr.Elapsed.TotalSeconds < 10)
        {
            await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
            bilder++;
        }
        GD.Print($"ZEICHENMESSUNG {stockwerke} Stockwerke, {w.Bauwerk.Bauteile.Count()} Bauteile, {raeume} Räume, {w.Gaeste.Gaeste.Count} Gäste: " +
                 $"{Zeichenzeit.Anzahl} Zeichnungen in {bilder} Bildern, Zeichnen Ø {Zeichenzeit.MittelMs:0.00} ms, höchstens {Zeichenzeit.HoechstMs:0.00} ms, " +
                 $"Bild Ø {uhr.Elapsed.TotalMilliseconds / bilder:0.0} ms");
        szene.GetTree().Quit();
    }
}

/// <summary>Sammelt die Dauer von <see cref="BauAnsicht"/>._Draw (nur für die Messung, kostet sonst fast nichts).</summary>
public static class Zeichenzeit
{
    private static double _summe;
    public static int Anzahl { get; private set; }
    public static double HoechstMs { get; private set; }
    public static double MittelMs => Anzahl == 0 ? 0 : _summe / Anzahl;

    public static void Merken(double ms)
    {
        _summe += ms;
        Anzahl++;
        if (ms > HoechstMs) HoechstMs = ms;
    }

    public static void Zuruecksetzen() { _summe = 0; Anzahl = 0; HoechstMs = 0; }
}
