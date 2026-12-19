using Uprise.Core.Welt;

namespace Uprise.Core.Belegschaft;

/// <summary>Was ein Serviceraum an Personal braucht: Rolle und Anzahl, bei Breite-Abhängigkeit Meter je Kraft.</summary>
public sealed record Arbeitsplatz(string Rolle, int Kraefte, int MeterJeKraft = 0)
{
    /// <summary>Kräfte, die dieser Raum braucht (Planungsbüro: 1 je <see cref="MeterJeKraft"/> m).</summary>
    public int KraefteFuer(Raum r) => MeterJeKraft > 0 ? Math.Max(1, r.BreiteM / MeterJeKraft) : Kraefte;
}

/// <summary>Besetzung eines Serviceraums: wer da ist und wie viele Plätze leer sind (Normans Test 0.9, T-192).</summary>
public sealed record Besetzung(Arbeitsplatz Platz, IReadOnlyList<Mitarbeiter> Da, int Fehlen);

/// <summary>
/// Ordnet das Personal einer Rolle den Räumen dieser Art zu, nach Raum-Nr. (so wie Imbiss und Restaurant öffnen).
/// Personal ist nicht fest an einen Raum gebunden; die Zuordnung zeigt nur, welcher Raum noch Leute braucht.
/// </summary>
public static class Arbeitsplaetze
{
    public static Besetzung? Fuer(Raum raum, IReadOnlyDictionary<string, Arbeitsplatz> plaetze, IEnumerable<Raum> raeume,
        IEnumerable<Mitarbeiter> team)
    {
        if (!plaetze.TryGetValue(raum.ArtId, out var platz)) return null;
        var leute = team.Where(m => m.Rolle == platz.Rolle).OrderBy(m => m.Id).ToList();
        int vorher = raeume.Where(r => r.ArtId == raum.ArtId && r.Id < raum.Id && r.Benutzbar).Sum(platz.KraefteFuer);
        int braucht = platz.KraefteFuer(raum);
        var da = leute.Skip(vorher).Take(braucht).ToList();
        return new Besetzung(platz, da, braucht - da.Count);
    }
}
