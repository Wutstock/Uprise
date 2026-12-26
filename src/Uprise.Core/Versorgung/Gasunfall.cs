using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Gasexplosion im vernachlässigten Technikraum (Paket Heizarten, Vorschlag zu R42-1): Der Kesselraum ist kaputt, die Räume
/// daneben, darüber und darunter sind beschädigt und einen Tag gesperrt. Das Tragwerk bleibt heil.
/// </summary>
public sealed class Gasunfall
{
    private readonly Raumplan _plan;
    private readonly Gasregeln _regeln;
    private readonly Func<Raum, bool> _hatGaskessel;

    public Gasunfall(Gasregeln regeln, Raumplan plan, Func<Raum, bool> hatGaskessel)
    {
        _regeln = regeln;
        _plan = plan;
        _hatGaskessel = hatGaskessel;
    }

    /// <summary>Gefahr an einem Heiztag: nur unter der Zustandsgrenze, sonst 0.</summary>
    public double Chance(Raum r) => r.Benutzbar && _hatGaskessel(r) && r.Zustand < _regeln.GefahrUnter ? _regeln.ChanceJeTag : 0;

    /// <summary>Neuer Tag: würfeln und Schäden eintragen. Gibt die beschädigten Nachbarräume zurück (für die Gäste darin).</summary>
    public IReadOnlyList<Raum> NeuerTag(bool heizzeit, Random zufall, List<Meldung> meldungen)
    {
        var betroffen = new List<Raum>();
        if (!heizzeit) return betroffen;
        foreach (var r in _plan.Raeume.Where(r => Chance(r) > 0).ToList())
        {
            if (zufall.NextDouble() >= Chance(r)) continue;
            foreach (var n in _plan.Raeume.Where(n => !n.ImBau && n.Beruehrt(r)).ToList())
            {
                var neu = n with { Zustand = Math.Max(0, n.Zustand - _regeln.NachbarZustandMinus), Gesperrt = true };
                _plan.Aendern(neu);
                betroffen.Add(neu);
            }
            _plan.Aendern(r with { Zustand = 0, Kaputt = true });
            meldungen.Add(new Meldung(Meldungsart.Warnung,
                T("Der Gaskessel ist explodiert: Technikraum kaputt, {0} Räume daneben beschädigt und 1 Tag gesperrt. Er war lange nicht repariert worden.", betroffen.Count),
                (r.VonM + r.BisM) / 2.0, r.BodenM(_plan.Katalog.RaumhoeheM) + 1.5));
        }
        return betroffen;
    }
}
