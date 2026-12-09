using Uprise.Core.Versagen;

namespace Uprise.Core;

/// <summary>
/// Ein Teil der Simulation, das mit der Spielzeit fortschreitet (Code-Richtlinie 3.2): Versagen, Einsinken,
/// ab Stufe 0.4 auch Bau, Kasse und Gaeste. Die Uhr (<see cref="Zeitlauf"/>) treibt alle im selben Takt an.
/// </summary>
public interface ISpielsystem
{
    /// <summary>Spielstunden bis zum naechsten festen Zeitpunkt dieses Systems (z. B. volle Stunde); unendlich = keiner.
    /// Die Uhr teilt ihre Schritte so, dass sie genau dort ankommt.</summary>
    double StundenBisZumNaechstenTermin => double.PositiveInfinity;

    /// <summary>Spielzeit vergeht um einen kleinen Schritt; neue Meldungen werden angehaengt.</summary>
    void Fortschreiten(double stunden, List<Meldung> meldungen);

    /// <summary>Nach einer Aenderung durch den Spieler (Bauen, Abriss): Zustand auffrischen, ohne dass Zeit vergeht.</summary>
    void NachAenderung(List<Meldung> meldungen) { }

    /// <summary>Ein anderes Spiel beginnt (neu, Laden, Beispiel): gemerkten Zustand vergessen.</summary>
    void Zuruecksetzen() { }
}
