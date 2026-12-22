namespace Uprise.Core.Tests;

/// <summary>Spielstände sicher speichern (Code-Prüfung 0.9, D-01).</summary>
public class SichereDateiTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "uprise_sicher_" + Guid.NewGuid().ToString("N"));

    public SichereDateiTests() => Directory.CreateDirectory(_ordner);

    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    private static void NurA(string t)
    {
        if (!t.StartsWith('A')) throw new FormatException("kaputt");
    }

    [Fact]
    public void Schreiben_tauscht_aus_und_behaelt_den_vorigen_Stand()
    {
        string p = Path.Combine(_ordner, "stand.json");
        SichereDatei.Schreiben(p, "A1");
        Assert.Equal("A1", File.ReadAllText(p));
        Assert.False(File.Exists(p + SichereDatei.Sicherung));
        SichereDatei.Schreiben(p, "A2");
        Assert.Equal("A2", File.ReadAllText(p));
        Assert.Equal("A1", File.ReadAllText(p + SichereDatei.Sicherung));
        Assert.False(File.Exists(p + SichereDatei.Neu));
    }

    [Fact]
    public void Kaputte_Hauptdatei_laedt_die_Sicherung()
    {
        string p = Path.Combine(_ordner, "stand.json");
        SichereDatei.Schreiben(p, "A1");
        SichereDatei.Schreiben(p, "A2");
        File.WriteAllText(p, "{halb geschrieb"); // so sähe ein Absturz beim alten Speichern aus
        var (text, ausSicherung) = SichereDatei.Lesen(p, NurA);
        Assert.Equal("A1", text);
        Assert.True(ausSicherung);
        SichereDatei.Schreiben(p, "A3");
        Assert.Equal(("A3", false), SichereDatei.Lesen(p, NurA));
    }

    [Fact]
    public void Ohne_Sicherung_kommt_der_Fehler_durch()
    {
        string p = Path.Combine(_ordner, "einzeln.json");
        File.WriteAllText(p, "kaputt");
        Assert.Throws<FormatException>(() => SichereDatei.Lesen(p, NurA));
    }
}
