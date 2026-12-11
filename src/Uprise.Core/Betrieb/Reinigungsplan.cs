using Uprise.Core.Belegschaft;
using Uprise.Core.Welt;

namespace Uprise.Core.Betrieb;

/// <summary>
/// Eigene Reinigungskräfte (Bauplan 0.6, Teil B): jede putzt bis zu 8 Aufgaben am Tag (× Tempo nach Stufe und Eigenschaft),
/// ohne Abstellraum nur halb so viele. Reihenfolge: Zimmer (schmutzigste zuerst), Gemeinschaftsräume, zuletzt Rezeption,
/// Flur und Treppe zusammen als eine Aufgabe. Was übrig bleibt, putzt und berechnet die Reinigungsfirma.
/// </summary>
public sealed class Reinigungsplan
{
    public const string Rolle = "reinigung";

    private readonly Sauberkeit _sauberkeit;
    private readonly Raumplan _plan;
    private readonly Personalregeln _regeln;
    private readonly HashSet<int> _heute = new();

    public Reinigungsplan(Sauberkeit sauberkeit, Raumplan plan, Personalregeln regeln)
    {
        _sauberkeit = sauberkeit;
        _plan = plan;
        _regeln = regeln;
    }

    /// <summary>Räume, die eigene Kräfte heute geputzt haben (die Firma berechnet sie nicht).</summary>
    public IReadOnlySet<int> HeuteGeputzt => _heute;

    /// <summary>Wie viele Aufgaben es heute gab (für die Stimmung der Reinigungskräfte).</summary>
    public int LetzteArbeit { get; private set; }

    /// <summary>Gibt es einen benutzbaren Abstellraum (Putzmittel)?</summary>
    public bool HatAbstellraum => _plan.Raeume.Any(r => r.ArtId == "abstellraum" && r.Benutzbar);

    /// <summary>Überlastete Kräfte schaffen weniger (Stufe 0.6, Teil E: 0,8).</summary>
    public Func<double> Arbeitsfaktor { get; init; } = () => 1;

    /// <summary>Aufgaben am Tag für diese Kräfte.</summary>
    public double Leistung(IEnumerable<Mitarbeiter> kraefte) =>
        kraefte.Where(m => m.Rolle == Rolle).Sum(m => _regeln.ReinigungenJeTag * _regeln.Tempo(m))
        * (HatAbstellraum ? 1 : _regeln.ReinigungOhneAbstellraum) * Arbeitsfaktor();

    /// <summary>Die eigenen Kräfte putzen; danach steht in <see cref="HeuteGeputzt"/>, was erledigt ist.</summary>
    public IReadOnlySet<int> Putzen(IEnumerable<Mitarbeiter> kraefte)
    {
        _heute.Clear();
        var aufgaben = Aufgaben();
        LetzteArbeit = aufgaben.Count;
        int schaffbar = (int)Math.Floor(Leistung(kraefte) + 1e-9);
        foreach (var aufgabe in aufgaben.Take(schaffbar))
            foreach (int id in aufgabe)
            {
                _sauberkeit.Putzen(id);
                _heute.Add(id);
            }
        return _heute;
    }

    /// <summary>Was heute zu putzen ist, in der Reihenfolge des Bauplans; jede Aufgabe = ein oder mehrere Räume.</summary>
    public List<int[]> Aufgaben()
    {
        var schmutzig = _plan.Raeume.Where(r => r.Benutzbar && _sauberkeit.Wert(r.Id) < 1 && _sauberkeit.Betroffen(r)).ToList();
        var r = _sauberkeit.Regeln;
        var liste = schmutzig.Where(x => _plan.Katalog[x.ArtId].IstZimmer).OrderBy(x => _sauberkeit.Wert(x.Id)).ThenBy(x => x.Id)
            .Select(x => new[] { x.Id }).ToList();
        liste.AddRange(schmutzig.Where(x => r.Gemeinschaftsraeume.Contains(x.ArtId)).OrderBy(x => _sauberkeit.Wert(x.Id)).ThenBy(x => x.Id)
            .Select(x => new[] { x.Id }));
        var rest = schmutzig.Where(x => r.Sonstige.Contains(x.ArtId)).Select(x => x.Id).OrderBy(id => id).ToArray();
        if (rest.Length > 0) liste.Add(rest);
        return liste;
    }

    public void Leeren()
    {
        _heute.Clear();
        LetzteArbeit = 0;
    }
}
