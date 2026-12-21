using Uprise.Core.Boden;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Paket Welt und Untergrund, Teil A: Boden je Spiel (Prueffall 106).</summary>
public class BodenErzeugungTests
{
    private static readonly Regelwerk Regeln = Regelwerk.Standard();
    private static readonly Startwerte Start = Startwerte.Standard();

    [Fact]
    public void Prueffall106_gleiche_Startzahl_gibt_gleichen_Boden()
    {
        var a = Startmotel.Grundstueck(Start, 1234);
        var b = Startmotel.Grundstueck(Start, 1234);
        Assert.Equal(a.Abschnitte.Count, b.Abschnitte.Count);
        for (int m = 0; m < 30; m++) Assert.Equal(a.Beschreibung(m + 0.5, Regeln), b.Beschreibung(m + 0.5, Regeln));
    }

    [Fact]
    public void Prueffall106_hundert_Karten_halten_die_Regeln()
    {
        int motelBis = Start.MotelLinksM + Start.MotelBreiteM;
        var arten = new HashSet<string>();
        var beschreibungen = new HashSet<string>();
        for (int z = 1; z <= 100; z++)
        {
            var k = Startmotel.Grundstueck(Start, z);
            Assert.Equal(30, k.BreiteMeter);
            beschreibungen.Add(k.Beschreibung(5.5, Regeln));
            for (int m = 0; m < 30; m++)
            {
                var schichten = k.SchichtenBei(m + 0.5);
                if (m < motelBis) Assert.NotEqual("moor", schichten[0].ArtId);
                Assert.Equal("fels", schichten[^1].ArtId);
                Assert.Equal(Schicht.Endlos, schichten[^1].BisTiefeM);
                double fels = schichten[^2].BisTiefeM;
                Assert.InRange(fels, 4, 12);
                Assert.InRange(schichten.Count, 3, 6);
                for (int i = 1; i < schichten.Count; i++)
                {
                    Assert.True(schichten[i].BisTiefeM > schichten[i - 1].BisTiefeM, "Schichten werden tiefer");
                    Assert.NotEqual(schichten[i - 1].ArtId, schichten[i].ArtId);
                }
                foreach (var s in schichten) arten.Add(s.ArtId);
            }
            int moorOben = Enumerable.Range(0, 30).Count(m => k.SchichtenBei(m + 0.5)[0].ArtId == "moor");
            Assert.InRange(moorOben, 3, 10);
            Assert.All(k.Abschnitte, a => Assert.True(a.BisMeter - a.VonMeter >= 1));
        }
        Assert.Superset(new HashSet<string> { "lehm", "sand", "kies", "fels", "moor" }, arten);
        Assert.True(beschreibungen.Count > 20, "der Boden ist in jedem Spiel anders");
    }

    [Fact]
    public void Kies_und_Sand_sind_Bodenarten_mit_eigener_Tragkraft()
    {
        Assert.Equal(400, Regeln.Bodenart("kies").TraegtKNm2);
        Assert.Equal(220, Regeln.Bodenart("sand").TraegtKNm2);
        Assert.Equal("kies", Regeln.Besser(Regeln.Bodenart("sand")).Id);
    }

    [Fact]
    public void Bodenregeln_kommen_aus_der_Datei()
    {
        var r = Bodenregeln.Standard();
        Assert.Equal(4, r.FelstiefeMinM);
        Assert.Equal(12, r.FelstiefeMaxM);
        Assert.Equal(new[] { "kies", "lehm", "sand" }, r.WeicheArten.Keys.OrderBy(k => k));
        Assert.Equal(2, r.Moorlinsen.AnzahlMax);
    }
}
