using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>
/// Nähe und Reichweite der Dienste (Bauplan 0.7, Teil B; Norman R16-1 „Weglänge“): Wie weit ein Gast über Gang und
/// Treppe laufen muss, in Wegmetern. Reichweite je Dienst nach Raumgröße (in Mindestbreite ein Grundwert, je Meter mehr
/// etwas weiter; Werte in <c>gaeste.json</c> „naehe“). Nähe = 100 % direkt daneben, 0 % am Rand der Reichweite.
/// Weiß nichts davon, ob ein Dienst offen ist; das entscheiden die Nutzer (Imbisse, Bäder).
/// </summary>
public sealed class Naehe
{
    private readonly Raumplan _plan;
    private readonly IReadOnlyDictionary<string, Gaesteregeln.NaeheDto> _regeln;

    public Naehe(Raumplan plan, IReadOnlyDictionary<string, Gaesteregeln.NaeheDto> regeln)
    {
        _plan = plan;
        _regeln = regeln;
    }

    /// <summary>Hat diese Raumart eine Reichweite (Imbiss, Bad)?</summary>
    public bool IstDienst(string artId) => _regeln.ContainsKey(artId);

    /// <summary>Reichweite des Dienstes in Wegmetern (0 = kein Dienst).</summary>
    public double Reichweite(Raum dienst)
    {
        if (!_regeln.TryGetValue(dienst.ArtId, out var r)) return 0;
        int mehr = Math.Max(0, dienst.BreiteM - _plan.Katalog[dienst.ArtId].MinBreiteM);
        return r.GrundWegmeter + r.JeMeter * mehr;
    }

    /// <summary>Weglänge vom Dienst zum Zimmer (Mitte zu Mitte), null ohne Weg.</summary>
    public double? Wegmeter(Raum dienst, Raum zimmer) => _plan.Wegmeter(dienst, zimmer);

    /// <summary>Nähe 0 bis 1, null wenn außer Reichweite oder ohne Weg.</summary>
    public double? Wert(Raum dienst, Raum zimmer)
    {
        double reichweite = Reichweite(dienst);
        if (reichweite <= 0 || Wegmeter(dienst, zimmer) is not double weg || weg > reichweite + 1e-9) return null;
        return Math.Clamp(1 - weg / reichweite, 0, 1);
    }

    /// <summary>Zufriedenheitspunkte bei voller Nähe (M5: Nähe gibt nur Bonus).</summary>
    public double Bonus(string artId) => _regeln.TryGetValue(artId, out var r) ? r.Bonus : 0;
}
