namespace Uprise.Core.Welt;

/// <summary>
/// Zustand von Bauteilen und Raeumen (Bauplan 0.4, Abschnitt 9): Alterung je Tag nach Material, Reparaturkosten und Reparieren.
/// Reparatur: 1 % Zustand kostet 0,5 % des Baupreises; ein kaputter Raum zaehlt wie 0 % (Startmotel: 90 € fuer das kaputte Zimmer).
/// Bezahlt wird ab Teil D ueber die Kasse; bis dahin liefern die Methoden nur den Betrag.
/// </summary>
public sealed class Instandhaltung
{
    private readonly Bauwerk _bw;
    private readonly Raumplan _plan;

    public Instandhaltung(Bauwerk bauwerk, Raumplan plan)
    {
        _bw = bauwerk;
        _plan = plan;
    }

    public static int TageJeJahr => 4 * Kalender.TageJeJahreszeit;

    /// <summary>Alles altert um so viele Tage (der Tagesabschluss ruft das mit 1 auf).</summary>
    public void Altern(double tage)
    {
        double jahre = tage / TageJeJahr;
        _bw.ZustaendeSetzen(_bw.Bauteile.ToList().Select(b =>
            (b.Id, _bw.ZustandVon(b.Id) - (_bw.Katalog.Gibt(b.MaterialId) ? _bw.Katalog[b.MaterialId].AlterungJeJahr : 0) * jahre)));
        _plan.AlleAendern(r => r with { Zustand = Math.Max(0, r.Zustand - _plan.Katalog.AlterungJeJahr * jahre) });
    }

    public double ReparaturEuro(Bauteil teil) =>
        Prozentpunkte(_bw.ZustandVon(teil.Id)) * _plan.Katalog.ReparaturAnteil * _bw.Katalog.Berechne(teil).PreisEuro;

    public double ReparaturEuro(Raum raum) =>
        Prozentpunkte(raum.Kaputt ? 0 : raum.Zustand) * _plan.Katalog.ReparaturAnteil * _plan.Kosten(raum.ArtId);

    /// <summary>Repariert ein Bauteil auf 100 % und gibt die Kosten zurueck.</summary>
    public double Reparieren(Bauteil teil)
    {
        double kosten = ReparaturEuro(teil);
        _bw.ZustandSetzen(teil.Id, 1);
        return kosten;
    }

    /// <summary>Repariert einen Raum auf 100 % (auch einen kaputten) und gibt die Kosten zurueck.</summary>
    public double Reparieren(Raum raum)
    {
        double kosten = ReparaturEuro(raum);
        _plan.Aendern(raum with { Zustand = 1, Kaputt = false });
        return kosten;
    }

    private static double Prozentpunkte(double zustand) => Math.Max(0, 1 - zustand) * 100;
}
