using Uprise.Core.Statik;

namespace Uprise.Core.Versagen;

/// <summary>Was bei einem Einsturz herausgefallen ist (fuer Rueckgaengig und Meldungen).</summary>
public sealed record Einsturz(IReadOnlyList<Bauteil> Teile, IReadOnlyList<Testlast> Lasten, IReadOnlyList<Truemmer> Truemmer)
{
    public static readonly Einsturz Keiner = new(Array.Empty<Bauteil>(), Array.Empty<Testlast>(), Array.Empty<Truemmer>());
    public bool Leer => Teile.Count == 0 && Lasten.Count == 0;
}
