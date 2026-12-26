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

    /// <summary>E-01: Die Karte merkt sich die Dämpfung je Nachbar. Das Ergebnis muss dem einfachen Nachrechnen gleichen
    /// (jede Stunde, jeder Raum in Hörweite), auch nach einem Umbau und mit wechselnden Rucksackgästen.</summary>
    [Fact]
    public void Laerm_des_Tages_gleicht_dem_einfachen_Nachrechnen()
    {
        var bw = NeuesBauwerk();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        int h = plan.Katalog.RaumhoeheM, id = 1;
        string[] arten = { "zimmer_einfach", "imbiss", "zimmer_einfach", "gemeinschaftsbad", "zimmer_einfach", "technikraum" };
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < arten.Length; i++) plan.Einsetzen(new Raum(id++, arten[(i + k) % arten.Length], i * 3, i * 3 + 3, k));
        plan.Einsetzen(new Raum(id, "imbiss", 20, 23, 1, ImBau: true));
        bw.Setze(BauteilArt.Wand, "holz", M(3, 0), M(3, h));
        var rucksack = new HashSet<int> { 1, 9 };
        var karte = new Laermkarte(Laermregeln.Standard(), bw, plan, () => rucksack);

        void Vergleichen()
        {
            foreach (var z in plan.Raeume) Assert.Equal(EinfachGerechnet(karte, plan, rucksack, z), karte.Tag(z).Wert, 6);
        }
        Vergleichen();
        Assert.True(plan.Raeume.Select(z => karte.Tag(z).Wert).Distinct().Count() > 2); // der Vergleich deckt verschiedene Fälle ab
        bw.Setze(BauteilArt.Wand, "mauerwerk", M(6, 0), M(6, h));
        Vergleichen();
        rucksack.Add(5);
        Vergleichen();
    }

    private static double EinfachGerechnet(Laermkarte karte, Raumplan plan, IReadOnlySet<int> rucksack, Raum z)
    {
        var regeln = karte.Regeln;
        double tag = 0;
        for (double stunde = 0.5; stunde < 24; stunde++)
        {
            double laut = z.Stockwerk == 0 && regeln.Strasse.LautUm(stunde) ? regeln.Strasse.Laut : 0;
            foreach (var r in plan.Raeume.Where(r => r.Id != z.Id && Math.Abs(r.Stockwerk - z.Stockwerk) <= 1))
            {
                double quelle = r.ImBau ? regeln.Baustelle : 0;
                if (r.Benutzbar && regeln.Quellen.TryGetValue(r.ArtId, out var q) && q.LautUm(stunde)) quelle = q.Laut;
                if (r.Benutzbar && rucksack.Contains(r.Id) && regeln.RucksackGast.LautUm(stunde)) quelle = Math.Max(quelle, regeln.RucksackGast.Laut);
                laut = Math.Max(laut, quelle - karte.Daempfung(r, z));
            }
            tag = Math.Max(tag, Math.Round(laut * (regeln.Nacht(stunde) ? regeln.NachtFaktor : 1), 2));
        }
        return tag;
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

    private static Waermekarte Waerme(Raumplan plan, Bauwerk bw, params int[] beheizt) =>
        new(Waermeregeln.Standard(), bw, plan, r => plan.Katalog[r.ArtId].IstZimmer, r => beheizt.Contains(r.Id));

    [Fact]
    public void Prueffall72_Eckzimmer_mit_zwei_Aussenwaenden_ist_kuehl_und_braucht_doppelt_Holz()
    {
        var bw = NeuesBauwerk();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        plan.Einsetzen(new Raum(1, "zimmer_einfach", 0, 3, 1));
        var k = Waerme(plan, bw, 1);
        var z = plan.Finde(1)!;
        var w = k.Stand(z, Jahreszeit.Winter)!;
        Assert.Equal(Waermestufe.Kuehl, w.Stufe);
        Assert.Equal(2, w.Aussenwaende);
        Assert.True(w.Fenster);
        Assert.Equal(2, k.Holzfaktor(z), 6);
        Assert.Equal(10, k.Komfortabzug(z, Jahreszeit.Winter));
        Assert.Null(k.Stand(z, Jahreszeit.Sommer)); // im Sommer zählt Wärme nicht (B9)
        Assert.Equal(Waermestufe.Kalt, Waerme(plan, bw).Stand(z, Jahreszeit.Winter)!.Stufe); // Ofen aus
    }

    [Fact]
    public void Prueffall73_Innenzimmer_zwischen_zwei_beheizten_ist_warm_und_spart_Holz()
    {
        var bw = NeuesBauwerk();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        plan.Einsetzen(new Raum(1, "zimmer_einfach", 0, 3, 1));
        plan.Einsetzen(new Raum(2, "zimmer_einfach", 3, 6, 1));
        plan.Einsetzen(new Raum(3, "zimmer_einfach", 6, 9, 1));
        var k = Waerme(plan, bw, 1, 2, 3);
        var mitte = plan.Finde(2)!;
        var w = k.Stand(mitte, Jahreszeit.Herbst)!;
        Assert.Equal(Waermestufe.Warm, w.Stufe);
        Assert.Equal(1, w.Punkte, 6);
        Assert.Equal(0.75, k.Holzfaktor(mitte), 6);
        Assert.Equal(1.5, k.Holzfaktor(plan.Finde(1)!), 6); // eine Außenwand
    }

    [Fact]
    public void Mauerwerk_als_Aussenwand_haelt_waermer()
    {
        var bw = NeuesBauwerk();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        int h = plan.Katalog.RaumhoeheM;
        bw.Setze(BauteilArt.Wand, "mauerwerk", M(0, 0), M(0, h));
        bw.Setze(BauteilArt.Wand, "mauerwerk", M(3, 0), M(3, h));
        plan.Einsetzen(new Raum(1, "zimmer_einfach", 0, 3, 0));
        var k = Waerme(plan, bw, 1);
        Assert.Equal(-1.5, k.Stand(plan.Finde(1)!, Jahreszeit.Winter)!.Punkte, 6);
        Assert.Equal(Waermestufe.Kuehl, k.Stand(plan.Finde(1)!, Jahreszeit.Winter)!.Stufe);
        Assert.Equal(1.5, k.Holzfaktor(plan.Finde(1)!), 6);
    }

    [Fact]
    public void Prueffall74_Innenzimmer_ohne_Fenster_ist_stickig()
    {
        var bw = NeuesBauwerk();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        plan.Einsetzen(new Raum(1, "zimmer_einfach", 0, 3, 1));
        plan.Einsetzen(new Raum(2, "zimmer_einfach", 3, 6, 1));
        plan.Einsetzen(new Raum(3, "zimmer_einfach", 6, 9, 1));
        var k = new Raumklima(Raumklimaregeln.Standard(), plan);
        var innen = plan.Finde(2)!;
        Assert.True(k.Stickig(innen));
        Assert.Equal(60, k.Gesundheit(innen, 0, false), 6);
        Assert.Equal(0, k.Fensterbonus(innen));
        var aussen = plan.Finde(1)!;
        Assert.Equal(10, k.Fensterbonus(aussen));
        Assert.Equal(80 - 15 - 10, k.Gesundheit(aussen, 15, true), 6);
    }

    [Fact]
    public void Prueffall75_Ruf_4_bringt_mehr_Gaeste_und_Zahlungsbereitschaft()
    {
        var r = Uprise.Core.Gaeste.Gaesteregeln.Standard().Ruf;
        Assert.Equal(1.15, r.Gaeste(4), 6);
        Assert.Equal(0.95, r.Gaeste(2), 6); // ein halber Stern unter 2,5
        Assert.Equal(1.05, r.Bereitschaft(4), 6);
        Assert.Equal(1, r.Bereitschaft(2.5), 6);
        var anreise = new Uprise.Core.Gaeste.Anreise(Uprise.Core.Gaeste.Gaesteregeln.Standard());
        double ohne = Enumerable.Range(1, 200).Average(t => anreise.Plan(5, t, Jahreszeit.Sommer, 3, 1, 0).Count);
        double gut = Enumerable.Range(1, 200).Average(t => anreise.Plan(5, t, Jahreszeit.Sommer, 3, 1, 0, 4).Count);
        Assert.InRange(gut / ohne, 1.05, 1.25);
    }

    [Fact]
    public void Im_Motel_sind_Ruhe_und_Gesundheit_berechnet()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        var z = w.Raumplan.Raeume.First(r => w.Raumplan.Katalog[r.ArtId].IstZimmer && r.Benutzbar);
        var gesund = w.Gaeste.Beduerfnisse(z, null).First(b => b.Id == "gesundheit");
        Assert.True(gesund.ImSpiel);
        Assert.Equal(w.Raumklima.Gesundheit(z, 0, false), gesund.Wert, 6);
    }
}
