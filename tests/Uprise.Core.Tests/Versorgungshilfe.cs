using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Fuer die Balance-Pruefungen aus Stufe 0.4: rechnen ohne Strom-/Wasser-Pflicht und mit der alten Pauschale.
/// Wie sich das Spiel mit echten Leitungen rechnet, prueft ab 0.5 der Fall 60.</summary>
internal static class Versorgungshilfe
{
    public static Spielwelt OhneVersorgungspflicht(this Spielwelt w)
    {
        w.Gaeste.Versorgt = _ => true;
        w.Betriebskosten.Versorgung = null;
        w.Betriebskosten.Heizung = null;       // kein Holz
        w.Raumplan.OfenpreisFuer = _ => 0;     // kein Ofen im Raumpreis
        return w;
    }
}
