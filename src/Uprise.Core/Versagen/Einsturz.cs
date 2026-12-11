using Uprise.Core.Statik;

namespace Uprise.Core.Versagen;

/// <summary>Was bei einem Einsturz herausgefallen ist (fuer Rueckgaengig und Meldungen).</summary>
public sealed record Einsturz(IReadOnlyList<Bauteil> Teile, IReadOnlyList<Testlast> Lasten, IReadOnlyList<Truemmer> Truemmer)
{
    public static readonly Einsturz Keiner = new(Array.Empty<Bauteil>(), Array.Empty<Testlast>(), Array.Empty<Truemmer>());
    public bool Leer => Teile.Count == 0 && Lasten.Count == 0;

    /// <summary>Teile, die an ihren Stuetzen zerlegt wurden, damit nur ein Feld bricht (R14-2); sie sind nicht gebrochen.</summary>
    public IReadOnlyList<Bauteil> Geteilt { get; init; } = Array.Empty<Bauteil>();

    /// <summary>Die Stuecke aus diesen Teilungen (auch das gebrochene, das dann in <see cref="Teile"/> steht).</summary>
    public IReadOnlyList<Bauteil> Neu { get; init; } = Array.Empty<Bauteil>();
}
