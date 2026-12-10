using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.5, Teil E: Texte zur Versorgung, Forschung Elektrik 1 / Sanitaer 1, Ofen ausbauen, Tipps.</summary>
public class VersorgungsbedienungTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    [Fact]
    public void Reiter_Versorgung_zeigt_Strom_Wasser_Waerme_und_Leitungen()
    {
        var w = Motel();
        var bad = w.Raumplan.Raeume.First(r => r.ArtId == "gemeinschaftsbad");
        string text = w.Auskunft.Raum(bad, Jahreszeit.Winter);
        Assert.Contains("Strom: ✔", text);
        Assert.Contains("Wasser:", text);
        Assert.Contains("Wärme: nicht nötig", text); // T-64: Bad braucht keinen Ofen mehr
        var zimmer = w.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer") && r.Benutzbar && r.Ofen);
        Assert.Contains("Wärme: ✔ Ofen brennt", w.Auskunft.Raum(zimmer, Jahreszeit.Winter));
        Assert.Contains("Hängt an:", text);
        Assert.Contains("Bleirohr", text);

        var abstell = w.Raumplan.Raeume.First(r => r.ArtId == "abstellraum");
        Assert.Contains("Wärme: nicht nötig", w.Auskunft.Raum(abstell, Jahreszeit.Winter));
        Assert.Contains("Wasser: nicht nötig", w.Auskunft.Raum(abstell, Jahreszeit.Winter));
    }

    [Fact]
    public void Ohne_Ofen_im_Winter_kein_Waerme_und_Ausbauen_geht()
    {
        var w = Motel();
        var zimmer = w.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer") && r.Benutzbar);
        Assert.True(w.OfenAusbauen(zimmer.Id));
        Assert.False(w.OfenAusbauen(zimmer.Id));
        zimmer = w.Raumplan.Finde(zimmer.Id)!;
        Assert.Contains("Wärme: ✘ kein Ofen", w.Auskunft.Raum(zimmer, Jahreszeit.Winter));
        Assert.Contains("ab Herbst", w.Auskunft.Raum(zimmer, Jahreszeit.Sommer));
    }

    [Fact]
    public void Leitungs_und_Hausanschluss_Info()
    {
        var w = Motel();
        var kabel = w.Leitungen.Alle.First(l => l.Medium == Medium.Strom);
        string info = w.Auskunft.Leitung(kabel);
        Assert.Contains("Kupferkabel dünn", info);
        Assert.Contains("Last", info);
        Assert.Contains("Versorgt", info);
        string haus = w.Auskunft.Hausanschluss();
        Assert.Contains("von 12 kW", haus);
        Assert.Contains("von 60 l/min", haus);
    }

    [Fact]
    public void Vorschau_meldet_Raum_ohne_Anschluss()
    {
        var w = Motel();
        // Weit rechts auf dem Grundstueck liegt keine Leitung.
        string? text = w.Auskunft.Vorschau("zimmer_einfach", 24, 27, 0);
        Assert.NotNull(text);
        Assert.Contains("Noch ohne Anschluss: Strom, Wasser", text);
        Assert.Contains("3 € je Meter", text);
        var bad = w.Raumplan.Raeume.First(r => r.ArtId == "gemeinschaftsbad");
        Assert.Null(w.Auskunft.Vorschau(bad.ArtId, bad.VonM, bad.BisM, bad.Stockwerk));
    }

    [Fact]
    public void Forschung_Elektrik1_und_Sanitaer1_schalten_frei()
    {
        var w = Motel();
        Assert.False(w.Leitungen.Erforscht("elektrik1"));
        Assert.NotNull(w.Forschung.Regeln.Finde("elektrik1"));
        Assert.NotNull(w.Forschung.Regeln.Finde("sanitaer1"));
        Assert.Equal(15, w.Forschung.Regeln.Finde("elektrik1")!.Fp);
        Assert.Equal(200, w.Forschung.Regeln.Finde("sanitaer1")!.Euro);
        Assert.False(w.Versorgung.Haus.Vergroessern(Medium.Strom, w.Kasse, w.Leitungen.Erforscht, out var grund));
        Assert.NotNull(grund);
    }

    [Fact]
    public void Tipps_Versorgung_und_Winter_kennen_ihre_Lage()
    {
        var tipps = Hilfe.Tippgeber.Standard();
        Assert.Contains(tipps.Alle, t => t.Id == "versorgung");
        Assert.Contains(tipps.Alle, t => t.Id == "winter");
        var w = Motel();
        foreach (var t in tipps.Alle.Where(t => t.Id != "versorgung")) tipps.Merken(t.Id);
        Assert.Null(tipps.Naechster(w)); // Startmotel ist versorgt (das kaputte Zimmer zaehlt nicht)
        foreach (var l in w.Leitungen.Alle.ToList()) w.Leitungen.Entfernen(l.Id);
        Assert.Equal("versorgung", tipps.Naechster(w)?.Id);
    }
}
