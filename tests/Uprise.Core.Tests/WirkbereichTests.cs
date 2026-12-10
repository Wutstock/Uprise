using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Wirkbereich: welche Zimmer ein Bad oder der Imbiss versorgt (Norman 10.12.2026, Spieltest 0.5, T-75).</summary>
public class WirkbereichTests
{
    [Fact]
    public void Bad_versorgt_die_benutzbaren_Zimmer_daneben_und_Rezeption_hat_keinen()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        var raeume = welt.Raumplan.Raeume.ToList();
        var bad = raeume.Single(r => r.ArtId == "gemeinschaftsbad");
        var zimmer = raeume.Where(r => r.ArtId.StartsWith("zimmer") && r.Benutzbar).Select(r => r.Id).OrderBy(i => i).ToList();
        Assert.NotEmpty(zimmer);
        Assert.Equal(zimmer, welt.Gaeste.Wirkbereich(bad));
        Assert.Empty(welt.Gaeste.Wirkbereich(raeume.Single(r => r.ArtId == "rezeption")));
        Assert.All(raeume.Where(r => r.Kaputt), r => Assert.DoesNotContain(r.Id, welt.Gaeste.Wirkbereich(bad)));
    }
}
