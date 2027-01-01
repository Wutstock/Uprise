using Godot;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Prüfhilfe (Paket Bauformen): ein verwinkeltes Stahlhaus neben dem Motel mit Überständen, Eckzimmern und Terrassen.</summary>
public static class Bauformenhaus
{
    private const int Von = 18, Bis = 24;

    /// <summary>Räume von unten nach oben: Art, von, bis, Stockwerk.</summary>
    private static readonly (string Art, int Von, int Bis, int Stock)[] Plan =
    {
        ("gemeinschaftsbad", 18, 21, 0), ("treppe", 21, 24, 0),
        ("treppe", 21, 24, 1), ("zimmer_einfach", 18, 21, 1), ("zimmer_einfach", 24, 27, 1), ("terrasse", 27, 29, 1),
        ("treppe", 21, 24, 2), ("zimmer_einfach", 18, 21, 2), ("zimmer_einfach", 15, 18, 2),
        ("treppe", 21, 24, 3), ("zimmer_einfach", 18, 21, 3), ("zimmer_standard", 24, 28, 3),
        ("zimmer_standard", 20, 24, 4), ("terrasse", 24, 27, 4), ("terrasse", 18, 20, 4),
    };

    public static void Bauen(Spielwelt w)
    {
        w.Forschung.AllesFrei = true;
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Finanzierung, "Probe", 100_000);
        bool sofort = w.Baufirma.Sofort;
        w.Baufirma.Sofort = true;
        if (w.Bauwerk.Hinzufuegen(BauteilArt.Fundament, "stahlbeton", Punkt.AusMetern(Von, 0), Punkt.AusMetern(Bis, 0), out string? tief, 3) is null)
            GD.Print($"Bauformenhaus Fundament: {tief}");
        for (int k = 0; k <= 3; k++)
        {
            for (int x = Von; x <= Bis; x += 3) Setzen(w, BauteilArt.Stuetze, x, 3 * k, x, 3 * k + 3);
            Setzen(w, BauteilArt.Decke, Von, 3 * k + 3, Bis, 3 * k + 3);
        }
        foreach (var (art, von, bis, stock) in Plan)
        {
            var angebot = w.Raumbau.Anbieten(art, von, bis, stock, "stahl");
            if (w.Raumbau.Bauen(angebot, out string? grund) is null) GD.Print($"Bauformenhaus {art} {von}–{bis}, {stock}. Stock: {grund}");
        }
        w.Baufirma.Sofort = sofort;
    }

    private static void Setzen(Spielwelt w, BauteilArt art, int x1, int y1, int x2, int y2)
    {
        if (w.Bauwerk.Hinzufuegen(art, "stahl", Punkt.AusMetern(x1, y1), Punkt.AusMetern(x2, y2), out string? grund) is null)
            GD.Print($"Bauformenhaus {art} {x1}/{y1}: {grund}");
    }
}
