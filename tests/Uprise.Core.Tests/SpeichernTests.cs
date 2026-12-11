using Uprise.Core.Einstellungen;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket „Optionen und Speichern“ (Norman 11.12.2026): T-116 Namen, T-117 automatisch, T-118 Fundament-Modus.</summary>
public class SpeichernTests
{
    [Theory]
    [InlineData("Mein Turm", "Mein_Turm.json")]
    [InlineData("  Pension Seeblick  2 ", "Pension_Seeblick_2.json")]
    [InlineData("Größe/../Test?", "GrößeTest.json")]
    [InlineData("", "spielstand.json")]
    [InlineData("schnellspeicher", "mein_schnellspeicher.json")]
    public void T116_Name_wird_sicherer_Dateiname(string name, string datei) =>
        Assert.Equal(datei, Spielstandname.Dateiname(name));

    [Fact]
    public void T116_Dateiname_zurueck_zu_Art_und_Name()
    {
        Assert.Equal((Spielstandart.Eigener, "Mein Turm"), Spielstandname.Lesen("Mein_Turm.json"));
        Assert.Equal(Spielstandart.Schnell, Spielstandname.Lesen("schnellspeicher.json").Art);
        Assert.Equal(Spielstandart.Automatisch, Spielstandname.Lesen("autospeicher.json").Art);
        Assert.Equal(Spielstandart.Automatisch, Spielstandname.Lesen(Spielstandname.AutoDatei(2)).Art);
        Assert.Equal(Spielstandart.Fundament, Spielstandname.Lesen(Spielstandname.FundamentDatei).Art);
        Assert.Equal(Spielstandart.Fundament, Spielstandname.Lesen("fundament_Pension_Seeblick.json").Art); // alter Name
        Assert.Equal("mein_autospeicher_1.json", Spielstandname.Dateiname("autospeicher_1"));
    }

    [Fact]
    public void T130_Drei_Autosaves_reihum_der_aelteste_wird_ueberschrieben()
    {
        var t = new DateTime(2026, 12, 11, 18, 0, 0);
        Assert.Equal(0, Spielstandname.AutoPlatz(Array.Empty<DateTime?>()));
        Assert.Equal(1, Spielstandname.AutoPlatz(new DateTime?[] { t, null, null }));
        Assert.Equal(2, Spielstandname.AutoPlatz(new DateTime?[] { t, t.AddHours(1), null }));
        Assert.Equal(0, Spielstandname.AutoPlatz(new DateTime?[] { t, t.AddHours(1), t.AddHours(2) }));
        Assert.Equal(1, Spielstandname.AutoPlatz(new DateTime?[] { t.AddHours(3), t, t.AddHours(2) }));
    }

    [Fact]
    public void T131_Je_Spiel_ein_Ordner_mit_Hausname_und_Kennung_die_mitgespeichert_wird()
    {
        Assert.Equal("Hotel_zur_wilden_Heidi_3f9a2c", Spielstandname.Ordner("Hotel zur wilden Heidi", "3f9a2c"));
        Assert.Equal("Hotel zur wilden Heidi", Spielstandname.Spielname("Hotel_zur_wilden_Heidi_3f9a2c"));

        var welt = SpielsimulationTests.Motel(3);
        string kennung = welt.SpielKennung;
        string json = Spielstand.Speichern(welt);
        var andere = SpielsimulationTests.Motel(4);
        Assert.NotEqual(kennung, andere.SpielKennung);
        Spielstand.Laden(andere, json);
        Assert.Equal(kennung, andere.SpielKennung);
    }

    [Fact]
    public void T117_Automatisch_alle_12_Spielstunden_einstellbar_oder_aus()
    {
        var a = new Autospeichern();
        Assert.Equal(12, a.Stunden);
        a.Beginnen(0);
        Assert.False(a.Faellig(11 * 60, fundament: false));
        Assert.True(a.Faellig(12 * 60, fundament: false));
        Assert.False(a.Faellig(13 * 60, fundament: false));
        Assert.True(a.Faellig(24 * 60, fundament: false));
        a.Stunden = 0;
        Assert.False(a.Faellig(100 * 60, fundament: false));
        Assert.True(a.Faellig(112 * 60, fundament: true), "Im Fundament-Modus speichert das Spiel immer selbst.");
        a.Stunden = 7;
        Assert.Equal(Autospeichern.Standard, a.Stunden);
    }

    [Fact]
    public void T118_Fundament_Modus_wird_gespeichert_und_geladen()
    {
        var welt = SpielsimulationTests.Motel(3);
        welt.NeuesMotel(3, name: "Haus Fels", fundament: true);
        Assert.True(welt.FundamentModus);
        string json = Spielstand.Speichern(welt);
        var neu = SpielsimulationTests.Motel(4);
        Assert.False(neu.FundamentModus);
        Spielstand.Laden(neu, json);
        Assert.True(neu.FundamentModus);
        neu.Sandkasten();
        Assert.False(neu.FundamentModus);
    }
}

/// <summary>T-109: Tasten selbst belegen.</summary>
public class TastenplanTests
{
    private static Tastenplan Plan() => new(new[]
    {
        ("pause", new Tastenwahl(96, false)), ("ansicht", new Tastenwahl(81, false)),
        ("speichern", new Tastenwahl(83, true)), ("kamera_runter", new Tastenwahl(83, false)),
        ("kamera_runter", new Tastenwahl(4194322, false)), ("abbrechen", new Tastenwahl(4194305, false)),
    }, new[] { "abbrechen" });

    [Fact]
    public void Neue_Taste_ohne_Konflikt()
    {
        var p = Plan();
        Assert.Equal((true, (string?)null), p.Umbelegen("ansicht", new Tastenwahl(84, false)));
        Assert.Equal(new Tastenwahl(84, false), p.Von("ansicht"));
        Assert.Single(p.Abweichungen());
    }

    [Fact]
    public void Belegte_Taste_wird_getauscht_Strg_zaehlt_mit()
    {
        var p = Plan();
        Assert.Equal((true, "pause"), p.Umbelegen("ansicht", new Tastenwahl(96, false)));
        Assert.Equal(new Tastenwahl(81, false), p.Von("pause"));
        // S mit Strg und S ohne Strg sind verschieden.
        Assert.Equal((true, "speichern"), p.Umbelegen("ansicht", new Tastenwahl(83, true)));
        Assert.Equal(new Tastenwahl(83, false), p.Von("kamera_runter"));
    }

    [Fact]
    public void Esc_bleibt_fest_und_Zuruecksetzen_geht()
    {
        var p = Plan();
        Assert.False(p.Umbelegen("abbrechen", new Tastenwahl(1, false)).Ok);
        Assert.False(p.Umbelegen("pause", new Tastenwahl(4194305, false)).Ok);
        p.Umbelegen("pause", new Tastenwahl(80, false));
        var neu = Plan();
        neu.Uebernehmen(p.Abweichungen());
        Assert.Equal(new Tastenwahl(80, false), neu.Von("pause"));
        neu.Zuruecksetzen();
        Assert.Empty(neu.Abweichungen());
    }
}
