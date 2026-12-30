namespace Uprise.Core.Wissen;

/// <summary>Ein Feld im Tech-Baum: Spalte = Tiefe der Voraussetzungen, Zeile = Platz (über alle Themen gezählt).</summary>
public sealed record Baumfeld(Forschungsprojekt Projekt, int Spalte, int Zeile);

/// <summary>Ein Themenband im Baum: Name, erste Zeile, Anzahl Zeilen (T-163).</summary>
public sealed record Themenband(string Name, int ErsteZeile, int Zeilen);

/// <summary>
/// Tech-Baum (Bauplan 0.7b Teil E, Normans Wunsch T-146): Spalte 0 = ohne Voraussetzung, Spalte n = braucht etwas aus
/// Spalte n−1. Reihenfolge in einer Spalte wie in <c>forschung.json</c>. Nur Anordnung, gezeichnet wird in Godot.
/// </summary>
public static class Forschungsbaum
{
    /// <summary>
    /// T-163 (Normans Test 0.8): Felder nach Themen in waagrechten Bändern; innerhalb eines Bandes wie <see cref="Anordnen"/>.
    /// </summary>
    public static (IReadOnlyList<Baumfeld> Felder, IReadOnlyList<Themenband> Baender) NachThemen(
        IReadOnlyList<Forschungsprojekt> projekte, IReadOnlyList<Forschungsthema> themen)
    {
        var spalten = Anordnen(projekte).ToDictionary(f => f.Projekt.Id, f => f.Spalte);
        var bekannt = themen.Select(t => t.Id).ToHashSet();
        var reihen = themen.Select(t => (t.Name, Ids: (Func<Forschungsprojekt, bool>)(p => p.Thema == t.Id)))
            .Append((Texte.Sprache.T("Sonstiges"), p => !bekannt.Contains(p.Thema)));
        var felder = new List<Baumfeld>();
        var baender = new List<Themenband>();
        int erste = 0;
        foreach (var (name, gehoert) in reihen)
        {
            var zeilen = new Dictionary<int, int>();
            foreach (var p in projekte.Where(gehoert))
            {
                int s = spalten[p.Id], z = zeilen.GetValueOrDefault(s);
                zeilen[s] = z + 1;
                felder.Add(new Baumfeld(p, s, erste + z));
            }
            if (zeilen.Count == 0) continue;
            int hoehe = zeilen.Values.Max();
            baender.Add(new Themenband(name, erste, hoehe));
            erste += hoehe;
        }
        return (felder, baender);
    }

    /// <summary>
    /// Der Weg zu einer Forschung (Norman 30.12.2026): alle Voraussetzungen, auch die der Voraussetzungen, in der Reihenfolge,
    /// in der man sie erforschen muss; am Ende die Forschung selbst.
    /// </summary>
    public static IReadOnlyList<Forschungsprojekt> Pfad(Forschungsregeln regeln, string id)
    {
        var weg = new List<Forschungsprojekt>();
        var gesehen = new HashSet<string>();
        void Gehen(string x)
        {
            if (!gesehen.Add(x) || regeln.Finde(x) is not { } p) return;
            foreach (var v in p.Voraussetzungen) Gehen(v);
            weg.Add(p);
        }
        Gehen(id);
        return weg;
    }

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
