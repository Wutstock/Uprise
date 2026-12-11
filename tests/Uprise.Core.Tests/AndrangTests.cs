using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.7, Teil C: Plätze, Schlange, Geduld (Prüffälle 81 und 83, Konzept L2/L3, Annahme M6).</summary>
public class AndrangTests
{
    [Fact]
    public void Fall81_Drei_Plaetze_sechs_Gaeste_die_zweite_Haelfte_wartet_20_Minuten()
    {
        var anfragen = Enumerable.Range(1, 6).Select(i => new Anfrage(i, 12 * 60, 1));
        var ablauf = Dienststelle.Ablauf(3, 20, anfragen, 45);
        Assert.Equal(3, ablauf.Count(b => b.Wartezeit == 0));
        Assert.Equal(3, ablauf.Count(b => Math.Abs(b.Wartezeit - 20) < 1e-9));
        Assert.DoesNotContain(ablauf, b => b.Aufgegeben);
        Assert.Equal(3, Dienststelle.LaengsteSchlange(ablauf));
    }

    [Fact]
    public void Fall83_Rucksacktourist_ist_geduldiger_Standardgast_gibt_auf()
    {
        // Ein Platz, 50 min Bedienzeit: der zweite Gast müsste 50 min warten.
        var standard = Dienststelle.Ablauf(1, 50, new[] { new Anfrage(1, 0, 1), new Anfrage(2, 0, 1) }, 45);
        var rucksack = Dienststelle.Ablauf(1, 50, new[] { new Anfrage(1, 0, 1), new Anfrage(2, 0, 1.5) }, 45);
        Assert.True(standard.Single(b => b.GastId == 2).Aufgegeben);
        Assert.False(rucksack.Single(b => b.GastId == 2).Aufgegeben);
        Assert.Equal(50, rucksack.Single(b => b.GastId == 2).Wartezeit, 6);
    }

    [Fact]
    public void Wer_aufgibt_belegt_keinen_Platz()
    {
        var ablauf = Dienststelle.Ablauf(1, 60, new[] { new Anfrage(1, 0, 1), new Anfrage(2, 1, 1), new Anfrage(3, 50, 1) }, 45);
        Assert.True(ablauf.Single(b => b.GastId == 2).Aufgegeben); // müsste 59 min warten
        Assert.Equal(10, ablauf.Single(b => b.GastId == 3).Wartezeit, 6);
    }

    [Fact]
    public void Warteabzug_bis_15_Minuten_nichts_dann_bis_10_Punkte()
    {
        var w = SpielsimulationTests.Motel(3).Gaeste.Regeln.Warten;
        Assert.Equal(0, w.Abzug(15));
        Assert.Equal(5, w.Abzug(30), 6);
        Assert.Equal(10, w.Abzug(45), 6);
        Assert.Equal(1.5, w.Geduld["rucksack"]);
    }

    [Fact]
    public void Plaetze_nach_Breite_Imbiss_1_je_Meter_Bad_1_je_eineinhalb_Meter()
    {
        var g = SpielsimulationTests.Motel(3).Gaeste;
        Assert.Equal(4, g.Plaetze(new Raum(90, "imbiss", 0, 4, 0)));
        Assert.Equal(6, g.Plaetze(new Raum(91, "imbiss", 0, 6, 0)));
        Assert.Equal(2, g.Plaetze(new Raum(92, "gemeinschaftsbad", 0, 3, 0)));
        Assert.Equal(0, g.Plaetze(new Raum(93, "zimmer_einfach", 0, 3, 0)));
    }

    [Fact]
    public void Volles_Bad_am_Morgen_kostet_Zufriedenheit()
    {
        var w = SpielsimulationTests.Motel(3);
        var plan = w.Raumplan;
        var andrang = new Andrang(w.Gaeste.Regeln, plan);
        var bad = plan.Raeume.First(r => r.ArtId == "gemeinschaftsbad");
        var zimmer = plan.Raeume.First(r => plan.Katalog[r.ArtId].IstZimmer);
        // 30 Gäste wollen in 3 Stunden in ein Bad mit 2 Plätzen à 15 min (höchstens 24): manche warten lange oder geben auf.
        var gaeste = Enumerable.Range(1, 30).Select(i => new Gast(i, "standard", zimmer.Id, 1, 3, 50, 60, false, Anreiseart.Bus, 600)).ToList();
        var tag = andrang.Tag(gaeste, new Dictionary<int, int> { [zimmer.Id] = bad.Id }, _ => null, 0, new Random(7));
        var bericht = tag.Berichte.Single();
        Assert.Equal(30, bericht.Gaeste);
        Assert.True(bericht.Aufgegeben > 0 && tag.Abzug.Count > 0, $"aufgegeben {bericht.Aufgegeben}");
        Assert.Empty(tag.Gegessen);
    }
}
