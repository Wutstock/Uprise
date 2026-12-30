namespace Uprise.Core.Versorgung;

/// <summary>Die Leitung, an der es hängt: überlastet, dahinter kommt zu wenig an (Norman 30.12.2026, T-219).</summary>
public sealed record Engpass(int LeitungId, double Auslastung)
{
    /// <summary>Die vollste überlastete Leitung auf dem Weg dieses Raums zum Anschluss; null = der Weg ist stark genug.</summary>
    public static Engpass? AufDemWeg(Lastergebnis e, int raumId) => Vollste(e, e.Weg(raumId));

    /// <summary>Die vollste überlastete Leitung im ganzen Netz; null = keine ist zu dünn.</summary>
    public static Engpass? ImNetz(Lastergebnis e) => Vollste(e, e.Ueberlastet);

    private static Engpass? Vollste(Lastergebnis e, IEnumerable<int> ids) => ids
        .Where(id => id != Lastergebnis.HausanschlussId && e.Ueberlastet.Contains(id))
        .Select(id => new Engpass(id, e.Auslastung.GetValueOrDefault(id))).MaxBy(x => x.Auslastung);

    /// <summary>Aufgerundet, damit eine knapp überlastete Leitung nicht als „100 %“ dasteht.</summary>
    public int Prozent => (int)Math.Ceiling(Auslastung * 100 - 1e-6);
}
