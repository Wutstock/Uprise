namespace Uprise.Core.Oberflaeche;

/// <summary>Farben eines Oberflächenstils je Bedeutung (Hex ohne #). „Hell“-Farben stehen auf der Holzplanke.</summary>
public sealed record Stilfarben(
    string Seite, string Text, string TextBlass,
    string Planke, string PlankeText, string PlankeTextBlass,
    string Gut, string Warnung, string Gefahr, string Akzent,
    string GutHell, string WarnungHell, string GefahrHell);

/// <summary>Ein Oberflächenstil (Norman 25.12.2026): Datendatei plus Grafikblatt. Nicht freie Stile kommen per DLC.</summary>
public sealed record Oberflaechenstil(
    string Id, string Name, bool Frei, string? Dlc = null, string? Grafik = null,
    string? SchriftText = null, string? SchriftTitel = null, double SchriftFaktor = 1.0, double TitelFaktor = 1.0, int TitelAbPunkt = 20,
    Stilfarben? Farben = null)
{
    /// <summary>Kleinster und größter erlaubter Schriftfaktor (Pixelschrift wirkt kleiner als die Grundschrift).</summary>
    public const double FaktorMin = 1.0, FaktorMax = 1.5;

    /// <summary>Größe in Punkt für die Oberfläche: Grundgröße mal Schriftfaktor, gerundet.</summary>
    public int Groesse(int punkt) => (int)Math.Round(punkt * SchriftFaktor);

    /// <summary>Größe eines Titels in Punkt: Die Titelschrift ist breit, darum kleiner als der Text (Entwurf Stil 3).</summary>
    public int TitelGroesse(int punkt) => (int)Math.Round(punkt * TitelFaktor);

    /// <summary>Ab dieser Grundgröße ist ein Text ein Titel (Titelschrift, Annahme O-1).</summary>
    public bool IstTitel(int grundPunkt) => grundPunkt >= TitelAbPunkt;
}

/// <summary>Liste aller Stile aus <c>Daten/oberflaeche.json</c>; wählt den Standard und prüft die Regeln.</summary>
public sealed class Stilkatalog
{
    public string Standard { get; init; } = "pixelholz";
    public List<Oberflaechenstil> Stile { get; init; } = new();

    public static Stilkatalog Laden() => Datenquelle.Json<Stilkatalog>(Datenquelle.Text("oberflaeche.json"));

    /// <summary>Der gewünschte Stil, wenn er frei ist; sonst der Standard (DLC-Stile bleiben bis zum DLC gesperrt, O-3).</summary>
    public Oberflaechenstil Waehle(string? id = null)
    {
        var wahl = Stile.FirstOrDefault(s => s.Id == id && s.Frei);
        return wahl ?? Stile.First(s => s.Id == Standard);
    }

    /// <summary>Kontrastverhältnis zweier Farben nach WCAG (1 bis 21).</summary>
    public static double Kontrast(string hexA, string hexB)
    {
        double la = Leuchtdichte(hexA), lb = Leuchtdichte(hexB);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Leuchtdichte(string hex)
    {
        double Kanal(int i)
        {
            double c = Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Kanal(0) + 0.7152 * Kanal(2) + 0.0722 * Kanal(4);
    }

    /// <summary>Alle Regelverstöße eines Stils (leer = in Ordnung). Lesbarkeit geht vor (L13).</summary>
    public static List<string> Pruefe(Oberflaechenstil s)
    {
        var fehler = new List<string>();
        if (!s.Frei) return fehler;
        if (s.Farben is null || s.Grafik is null || s.SchriftText is null || s.SchriftTitel is null)
        { fehler.Add($"{s.Id}: Farben, Grafik oder Schriften fehlen"); return fehler; }
        var f = s.Farben;
        void Mind(string name, string a, string b, double min)
        {
            if (Kontrast(a, b) < min) fehler.Add($"{s.Id}: {name} Kontrast {Kontrast(a, b):0.0} < {min}");
        }
        Mind("Text/Seite", f.Text, f.Seite, 4.5);
        Mind("Text/Planke", f.PlankeText, f.Planke, 4.5);
        Mind("Blass/Seite", f.TextBlass, f.Seite, 4.5);
        Mind("Gut/Seite", f.Gut, f.Seite, 3);
        Mind("Warnung/Seite", f.Warnung, f.Seite, 3);
        Mind("Gefahr/Seite", f.Gefahr, f.Seite, 3);
        Mind("WarnungHell/Planke", f.WarnungHell, f.Planke, 3);
        Mind("GefahrHell/Planke", f.GefahrHell, f.Planke, 3);
        if (s.SchriftFaktor < Oberflaechenstil.FaktorMin || s.SchriftFaktor > Oberflaechenstil.FaktorMax)
            fehler.Add($"{s.Id}: Schriftfaktor {s.SchriftFaktor} außerhalb {Oberflaechenstil.FaktorMin}–{Oberflaechenstil.FaktorMax}");
        if (s.TitelFaktor < 0.6 || s.TitelFaktor > 1.2) fehler.Add($"{s.Id}: Titelfaktor {s.TitelFaktor} außerhalb 0,6–1,2");
        if (s.TitelAbPunkt < 16 || s.TitelAbPunkt > 32) fehler.Add($"{s.Id}: Titel-Schwelle {s.TitelAbPunkt} unsinnig");
        return fehler;
    }
}
