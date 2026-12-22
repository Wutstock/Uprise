using Uprise.Core.Wege;
using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Nähe eines Zimmers zu einem Dienst in vier Farben (Bauplan 0.7, Abschnitt 8): grün, gelb, rot, grau.</summary>
public enum Naehestufe { Nah, Mittel, Fern, Ausser }

/// <summary>Nähe eines Zimmers: Stufe, Wert 0 bis 1 (null = außer Reichweite) und der Dienst, der am nächsten ist.</summary>
public readonly record struct Naehefeld(Naehestufe Stufe, double? Wert, int? DienstId);

/// <summary>
/// Rechnet die Ansicht „Nähe“ (Bauplan 0.7, Teil F; Norman R16-1 „Weglänge“): für jedes Zimmer die Nähe zum nächsten Dienst
/// einer Art (Imbiss oder Bad) oder zu einem gewählten Dienst, und die Weglinie dorthin. Zeichnet nichts.
/// </summary>
public sealed class Naehekarte
{
    private readonly Raumplan _plan;
    private readonly Naehe _naehe;
    private readonly Gaesteregeln.LebenDto _grenzen;

    public Naehekarte(Raumplan plan, Naehe naehe, Gaesteregeln.LebenDto grenzen)
    {
        _plan = plan;
        _naehe = naehe;
        _grenzen = grenzen;
    }

    /// <summary>Stufe aus dem Nähe-Wert: grün ab 66 %, gelb ab 33 %, rot darunter, grau außer Reichweite.</summary>
    public Naehestufe Stufe(double? wert) => wert switch
    {
        null => Naehestufe.Ausser,
        >= 0 when wert >= _grenzen.NaeheNah => Naehestufe.Nah,
        >= 0 when wert >= _grenzen.NaeheMittel => Naehestufe.Mittel,
        _ => Naehestufe.Fern,
    };

    /// <summary>Nähe des Zimmers zum besten benutzbaren Dienst dieser Art.</summary>
    public Naehefeld ZurArt(Raum zimmer, string dienstArt) => ZurArt(zimmer, new[] { dienstArt });

    /// <summary>Nähe zum besten Dienst einer dieser Arten (Ansicht „Nähe Essen“: Imbiss oder Restaurant, 22.12.2026).</summary>
    public Naehefeld ZurArt(Raum zimmer, IReadOnlyCollection<string> dienstArten)
    {
        var bester = _plan.Raeume.Where(d => dienstArten.Contains(d.ArtId) && d.Benutzbar)
            .Select(d => (d.Id, Wert: _naehe.Wert(d, zimmer))).Where(x => x.Wert is not null)
            .OrderByDescending(x => x.Wert).ThenBy(x => x.Id).FirstOrDefault();
        return bester.Wert is null ? new(Naehestufe.Ausser, null, null) : new(Stufe(bester.Wert), bester.Wert, bester.Id);
    }

    /// <summary>Nähe des Zimmers zu genau diesem Dienst.</summary>
    public Naehefeld ZumDienst(Raum zimmer, Raum dienst)
    {
        var wert = _naehe.Wert(dienst, zimmer);
        return new(Stufe(wert), wert, wert is null ? null : dienst.Id);
    }

    /// <summary>Das entfernteste Zimmer, das der Dienst noch erreicht (für die Weglinie bei gewähltem Dienst).</summary>
    public Raum? Fernstes(Raum dienst) => _plan.Raeume
        .Where(z => _plan.Katalog[z.ArtId].IstZimmer && z.Benutzbar && _naehe.Wert(dienst, z) is not null)
        .OrderBy(z => _naehe.Wert(dienst, z)).ThenBy(z => z.Id).FirstOrDefault();

    /// <summary>Weglinie von Raummitte zu Raummitte über Gänge und Treppen (leer ohne Weg).</summary>
    public IReadOnlyList<Wegenetz.Ort> Weglinie(Raum von, Raum nach) => _plan.Wege.Pfad(Mitte(von), Mitte(nach));

    private static Wegenetz.Ort Mitte(Raum r) => new(r.Stockwerk, (r.VonM + r.BisM) / 2.0);
}
