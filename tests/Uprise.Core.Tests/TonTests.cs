using Uprise.Core.Ton;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Ton-Grundpaket (Norman 22.12.2026): Werte aus toene.json, Regler, Abstand, Umgebung.</summary>
public class TonTests
{
    private static readonly Tonregeln Regeln = Tonregeln.Standard();

    [Fact]
    public void Alle_Geraeusche_haben_Werte_und_eine_Datei()
    {
        var namen = new[] { "klick", "bauen", "fertig", "geld", "meldung", "fehler", "warnung", "einsturz", "fund" };
        Assert.All(namen, n => Assert.True(Regeln.Effekte.ContainsKey(n), n));
        string ordner = Path.Combine(Wurzel(), "godot", "ton");
        Assert.All(namen.Append("wind").Append("stimmen"), n => Assert.True(File.Exists(Path.Combine(ordner, n + ".wav")), n));
    }

    [Fact]
    public void Regler_0_ist_stumm_100_ist_voll_dazwischen_leiser()
    {
        Assert.Null(Tonregeln.Dezibel(0));
        Assert.Equal(0, Tonregeln.Dezibel(100)!.Value, 6);
        Assert.Equal(-6.02, Tonregeln.Dezibel(50)!.Value, 2);
        Assert.Equal(0, Tonregeln.Dezibel(130)!.Value, 6); // in den Bereich geholt
    }

    [Fact]
    public void Gleiches_Geraeusch_erst_nach_seinem_Abstand_wieder()
    {
        var sperre = new Taktsperre(Regeln);
        Assert.True(sperre.Darf("geld", 10));
        Assert.False(sperre.Darf("geld", 11));
        Assert.True(sperre.Darf("klick", 11));
        Assert.True(sperre.Darf("geld", 10 + Regeln.Effekte["geld"].AbstandSek));
        Assert.False(sperre.Darf("gibtsnicht", 0));
    }

    [Fact]
    public void Wind_im_Winter_und_oben_staerker_Stimmen_mit_Gaesten_nachts_leiser()
    {
        Assert.True(Regeln.Wind(Jahreszeit.Winter, 0) > Regeln.Wind(Jahreszeit.Sommer, 0));
        Assert.True(Regeln.Wind(Jahreszeit.Sommer, 4) > Regeln.Wind(Jahreszeit.Sommer, 0));
        Assert.True(Regeln.Wind(Jahreszeit.Winter, 40) <= Regeln.Umgebung.Wind.Hoechstens);
        Assert.Equal(0, Regeln.Stimmen(0, 14));
        Assert.True(Regeln.Stimmen(8, 14) > Regeln.Stimmen(2, 14));
        Assert.True(Regeln.Stimmen(8, 23) < Regeln.Stimmen(8, 14));
        Assert.True(Regeln.Stimmen(8, 3) < Regeln.Stimmen(8, 14));
        Assert.Equal(Regeln.Umgebung.Stimmen.Hoechstens, Regeln.Stimmen(500, 14));
    }

    private static string Wurzel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "pruefen.cmd"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Repo-Wurzel nicht gefunden.");
    }

    [Fact]
    public void Wetter_Regen_Sturm_und_Donner_im_Ton()
    {
        var r = Tonregeln.Standard();
        Assert.Equal(0, r.Regen(Wetter.Wetterlage.Sonne));
        Assert.True(r.Regen(Wetter.Wetterlage.Sturm) > r.Regen(Wetter.Wetterlage.Regen));
        Assert.True(r.Regen(Wetter.Wetterlage.Regen) > 0);
        Assert.True(r.Wind(Welt.Jahreszeit.Sommer, 0, Wetter.Wetterlage.Sturm) > r.Wind(Welt.Jahreszeit.Sommer, 0, Wetter.Wetterlage.Sonne));
        Assert.True(r.Wind(Welt.Jahreszeit.Winter, 20, Wetter.Wetterlage.Sturm) <= r.Umgebung.Wind.Hoechstens);
        Assert.False(r.Donner(Wetter.Wetterlage.Regen, 60, 0));
        Assert.True(r.Donner(Wetter.Wetterlage.Sturm, 60, 0.5));
        Assert.False(r.Donner(Wetter.Wetterlage.Sturm, 0.5, 0.5));
        Assert.True(r.Effekte.ContainsKey("donner"));
    }
}
