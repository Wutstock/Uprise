namespace Uprise.Core.Spezialisierung;

/// <summary>Eine Stufe des Profils: ab welchem Anteil der Gästenächte und welchem Schnitt belegter Zimmer sie gilt.</summary>
public sealed record Profilstufe(string Name, double Anteil, double Zimmer);

/// <summary>
/// Ein Profil (Herberge, Gasthaus): welche Gästeklasse es trägt und was es je Stufe bringt (Bronze/Silber/Gold = Index 0/1/2).
/// Busse: Busgäste mehr; Unterhalt: Wartung und Verbrauch der genannten Raumart weniger; Bereitschaft: Zahlungsbereitschaft;
/// Ruf: Zuschlag auf den Ruf; Forschung: Tempo im passenden Thema.
/// </summary>
public sealed record Profilart(string Id, string Name, string Klasse, string Thema, string UnterhaltRaumart,
    IReadOnlyList<double> Busse, IReadOnlyList<double> Unterhalt, IReadOnlyList<double> Bereitschaft, IReadOnlyList<double> Ruf,
    IReadOnlyList<double> Forschung);

/// <summary>Werte aus <c>Daten/spezialisierung.json</c> (Norman R34/R35, 24.12.2026).</summary>
public sealed record Spezialisierungsregeln(int Tage, double HaltenAb, int SchonfristTage, double Nachteil,
    IReadOnlyList<Profilstufe> Stufen, IReadOnlyList<Profilart> Profile)
{
    public static Spezialisierungsregeln Standard() =>
        Datenquelle.Json<Spezialisierungsregeln>(Datenquelle.Text("spezialisierung.json"));

    /// <summary>Das Profil, das diese Gästeklasse trägt, oder null.</summary>
    public Profilart? ZurKlasse(string klasse) => Profile.FirstOrDefault(p => p.Klasse == klasse);

    public Profilart? Finde(string id) => Profile.FirstOrDefault(p => p.Id == id);
}
