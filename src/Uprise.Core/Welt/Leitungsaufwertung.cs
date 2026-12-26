using Uprise.Core.Versorgung;

namespace Uprise.Core.Welt;

/// <summary>Angebot der Baufirma: diese Leitungen gegen ein stärkeres Material tauschen (Paket Stromnetz). Grund = warum es nicht geht.</summary>
public sealed record Leitungsaufwertung(IReadOnlyList<Leitung> Leitungen, string MaterialId, double PreisEuro, string? Grund)
{
    public bool Erlaubt => Grund is null;
}
