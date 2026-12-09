using Godot;
using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Statik;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Infofenster rechts zum ausgewaehlten Bauteil, in Alltagssprache (Bauplan 0.2, Emre E-04/E-06).</summary>
public partial class Infofenster : PanelContainer
{
    private readonly Label _text = new();

    public event Action? AbreissenGedrueckt;

    public Infofenster()
    {
        Gestalten(this);
        ObenRechts(this, 152);
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        spalte.AddChild(_text);
        spalte.AddChild(Knopf("Abreißen (Entf)", "Dieses Bauteil abreißen", () => AbreissenGedrueckt?.Invoke()));
    }

    public void Zeigen(Bauteil? b, Materialkatalog katalog, bool haengt, TeilErgebnis? statik, string? versagen, string? gruendung)
    {
        Visible = b is not null;
        if (b is null) return;
        var k = katalog.Berechne(b);
        _text.Text =
            $"{Bauteil.ArtName(b.Art)} Nr. {b.Id}\n" +
            $"Material: {katalog[b.MaterialId].Name}\n" +
            (b.IstFundament ? $"Breite: {Mass.Meter(b.LaengeMeter)} · Tiefe: {Mass.Meter(b.TiefeMeter)}\n" : $"Länge: {Mass.Meter(b.LaengeMeter)}\n") +
            $"Von {b.Start} bis {b.Ende}\n" +
            $"Preis: {Mass.Euro(k.PreisEuro)}\n" +
            $"Gewicht: {Mass.Gewicht(k.GewichtKg)}\n" +
            $"Bauzeit: {Mass.Bauzeit(k.BauzeitStunden, k.AushaertenTage)}\n" +
            (haengt ? "Zustand: hängt in der Luft" : "Zustand: steht") +
            (b.IstFundament ? "" : StatikText(statik)) +
            (versagen is null ? "" : "\n" + versagen) +
            (gruendung is null ? "" : "\n\n" + gruendung);
    }

    /// <summary>Boden unter einem Fundament oder Fuss in Alltagssprache (Bauplan 0.3, Abschnitt 2, Punkt 7; Emre E-06).</summary>
    public static string GruendungText(Gruendung g, bool bodenBekannt, double setzungM)
    {
        string boden = !bodenBekannt ? "noch unbekannt (Probebohrung machen)"
            : g.Links.Id == g.Rechts.Id ? $"{g.Boden.Name} (trägt {Mass.Tonnen(g.Boden.TraegtKNm2 / Statikrechnung.Erdbeschleunigung)} je m²)"
            : $"links {g.Links.Name}, rechts {g.Rechts.Name}";
        string wie = g.Anteil switch
        {
            < 0.8 => "hält",
            < 1.0 => "gibt langsam nach",
            < 1.2 => "gibt nach",
            _ => "gibt stark nach",
        };
        string sinkt = g.CmJeTag > 0 ? $"Sinkt {g.CmJeTag.ToString("0.#", Mass.Deutsch)} cm am Tag ein" : "Sinkt nicht ein";
        return (g.FundamentId is null ? "Steht ohne Fundament auf dem Boden.\n" : "") +
            $"Boden: {boden}\n" +
            $"Bodendruck: {Mass.Prozent(g.Anteil)} von dem, was der Boden trägt – {wie}\n" +
            $"{sinkt} · bisher {Mass.Zentimeter(setzungM)}";
    }

    /// <summary>Statik in Alltagssprache: Auslastung, Druck oder Zug in Tonnen, Durchbiegung (Emre E-04).</summary>
    private static string StatikText(TeilErgebnis? e)
    {
        if (e is null) return "";
        if (e.AufDemBoden) return "\n\nStatik: liegt auf dem Boden, trägt nichts.";
        var stufe = BauAnsicht.StufeVon(e.Auslastung) switch
        {
            BauAnsicht.Stufe.Gruen => "entspannt",
            BauAnsicht.Stufe.Gelb => "gut beschäftigt",
            BauAnsicht.Stufe.Orange => "am Limit",
            _ => "überlastet ⚠",
        };
        double tonnen = Math.Abs(e.NormalkraftKN) / Statikrechnung.Erdbeschleunigung;
        string kraft = tonnen < 0.05 ? "Kaum Druck oder Zug"
            : e.NormalkraftKN < 0 ? $"Wird zusammengedrückt mit {Mass.Tonnen(tonnen)}"
            : $"Wird auseinandergezogen mit {Mass.Tonnen(tonnen)}";
        string auslastung = e.Riss && e.Auslastung <= 1.0
            ? "gerissen – Mauerwerk hält keinen Zug aus"
            : $"{Mass.Prozent(e.Auslastung)} – {stufe}";
        return $"\n\nAuslastung: {auslastung}\n" +
            $"{kraft}\n" +
            $"Biegt sich durch: {Mass.Zentimeter(e.DurchbiegungM)}" +
            (e.Riss ? "\nDer Riss zählt wie 100 % Überlast." : "");
    }
}
