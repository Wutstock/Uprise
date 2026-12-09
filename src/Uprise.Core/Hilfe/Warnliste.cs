namespace Uprise.Core.Hilfe;

/// <summary>
/// Warnsymbol oben (Norman 09.12.2026, R6-2, T-45): die dringenden Probleme als Liste; ein Problem laesst sich per
/// Rechtsklick fuer einen Spieltag ausblenden. Danach – oder wenn es neu auftritt, z. B. ein anderer Raum – erscheint es wieder.
/// </summary>
public sealed class Warnliste
{
    /// <summary>Ausgeblendet fuer einen Spieltag (in Spielminuten).</summary>
    public const double AusblendenMinuten = 24 * 60;

    private readonly Dictionary<string, double> _ausBis = new();

    /// <summary>Probleme ohne die ausgeblendeten, in der Reihenfolge der Dringlichkeit.</summary>
    public IReadOnlyList<Problem> Aktuell(IEnumerable<Problem> alle, double jetztMinuten) =>
        alle.Where(p => !Ausgeblendet(p, jetztMinuten)).ToList();

    public bool Ausgeblendet(Problem p, double jetztMinuten) =>
        _ausBis.TryGetValue(p.Schluessel, out var bis) && jetztMinuten < bis;

    /// <summary>Problem fuer einen Spieltag ausblenden.</summary>
    public void Ausblenden(Problem p, double jetztMinuten) => _ausBis[p.Schluessel] = jetztMinuten + AusblendenMinuten;

    /// <summary>Neues Spiel oder Laden: alles wieder zeigen.</summary>
    public void Leeren() => _ausBis.Clear();
}
