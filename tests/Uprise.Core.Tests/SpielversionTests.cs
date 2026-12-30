using System.Text.RegularExpressions;

namespace Uprise.Core.Tests;

/// <summary>Spielversion im Esc-Menü (Norman 22.12.2026) und im Hauptmenü, gezählt nach docs/Versionen.md (Norman 30.12.2026).</summary>
public class SpielversionTests
{
    [Fact]
    public void Ohne_Exe_Bau_heisst_es_Entwicklerstand()
    {
        var v = Spielversion.Lesen(new Spielversion.VersionDto { Nummer = "0.9.1" }, null);
        Assert.Equal("Version 0.9.1 · Entwicklerstand", v.Text);
    }

    [Fact]
    public void Exe_Bau_zeigt_Build_Datum_und_Commit()
    {
        var v = Spielversion.Lesen(new Spielversion.VersionDto { Nummer = "0.9.1" },
            new Spielversion.BuildDto { Build = 812, Datum = "22.12.2026", Commit = "a1b2c3d" });
        Assert.Equal("Version 0.9.1 · Build 812 vom 22.12.2026 (a1b2c3d)", v.Text);
    }

    [Fact]
    public void Prueffall231_Nummer_folgt_der_Regel_Haupt_Neben_Korrektur() =>
        Assert.Matches(new Regex(@"^\d+\.\d+\.\d+(-(alpha|beta|rc\.\d+))?$"), Spielversion.Aktuell().Nummer);

    [Theory]
    [InlineData("0.9.1", "0.9.1.0")]
    [InlineData("0.10.0", "0.10.0.0")]
    [InlineData("1.0.0-rc.1", "1.0.0.0")]
    public void Prueffall232_Exenummer_ohne_Zusatzwort(string nummer, string exe) => Assert.Equal(exe, new Spielversion(nummer).Exenummer);

    [Fact]
    public void Prueffall233_Exe_und_Menue_zeigen_dieselbe_Nummer()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "godot", "export_presets.cfg"))) ordner = ordner.Parent;
        string einstellungen = File.ReadAllText(Path.Combine(ordner!.FullName, "godot", "export_presets.cfg"));
        string nummer = Spielversion.Aktuell().Exenummer;
        Assert.Contains($"application/file_version=\"{nummer}\"", einstellungen);
        Assert.Contains($"application/product_version=\"{nummer}\"", einstellungen);
    }
}
