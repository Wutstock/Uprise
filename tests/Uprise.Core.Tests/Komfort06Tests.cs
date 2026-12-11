using Uprise.Core;
using Uprise.Core.Komfort;
using Uprise.Core.Welt;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.6, Komfort-Hälfte: Teil G Lärm (Prüffälle 70, 70b, 71).</summary>
public class Komfort06Tests
{
    private static (Laermkarte Karte, Raumplan Plan, Bauwerk Bw, HashSet<int> Rucksack) Aufbau(string? wand, string nachbarArt)
    {
        var bw = NeuesBauwerk();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        int h = plan.Katalog.RaumhoeheM;
        if (wand is not null) bw.Setze(BauteilArt.Wand, wand, M(3, 0), M(3, h));
        plan.Einsetzen(new Raum(1, "zimmer_einfach", 0, 3, 0));
        plan.Einsetzen(new Raum(2, nachbarArt, 3, 6, 0));
        var rucksack = new HashSet<int>();
        return (new Laermkarte(Laermregeln.Standard(), bw, plan, () => rucksack), plan, bw, rucksack);
    }

    [Fact]
    public void Prueffall70_Zimmer_neben_Imbiss_mit_Holzwand()
    {
        var (karte, plan, _, _) = Aufbau("holz", "imbiss");
        var zimmer = plan.Finde(1)!;
        Assert.Equal(55, karte.Am(zimmer, 14).Ruhe, 6);
        Assert.Equal(plan.Katalog["imbiss"].Name, karte.Am(zimmer, 14).Quelle);
        Assert.Equal(100, karte.Am(zimmer, 23).Ruhe, 6); // Imbiss nachts zu, Straße nachts ruhig
        Assert.Equal(55, karte.Tag(zimmer).Ruhe, 6);
    }

    [Fact]
    public void Prueffall70b_Rucksackgast_nebenan_abends()
    {
        var (mit, plan, _, ruck) = Aufbau("holz", "zimmer_einfach");
        ruck.Add(2);
        Assert.Equal(100, mit.Am(plan.Finde(1)!, 23).Ruhe, 6);
        var (ohne, plan2, _, ruck2) = Aufbau(null, "zimmer_einfach");
        ruck2.Add(2);
        Assert.Equal(70, ohne.Am(plan2.Finde(1)!, 23).Ruhe, 6);
    }

    [Fact]
    public void Prueffall71_Mauerwerkwand_daempft_mehr()
    {
        var (karte, plan, _, _) = Aufbau("mauerwerk", "imbiss");
        Assert.Equal(70, karte.Am(plan.Finde(1)!, 14).Ruhe, 6);
    }

    [Fact]
    public void Abstand_im_selben_Stockwerk_daempft_5_je_Meter()
    {
        var bw = NeuesBauwerk();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        plan.Einsetzen(new Raum(1, "zimmer_einfach", 0, 3, 1));
        plan.Einsetzen(new Raum(2, "imbiss", 7, 10, 1));
        var karte = new Laermkarte(Laermregeln.Standard(), bw, plan, () => new HashSet<int>());
        Assert.Equal(100 - (60 - 4 * 5), karte.Am(plan.Finde(1)!, 12).Ruhe, 6);
    }

    [Fact]
    public void Im_Motel_ist_Ruhe_berechnet_und_im_Reiter_sichtbar()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        var z = w.Raumplan.Raeume.First(r => w.Raumplan.Katalog[r.ArtId].IstZimmer && r.Benutzbar);
        var ruhe = w.Gaeste.Beduerfnisse(z, null).First(b => b.Id == "ruhe");
        Assert.True(ruhe.ImSpiel);
        Assert.Equal(w.Laerm.Tag(z).Ruhe, ruhe.Wert, 6);
    }
}
