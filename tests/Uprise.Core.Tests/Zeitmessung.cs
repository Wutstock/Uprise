namespace Uprise.Core.Tests;

/// <summary>
/// Testsammlung für Zeitmessungen (z. B. Fall 59, Lastrechnung in unter 10 ms): xUnit lässt sie erst laufen, wenn keine
/// anderen Tests mehr nebenher rechnen. Neben den anderen Testklassen brauchte die Rechnung auf dem Prüfrechner mehr als
/// doppelt so lang (allein 5–6 ms, parallel über 10 ms).
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class Zeitmessung
{
    public const string Name = "Zeitmessung";
}
