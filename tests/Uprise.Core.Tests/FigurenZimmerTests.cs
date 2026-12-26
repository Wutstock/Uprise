using System.Text.Json;
using Uprise.Core.Betrieb;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket Figuren und Zimmer (Norman 25.12.2026, R41-2 „Zufall, ohne Wahl“): Prüffälle 161–165.</summary>
public class FigurenZimmerTests
{
    private static readonly Lebenszeichen Leben = new(Gaesteregeln.Standard().Leben, Gaesteregeln.Standard().Warten);

    private static Kalender Um(int tag, double stunde) => new(((tag - 1) * 24 + stunde) * 60);

    private static readonly JsonElement Verzeichnis = JsonDocument.Parse(
        File.ReadAllText(Path.Combine(Wurzel(), "godot", "grafik", "grafik.json"))).RootElement;

    [Fact]
    public void Prueffall161_Gaeste_schlafen_nachts_nicht_tagsueber_und_nur_im_belegten_Zimmer()
    {
        // Frühling: Sonne 6:30–19:30, Schlafenszeit je Zimmer zwischen 22 und 1 Uhr.
        for (int zimmer = 1; zimmer <= 20; zimmer++)
        {
            Assert.False(Leben.Schlaeft(zimmer, true, Um(2, 14)));        // Nachmittag
            Assert.True(Leben.Schlaeft(zimmer, true, Um(2, 3)));          // 3 Uhr nachts
            Assert.False(Leben.Schlaeft(zimmer, false, Um(2, 3)));        // frei: niemand schläft
            Assert.False(Leben.Schlaeft(zimmer, true, Um(2, 20)));        // abends noch wach (Licht an)
        }
        // Schlafen = Licht nicht mehr hell (dieselbe Regel wie das Fensterlicht, OF-079).
        Assert.All(Enumerable.Range(1, 20), z => Assert.Equal(Leben.Licht(z, true, Um(3, 0.5)) != Fensterlicht.Hell, Leben.Schlaeft(z, true, Um(3, 0.5))));
    }

    [Fact]
    public void Prueffall162_Abschiedsgeste_nach_Zufriedenheit_und_mit_der_Abreise_gemeldet()
    {
        Assert.Equal(Geste.Freuen, Leben.Abschied(65));
        Assert.Equal(Geste.Freuen, Leben.Abschied(90));
        Assert.Equal(Geste.Keine, Leben.Abschied(50));
        Assert.Equal(Geste.Aergern, Leben.Abschied(39.9));
        Assert.Equal(4, Leben.GesteSekunden, 6);
        // Im Spiel: die Abreise kommt mit Klasse, Gast und Zufriedenheit (Vorlage T72).
        var welt = GaesteTests.Motel();
        var g = welt.Gaeste;
        g.Setzen(Array.Empty<Gast>(), new[] { GaesteTests.Um(9) }, 1, 0, Array.Empty<KeyValuePair<string, int>>(), Array.Empty<Belegungstag>());
        welt.Zeit.Voranschreiten(1.01);
        var gast = Assert.Single(g.Gaeste);
        g.BewegungenAbholen();
        for (int i = 0; i < gast.Naechte; i++) GaesteTests.BisMitternacht(welt);
        welt.Zeit.Voranschreiten(10.01);
        var ab = Assert.Single(g.BewegungenAbholen(), x => !x.Ankunft);
        Assert.Equal(gast.Id, ab.GastId);
        Assert.Equal(gast.KlasseId, ab.KlasseId);
        Assert.InRange(ab.Zufrieden ?? -1, 0, 100);
    }

    [Fact]
    public void Prueffall163_Gepaeck_im_belegten_Zimmer_zerwuehltes_Bett_bis_geputzt()
    {
        Assert.Equal(Zimmerspur.Gepaeck, Lebenszeichen.Spur(true, Sauberkeitsstufe.Schmutzig));
        Assert.Equal(Zimmerspur.Gepaeck, Lebenszeichen.Spur(true, Sauberkeitsstufe.Sauber));
        Assert.Equal(Zimmerspur.Zerwuehlt, Lebenszeichen.Spur(false, Sauberkeitsstufe.Maessig));
        Assert.Equal(Zimmerspur.Zerwuehlt, Lebenszeichen.Spur(false, Sauberkeitsstufe.Schmutzig));
        Assert.Equal(Zimmerspur.Keine, Lebenszeichen.Spur(false, Sauberkeitsstufe.Sauber));
    }

    [Fact]
    public void Prueffall164_Gaestezimmer_haben_vier_Einrichtungen_mit_Bettlage_fuer_jede_Breite()
    {
        var raeume = Verzeichnis.GetProperty("raeume");
        foreach (var art in Raumkatalog.Standard().Alle.Where(a => a.Id.StartsWith("zimmer_")))
        {
            var bogen = raeume.GetProperty(art.Id);
            Assert.Equal(4, bogen.GetProperty("varianten").GetInt32());
            var betten = bogen.GetProperty("betten");
            foreach (var v in new[] { "0", "1", "2", "3" })
                foreach (var breite in bogen.GetProperty("spaltenX").EnumerateObject())
                {
                    var bett = betten.GetProperty(v).GetProperty(breite.Name);
                    int x = bett[0].GetInt32(), b = bett[1].GetInt32();
                    Assert.InRange(x, 0, int.Parse(breite.Name) * 32 - b); // liegt ganz im Zimmer
                }
        }
        Assert.False(raeume.GetProperty("rezeption").TryGetProperty("varianten", out _)); // andere Räume wie bisher
    }

    [Fact]
    public void Prueffall165_Jede_Figur_hat_alle_Haltungen()
    {
        var g = Verzeichnis.GetProperty("gaeste");
        var haltungen = g.GetProperty("haltungen");
        Assert.Equal(new[] { "sitzen", "arbeit0", "arbeit1", "freuen", "aergern" }, haltungen.EnumerateObject().Select(h => h.Name));
        int spalten = haltungen.EnumerateObject().Max(h => h.Value.GetInt32()) + 1;
        Assert.Equal(1 + g.GetProperty("laufbilder").GetInt32() + 5, spalten);
        using var datei = File.OpenRead(Path.Combine(Wurzel(), "godot", "grafik", g.GetProperty("datei").GetString()!));
        var kopf = new byte[24];
        datei.ReadExactly(kopf);
        int breite = (kopf[16] << 24) | (kopf[17] << 16) | (kopf[18] << 8) | kopf[19];
        Assert.Equal(spalten * g.GetProperty("zelleB").GetInt32(), breite);
    }

    private static string Wurzel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "pruefen.cmd"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Repo-Wurzel nicht gefunden.");
    }
}
