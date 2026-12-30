namespace Uprise.Core.Statik;

/// <summary>Ein Stab des Rechenmodells: Abschnitt eines Bauteils zwischen zwei Knoten (Einheiten kN, m).</summary>
internal sealed class Stab
{
    public required Bauteil Teil;
    public required Querschnitt Q;
    public required int K1, K2;
    public required double X1, Y1, C, S, L, E, Q_kN; // Q_kN: Last je Meter nach unten
    public double[] Kraefte = new double[6]; // Endkraefte lokal
    public double Px, Py; // Last je Meter lokal
    public bool Gelenk1, Gelenk2; // Ende liegt gelenkig auf (kein Moment), z. B. auf Mauerwerk
    public bool Kontakt; // Verschraubung zwischen Decke und Traeger darunter, kein eigenes Bauteil (keine Auslastung, kein Auflager)
    public bool HatGelenk => Gelenk1 || Gelenk2;
}
