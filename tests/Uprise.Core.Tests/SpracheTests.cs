using System.Globalization;
using System.Text.RegularExpressions;
using Uprise.Core.Texte;

namespace Uprise.Core.Tests;

/// <summary>Sprachdatei (Bauplan 0.4, Umbau U5; Code-Richtlinie 4.1).</summary>
public class SpracheTests
{
    /// <summary>Alle Schluessel des Spiels: Neu schreiben mit Umgebungsvariable UPRISE_TEXTE_SCHREIBEN=1.</summary>
    private static readonly string Datei = Path.Combine(Wurzel(), "godot", "texte", "texte.csv");

    [Fact]
    public void Ohne_Uebersetzung_bleibt_der_deutsche_Text_mit_deutschen_Zahlen()
    {
        Assert.Equal("Hält noch 2,5 Std.", Sprache.T("Hält noch {0:0.0} Std.", 2.5));
    }

    [Fact]
    public void Uebersetzung_ersetzt_Text_und_Zahlenschreibweise()
    {
        var englisch = Sprachpaket.AusCsv(Sprachdatei.Schreiben(new[] { ("Hält noch {0:0.0} Std.", "Holds {0:0.0} more h"), ("Zu kurz.", "") }),
            CultureInfo.GetCultureInfo("en-US"));
        Assert.Equal("Holds 2.5 more h", englisch.T("Hält noch {0:0.0} Std.", 2.5));
        Assert.Equal("Zu kurz.", englisch.T("Zu kurz."));
    }

    [Fact]
    public void Sprachdatei_uebersteht_Semikolon_Anfuehrungszeichen_und_Umbruch()
    {
        var eintraege = new[] { ("a;b", "\"x\""), ("Zeile 1\nZeile 2", "") };
        Assert.Equal(eintraege, Sprachdatei.Lesen(Sprachdatei.Schreiben(eintraege)).ToArray());
    }

    [Fact]
    public void Sprachdatei_enthaelt_jeden_Text_aus_dem_Code()
    {
        var imCode = TexteImCode();
        var bisher = File.Exists(Datei) ? Sprachdatei.Lesen(File.ReadAllText(Datei)).ToList() : new();
        if (Environment.GetEnvironmentVariable("UPRISE_TEXTE_SCHREIBEN") == "1")
        {
            var alt = bisher.ToDictionary(e => e.Deutsch, e => e.Uebersetzung);
            Directory.CreateDirectory(Path.GetDirectoryName(Datei)!);
            File.WriteAllText(Datei, Sprachdatei.Schreiben(imCode.Select(k => (k, alt.GetValueOrDefault(k, "")))));
            return;
        }
        var fehlt = imCode.Except(bisher.Select(e => e.Deutsch)).ToList();
        Assert.True(fehlt.Count == 0,
            "Neue Texte fehlen in godot/texte/texte.csv (mit UPRISE_TEXTE_SCHREIBEN=1 neu schreiben):\n" + string.Join("\n", fehlt));
    }

    private static List<string> TexteImCode()
    {
        var muster = new Regex(@"\bT\(""((?:[^""\\]|\\.)*)""");
        return new[] { "src", "godot" }
            .SelectMany(o => Directory.EnumerateFiles(Path.Combine(Wurzel(), o), "*.cs", SearchOption.AllDirectories))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(p => muster.Matches(File.ReadAllText(p)).Select(m => Regex.Unescape(m.Groups[1].Value)))
            .Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
    }

    private static string Wurzel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "pruefen.cmd"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Repo-Wurzel nicht gefunden.");
    }
}
