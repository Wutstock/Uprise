using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>Prüffall 254 (Bauplan Bauformen): Die neue Auflager-Regel ändert an vorhandenen Häusern nichts.</summary>
public class BauformenAltbestandTests
{
    private readonly ITestOutputHelper _aus;

    public BauformenAltbestandTests(ITestOutputHelper aus) => _aus = aus;

    /// <summary>Höchste Auslastung und Summe über alle Teile, gemessen mit Version 0.10.0.</summary>
    [Theory]
    [InlineData("heidi_06", 0.2334, 1.650)]
    [InlineData("kranich_07", 0.8494, 8.296)]
    [InlineData("kranich_07b", 0.8534, 10.179)]
    [InlineData("sandkasten_06", 0.7003, 3.029)]
    [InlineData("stock_08", 0.9607, 5.492)]
    [InlineData("stock_08b", 1.2749, 5.832)]
    [InlineData("stock_08c", 0.7673, 6.912)]
    [InlineData("stock_09", 0.3566, 5.880)]
    public void Alte_Spielstaende_sind_gleich_ausgelastet(string name, double hoechste, double summe)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(w, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", name + ".json")));
        var teile = w.Bauwerk.Statik.Teile.Values;
        _aus.WriteLine(FormattableString.Invariant($"[InlineData(\"{name}\", {teile.Max(t => t.Auslastung):0.0000}, {teile.Sum(t => t.Auslastung):0.000})]"));
        Assert.Equal(hoechste, teile.Max(t => t.Auslastung), 3);
        Assert.Equal(summe, teile.Sum(t => t.Auslastung), 2);
    }
}
