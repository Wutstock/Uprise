using System;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>Prüfhilfe (Paket Hochbau): ein Stahlturm mit Fundament, starken Stützen, Decken und Windverbänden zum Messen und Fotografieren.</summary>
public static class Stahlturm
{
    /// <param name="starkBis">Bis zu diesem Stockwerk stehen starke Stützen, darüber normaler Stahl.</param>
    /// <param name="kreuzFeld">Feld mit dem Windverband (0 = erstes Feld), −1 = ohne.</param>
    public static void Bauen(Bauwerk bw, int stockwerke, int vonM, int breiteM, int feldM, int starkBis, int kreuzFeld)
    {
        Punkt M(double x, double y) => Punkt.AusMetern(x, y);
        void Setzen(BauteilArt art, string material, Punkt a, Punkt b, int tiefe = 0)
        {
            if (bw.Hinzufuegen(art, material, a, b, out string? grund, tiefe) is null) throw new InvalidOperationException($"{art} {a}–{b}: {grund}");
        }
        Setzen(BauteilArt.Fundament, "stahlbeton", M(vonM, 0), M(vonM + breiteM, 0), 3);
        for (int k = 0; k < stockwerke; k++)
        {
            for (int x = 0; x <= breiteM; x += feldM)
                Setzen(BauteilArt.Stuetze, k < starkBis ? "stahl_stark" : "stahl", M(vonM + x, 3 * k), M(vonM + x, 3 * k + 3));
            Setzen(BauteilArt.Decke, "stahl", M(vonM, 3 * k + 3), M(vonM + breiteM, 3 * k + 3));
            if (kreuzFeld >= 0)
                Setzen(BauteilArt.Windverband, "stahl", M(vonM + kreuzFeld * feldM, 3 * k), M(vonM + (kreuzFeld + 1) * feldM, 3 * k + 3));
        }
    }
}
