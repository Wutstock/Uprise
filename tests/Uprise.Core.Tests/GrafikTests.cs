using System.Text.Json;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>
/// Die gezeichnete Grafik (godot/grafik/grafik.json, erzeugt von werkzeuge/grafik/grafik_zeichnen.py) passt zu den
/// Spieldaten: Jede Raumart hat Bilder ab ihrer Mindestbreite, jede Gaesteklasse hat Figuren, jedes Material Kacheln.
/// Kommt eine Raumart oder Klasse dazu, meldet dieser Test, dass die Grafik neu gezeichnet werden muss.
/// </summary>
public class GrafikTests
{
    private static readonly JsonElement Verzeichnis = JsonDocument.Parse(
        File.ReadAllText(Path.Combine(Wurzel(), "godot", "grafik", "grafik.json"))).RootElement;

    [Fact]
    public void Grafik_JedeRaumartHatBilderAbMindestbreite()
    {
        var raeume = Verzeichnis.GetProperty("raeume");
        foreach (var art in Raumkatalog.Standard().Alle)
        {
            Assert.True(raeume.TryGetProperty(art.Id, out var bogen), $"Raumart {art.Id} hat keine Grafik.");
            Assert.True(bogen.GetProperty("spaltenX").TryGetProperty(art.MinBreiteM.ToString(), out _),
                $"Raumart {art.Id}: kein Bild fuer die Mindestbreite {art.MinBreiteM} m.");
            Assert.True(File.Exists(Path.Combine(Wurzel(), "godot", "grafik", bogen.GetProperty("datei").GetString()!)));
        }
    }

    [Fact]
    public void Grafik_JedeGaesteklasseHatFiguren()
    {
        var zeilen = Verzeichnis.GetProperty("gaeste").GetProperty("zeilen");
        foreach (var k in Gaesteregeln.Standard().Klassen)
            Assert.True(zeilen.TryGetProperty(k.Id, out _), $"Gaesteklasse {k.Id} hat keine Figur.");
    }

    [Fact]
    public void Grafik_JedesMaterialHatKacheln()
    {
        var bauteile = Verzeichnis.GetProperty("bauteile");
        foreach (var m in Materialkatalog.Standard().Alle)
            foreach (string form in new[] { "senkrecht", "waagrecht", "decke", "fundament" })
                Assert.True(bauteile.GetProperty(m.Id).TryGetProperty(form, out _), $"Material {m.Id}: Kachel {form} fehlt.");
    }

    [Fact]
    public void Jede_Forschung_hat_ein_Icon_T206()
    {
        // werkzeuge/grafik/forschung_icons.py zeichnet je Forschung ein 20-px-Bild in der Reihenfolge von forschung.json.
        using var datei = File.OpenRead(Path.Combine(Wurzel(), "godot", "grafik", "forschung.png"));
        var kopf = new byte[24];
        datei.ReadExactly(kopf);
        int breite = (kopf[16] << 24) | (kopf[17] << 16) | (kopf[18] << 8) | kopf[19];
        Assert.Equal(20 * Uprise.Core.Wissen.Forschungsregeln.Standard().Projekte.Count, breite);
    }

    private static string Wurzel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "pruefen.cmd"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Repo-Wurzel nicht gefunden.");
    }
}
