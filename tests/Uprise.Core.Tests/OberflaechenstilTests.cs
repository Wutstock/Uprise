using Uprise.Core.Oberflaeche;

namespace Uprise.Core.Tests;

/// <summary>Oberflächenstil „Pixel-Holz“ (Norman 25.12.2026, OF-093): Prüffälle 152–154.</summary>
public class OberflaechenstilTests
{
    private static readonly Stilkatalog Katalog = Stilkatalog.Laden();

    [Fact] // Prüffall 152
    public void Pixelholz_ist_gut_lesbar()
    {
        var s = Katalog.Waehle();
        Assert.Equal("pixelholz", s.Id);
        Assert.Empty(Stilkatalog.Pruefe(s));
        Assert.True(Stilkatalog.Kontrast(s.Farben!.Text, s.Farben.Seite) >= 4.5);
        Assert.Equal(21, Stilkatalog.Kontrast("000000", "ffffff"), 1);
    }

    [Fact] // Prüffall 153
    public void Schriftfaktor_und_Titelschwelle()
    {
        var s = Katalog.Waehle();
        Assert.InRange(s.SchriftFaktor, Oberflaechenstil.FaktorMin, Oberflaechenstil.FaktorMax);
        Assert.Equal(20, s.Groesse(16));
        Assert.Equal(27, s.TitelGroesse(30));
        Assert.True(s.IstTitel(20));
        Assert.False(s.IstTitel(16));
        Assert.NotEmpty(Stilkatalog.Pruefe(s with { SchriftFaktor = 2 }));
        Assert.NotEmpty(Stilkatalog.Pruefe(s with { Farben = s.Farben! with { Text = "e0d0a0" } }));
    }

    [Fact] // Prüffall 154
    public void DLC_Stile_sind_gesperrt()
    {
        Assert.Equal(5, Katalog.Stile.Count);
        Assert.Single(Katalog.Stile, s => s.Frei);
        Assert.All(Katalog.Stile.Where(s => !s.Frei), s => Assert.Equal("DLC-01", s.Dlc));
        Assert.Equal("pixelholz", Katalog.Waehle("blaupause").Id);
        Assert.Equal("pixelholz", Katalog.Waehle("gibtsnicht").Id);
    }
}
