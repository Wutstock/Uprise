namespace Uprise.Core.Tests;

/// <summary>Spielversion im Esc-Menü (Norman 22.12.2026).</summary>
public class SpielversionTests
{
    [Fact]
    public void Ohne_Exe_Bau_heisst_es_Entwicklerstand()
    {
        var v = Spielversion.Lesen(new Spielversion.VersionDto { Stufe = "0.9" }, null);
        Assert.Equal("Version 0.9 · Entwicklerstand", v.Text);
    }

    [Fact]
    public void Exe_Bau_zeigt_Build_Datum_und_Commit()
    {
        var v = Spielversion.Lesen(new Spielversion.VersionDto { Stufe = "0.9" },
            new Spielversion.BuildDto { Build = 812, Datum = "22.12.2026", Commit = "a1b2c3d" });
        Assert.Equal("Version 0.9 · Build 812 vom 22.12.2026 (a1b2c3d)", v.Text);
    }

    [Fact]
    public void Die_eingebaute_Stufe_wird_gelesen()
    {
        Assert.False(string.IsNullOrEmpty(Spielversion.Aktuell().Stufe));
        Assert.NotEqual("?", Spielversion.Aktuell().Stufe);
    }
}
