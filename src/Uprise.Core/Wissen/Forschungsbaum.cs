namespace Uprise.Core.Wissen;

/// <summary>Ein Feld im Tech-Baum: Spalte = Tiefe der Voraussetzungen, Zeile = Platz in der Spalte.</summary>
public sealed record Baumfeld(Forschungsprojekt Projekt, int Spalte, int Zeile);

/// <summary>
/// Tech-Baum (Bauplan 0.7b Teil E, Normans Wunsch T-146): Spalte 0 = ohne Voraussetzung, Spalte n = braucht etwas aus
/// Spalte n−1. Reihenfolge in einer Spalte wie in <c>forschung.json</c>. Nur Anordnung, gezeichnet wird in Godot.
/// </summary>
public static class Forschungsbaum
{
    public static IReadOnlyList<Baumfeld> Anordnen(IReadOnlyList<Forschungsprojekt> projekte)
    {
        var nachId = projekte.ToDictionary(p => p.Id);
        var spalte = new Dictionary<string, int>();
        int Tiefe(string id, int schutz)
        {
            if (spalte.TryGetValue(id, out int s)) return s;
            if (schutz > projekte.Count || !nachId.TryGetValue(id, out var p)) return 0; // Kreis oder unbekannt: vorne
            int t = p.Voraussetzungen.Where(nachId.ContainsKey).Select(v => Tiefe(v, schutz + 1) + 1).DefaultIfEmpty(0).Max();
            spalte[id] = t;
            return t;
        }
        foreach (var p in projekte) Tiefe(p.Id, 0);
        var zeilen = new Dictionary<int, int>();
        return projekte.Select(p =>
        {
            int s = spalte[p.Id];
            int z = zeilen.GetValueOrDefault(s);
            zeilen[s] = z + 1;
            return new Baumfeld(p, s, z);
        }).ToList();
    }
}
