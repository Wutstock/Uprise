using Uprise.Core.Ton;
using Uprise.Core.Welt;
using Uprise.Core.Wetter;

namespace Uprise.Core.Tests;

/// <summary>Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026): Prüffälle 133–135 (Geräusche).</summary>
public class KlangweltTests
{
    private static readonly Klangwelt K = new(Klangweltregeln.Standard());

    [Fact]
    public void Prueffall133_Baugeraeusch_passt_zum_Material()
    {
        Assert.Equal("bauen", K.Baugeraeusch("holz", 0));
        Assert.Equal("saegen", K.Baugeraeusch("holz", 1));
        Assert.Equal("schweissen", K.Baugeraeusch("stahl", 1));
        Assert.Equal("bauen", K.Baugeraeusch("mauerwerk", 1));
        Assert.Equal("bauen", K.Baugeraeusch(null, 1)); // Ausbau ohne Bauteil: Hämmern
    }

    [Fact]
    public void Prueffall134_Raumgeraeusche_wachsen_mit_der_Zahl_der_Raeume_und_haben_Grenzen()
    {
        Assert.Equal(0, K.Raum("kueche", 0, 12));
        Assert.Equal(0.2, K.Raum("kueche", 1, 12), 6);
        Assert.Equal(0.5, K.Raum("kueche", 9, 12), 6); // höchstens
        Assert.Equal(0, K.Raum("kueche", 2, 23)); // nachts zu
        Assert.Equal(0.12, K.Raum("ofen", 1, 3), 6);
        Assert.Equal(0, K.Raum("gibtsnicht", 3, 12));
    }

    [Fact]
    public void Prueffall135_Voegel_am_Tag_Grillen_in_Sommernaechten_leiser_bei_Regen()
    {
        Assert.True(K.Draussen("voegel", Jahreszeit.Fruehling, 9, Wetterlage.Sonne) > 0.3);
        Assert.Equal(0, K.Draussen("voegel", Jahreszeit.Fruehling, 23, Wetterlage.Sonne));
        Assert.True(K.Draussen("voegel", Jahreszeit.Fruehling, 9, Wetterlage.Regen) < 0.1);
        Assert.True(K.Draussen("grillen", Jahreszeit.Sommer, 23, Wetterlage.Sonne) > 0.3);
        Assert.True(K.Draussen("grillen", Jahreszeit.Sommer, 2, Wetterlage.Sonne) > 0.3); // über Mitternacht
        Assert.Equal(0, K.Draussen("grillen", Jahreszeit.Sommer, 12, Wetterlage.Sonne));
        Assert.Equal(0, K.Draussen("grillen", Jahreszeit.Winter, 23, Wetterlage.Sonne));
    }

    [Fact]
    public void Pling_nur_mit_Aufzug_und_Gaesten_und_begrenzt()
    {
        Assert.False(K.Pling(false, 20, 60, 0));
        Assert.False(K.Pling(true, 0, 60, 0));
        Assert.True(K.Pling(true, 10, 60, 0.4));   // 10 Gäste: 0,5 je Minute
        Assert.False(K.Pling(true, 10, 60, 0.6));
        Assert.False(K.Pling(true, 1000, 10, 0.6)); // höchstens 3 je Minute: in 10 s nur 0,5
    }

    [Fact]
    public void Jede_Schleife_und_jedes_Geraeusch_hat_eine_Datei()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "pruefen.cmd"))) d = d.Parent;
        var ordner = Path.Combine(d!.FullName, "godot", "ton");
        foreach (var s in K.Schleifen.Concat(Tonregeln.Standard().Effekte.Keys))
            Assert.True(File.Exists(Path.Combine(ordner, s + ".wav")), s);
    }
}

/// <summary>R37 (Norman 25.12.2026 „Gut, so ins Spiel“): Prüffall 140 Musik.</summary>
public class MusikTests
{
    [Fact]
    public void Prueffall140_Musik_tags_Tagstueck_nachts_Nachtstueck_mit_Pause()
    {
        var regeln = Tonregeln.Standard();
        Assert.NotNull(regeln.Musik);
        var m = new Musikwahl(regeln.Musik!);
        Assert.Equal("tag", m.Stueck(12));
        Assert.Equal("tag", m.Stueck(6));
        Assert.Equal("nacht", m.Stueck(21));
        Assert.Equal("nacht", m.Stueck(3));
        Assert.True(m.Wechsel("tag", 22));
        Assert.False(m.Wechsel("tag", 10));
        Assert.False(m.Wechsel(null, 22));
        Assert.False(m.NeuerDurchlauf(regeln.Musik!.PauseSek - 1));
        Assert.True(m.NeuerDurchlauf(regeln.Musik.PauseSek));
        Assert.InRange(regeln.Lautstaerke.Musik, 1, 100);
        // beide Stücke liegen als Datei im Spiel
        string? d = AppContext.BaseDirectory;
        while (d is not null && !File.Exists(Path.Combine(d, "pruefen.cmd"))) d = Path.GetDirectoryName(d);
        Assert.NotNull(d);
        foreach (var s in new[] { m.Regeln.Tag, m.Regeln.Nacht }) Assert.True(File.Exists(Path.Combine(d!, "godot", "musik", s + ".ogg")), s);
    }
}
