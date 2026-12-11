using Uprise.Core.Gaeste;

namespace Uprise.Core.Tests;

/// <summary>
/// Bauplan 0.7, Prüffall 84: Spielstände aus Stufe 0.6 (Normans Sandkasten und „Hotel zur wilden Heidi“) laden mit dem
/// neuen Wegenetz: Gäste bleiben im Zimmer, nichts geht kaputt, das Startmotel im Erdgeschoss bleibt erreichbar, und ein
/// ganzer Tag mit Gängen, Schlangen und Figuren läuft durch.
/// </summary>
public class Spielstand06LadenTests
{
    [Theory]
    [InlineData("heidi_06.json")]
    [InlineData("sandkasten_06.json")]
    public void Prueffall84_Spielstand_aus_0_6_laden(string datei)
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", datei));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        Assert.NotEmpty(w.Gaeste.Gaeste);
        foreach (var g in w.Gaeste.Gaeste) Assert.NotNull(w.Raumplan.Finde(g.ZimmerId));
        // Startmotel: alles im Erdgeschoss, was steht, hat einen Weg (der Boden ist der Gang).
        foreach (var r in w.Raumplan.Raeume.Where(r => r.Stockwerk == 0 && !w.Raumplan.Eingestuerzt(r)))
            Assert.True(w.Raumplan.Erreichbar(r), $"Raum {r.Id} ({r.ArtId}) hat keinen Weg");
        // Ein ganzer Tag in Viertelstunden: Gänge, Schlangen und Figuren rechnen ohne Fehler.
        for (int i = 0; i < 96; i++)
        {
            w.Zeit.Voranschreiten(0.25);
            var orte = Aufenthalte.Berechnen(w.Gaeste, w.Raumplan);
            Assert.All(orte, a => Assert.False(double.IsNaN(a.XM) || double.IsNaN(a.HoeheM)));
        }
        Assert.False(w.Pleite.Pleite);
    }
}
