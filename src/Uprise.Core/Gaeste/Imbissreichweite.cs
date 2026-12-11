using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>
/// Welcher Imbiss welches Zimmer versorgt (Stufe 0.6, Teil D; Norman R12-1): eigenes Stockwerk ±1 und 12 m links und
/// rechts von den Raumkanten. Jeder Imbiss braucht eine eigene Imbisskraft; ein Zimmer zählt zum nächsten offenen Imbiss.
/// </summary>
public sealed class Imbissreichweite
{
    private readonly Raumplan _plan;
    private readonly Gaesteregeln.ImbissDto _regeln;
    private readonly Func<Raum, bool> _versorgt;
    private readonly Func<int> _kraefte;

    public Imbissreichweite(Raumplan plan, Gaesteregeln.ImbissDto regeln, Func<Raum, bool> versorgt, Func<int> kraefte)
    {
        _plan = plan;
        _regeln = regeln;
        _versorgt = versorgt;
        _kraefte = kraefte;
    }

    /// <summary>Offene Imbisse: benutzbar, erreichbar, versorgt; so viele, wie es Imbisskräfte gibt (nach Raum-Nr.).</summary>
    public IReadOnlyList<Raum> Offene() => _plan.Raeume
        .Where(r => r.ArtId == "imbiss" && r.Benutzbar && _plan.Erreichbar(r) && _versorgt(r))
        .OrderBy(r => r.Id).Take(Math.Max(0, _kraefte())).ToList();

    /// <summary>Liegt das Zimmer im Bereich dieses Imbiss?</summary>
    public bool ImBereich(Raum imbiss, Raum zimmer) =>
        Math.Abs(imbiss.Stockwerk - zimmer.Stockwerk) <= _regeln.ReichweiteStockwerke && Abstand(imbiss, zimmer) <= _regeln.ReichweiteMeter;

    /// <summary>Der nächste offene Imbiss für dieses Zimmer, oder null.</summary>
    public Raum? Fuer(Raum zimmer) => Fuer(zimmer, Offene());

    public Raum? Fuer(Raum zimmer, IReadOnlyList<Raum> offene) => offene.Where(i => ImBereich(i, zimmer))
        .OrderBy(i => Math.Abs(i.Stockwerk - zimmer.Stockwerk)).ThenBy(i => Abstand(i, zimmer)).ThenBy(i => i.Id).FirstOrDefault();

    private static double Abstand(Raum a, Raum b) => Math.Max(0, Math.Max(a.VonM - b.BisM, b.VonM - a.BisM));
}
