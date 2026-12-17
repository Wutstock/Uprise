using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>
/// Welcher Imbiss oder welches Restaurant (Bauplan 0.9 Teil C) welches Zimmer versorgt. Ein Restaurant braucht zwei
/// Küchenkräfte; wer ein offenes Restaurant in Reichweite hat, isst dort, sonst im nächsten Imbiss.
/// Welcher Imbiss welches Zimmer versorgt. Seit Stufe 0.7 (Norman R16-1, Bauplan Teil B) zählt die Weglänge über Gang
/// und Treppe (<see cref="Naehe"/>), nicht mehr ±1 Stockwerk und 12 m (R12-1). Jeder Imbiss braucht eine eigene
/// Imbisskraft; ein Zimmer zählt zum nächsten offenen Imbiss in Reichweite.
/// </summary>
public sealed class Imbissreichweite
{
    private readonly Raumplan _plan;
    private readonly Naehe _naehe;
    private readonly Func<Raum, bool> _versorgt;
    private readonly Func<int> _kraefte;
    private readonly Func<int> _koeche;
    private readonly int _koecheJeRestaurant;

    public const string Restaurant = "restaurant";

    public Imbissreichweite(Raumplan plan, Naehe naehe, Func<Raum, bool> versorgt, Func<int> kraefte, Func<int>? koeche = null,
        int koecheJeRestaurant = 2)
    {
        _plan = plan;
        _naehe = naehe;
        _versorgt = versorgt;
        _kraefte = kraefte;
        _koeche = koeche ?? (() => 0);
        _koecheJeRestaurant = Math.Max(1, koecheJeRestaurant);
    }

    /// <summary>Ist der Raum ein Ort zum Essen (Imbiss oder Restaurant)?</summary>
    public static bool IstEssen(string artId) => artId is "imbiss" or Restaurant;

    /// <summary>Offene Imbisse: benutzbar, erreichbar, versorgt; so viele, wie es Imbisskräfte gibt (nach Raum-Nr.).</summary>
    public IReadOnlyList<Raum> Offene() => Bereit("imbiss").Take(Math.Max(0, _kraefte()))
        .Concat(Bereit(Restaurant).Take(Math.Max(0, _koeche() / _koecheJeRestaurant))).ToList();

    private IEnumerable<Raum> Bereit(string art) =>
        _plan.Raeume.Where(r => r.ArtId == art && r.Benutzbar && _plan.Erreichbar(r) && _versorgt(r)).OrderBy(r => r.Id);

    /// <summary>Liegt das Zimmer in der Reichweite dieses Imbiss?</summary>
    public bool ImBereich(Raum imbiss, Raum zimmer) => _naehe.Wert(imbiss, zimmer) is not null;

    /// <summary>Der nächste offene Imbiss für dieses Zimmer, oder null.</summary>
    public Raum? Fuer(Raum zimmer) => Fuer(zimmer, Offene());

    public Raum? Fuer(Raum zimmer, IReadOnlyList<Raum> offene) => offene
        .Select(i => (Imbiss: i, Weg: _naehe.Wert(i, zimmer) is null ? (double?)null : _naehe.Wegmeter(i, zimmer)))
        .Where(t => t.Weg is not null)
        .OrderBy(t => t.Imbiss.ArtId == Restaurant ? 0 : 1).ThenBy(t => t.Weg).ThenBy(t => t.Imbiss.Id).Select(t => t.Imbiss).FirstOrDefault();

    /// <summary>Nähe 0 bis 1 des Zimmers zu seinem Imbiss, null ohne Imbiss.</summary>
    public double? NaeheFuer(Raum zimmer, IReadOnlyList<Raum> offene) =>
        Fuer(zimmer, offene) is { } imbiss ? _naehe.Wert(imbiss, zimmer) : null;
}
