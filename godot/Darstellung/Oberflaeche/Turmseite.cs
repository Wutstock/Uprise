using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Turm“ der Verwaltung (Norman 10.12.2026, Spieltest 0.5, T-71): Rohdaten des Turms (Bauteile, Gewicht, Kosten),
/// die nicht mehr oben in der Leiste stehen, dazu Bestwerte und Meilensteine (<see cref="Meilensteine"/>).
/// </summary>
public partial class Turmseite : ScrollContainer
{
    private readonly RichTextLabel _text = new()
    {
        BbcodeEnabled = true, FitContent = true, ScrollActive = false,
        SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(600, 0),
    };

    public Turmseite()
    {
        Name = T("Turm");
        HorizontalScrollMode = ScrollMode.Disabled;
        AddChild(_text);
    }

    internal string Text => _text.GetParsedText();

    public void Fuellen(Spielwelt welt) => _text.Text = Stilthema.Farben(TurmText(welt));

    /// <summary>Der ganze Text des Reiters (für Test und Anzeige).</summary>
    public static string TurmText(Spielwelt welt)
    {
        var s = new System.Text.StringBuilder();
        var summe = welt.Bauwerk.Summe();
        var raeume = welt.Raumplan.Raeume.ToList();
        Firmendaten(s, welt);
        s.AppendLine(T("[b]Der Turm[/b]"));
        s.AppendLine(T("Bauteile: {0} · Gewicht: {1} · Tragwerk gekostet: {2}", welt.Bauwerk.Anzahl, Mass.Gewicht(summe.GewichtKg), Mass.Euro(summe.PreisEuro)));
        s.AppendLine(T("Räume: {0} · Stockwerke: {1} · Leitungen: {2}", raeume.Count, raeume.Count == 0 ? 0 : raeume.Max(r => r.Stockwerk) + 1, welt.Leitungen.Alle.Count));
        s.AppendLine();
        s.AppendLine(T("[b]Bestwerte[/b]"));
        var m = welt.Meilensteine;
        Zeile(s, m, Meilensteine.Gaeste, T("Gäste gleichzeitig"), w => w.ToString("0"));
        Zeile(s, m, Meilensteine.Zimmer, T("Gästezimmer"), w => w.ToString("0"));
        Zeile(s, m, Meilensteine.Sterne, T("Bewertung"), w => T("{0} Sterne", w.ToString("0.#", Mass.Deutsch)));
        Zeile(s, m, Meilensteine.Stockwerke, T("Stockwerke"), w => w.ToString("0"));
        Zeile(s, m, Meilensteine.Tagesgewinn, T("Gewinn an einem Tag"), Mass.Euro);
        Zeile(s, m, Meilensteine.Kasse, T("Kasse"), Mass.Euro);
        s.AppendLine();
        s.AppendLine(T("[b]Meilensteine[/b] ({0} von {1})", m.Erreicht.Count, m.Katalog.Count));
        // R41-1: Stufe (Bronze/Silber/Gold) und Belohnung; was erreicht ist, zuerst.
        foreach (var x in m.Katalog.OrderBy(x => m.Erreicht.ContainsKey(x.Id) ? 0 : 1))
        {
            string stufe = x.Stufe switch
            {
                "gold" => $"[color=#{Stufenfarbe(3).ToHtml(false)}]◆[/color] ",
                "silber" => $"[color=#{Stufenfarbe(2).ToHtml(false)}]◆[/color] ",
                "bronze" => $"[color=#{Stufenfarbe(1).ToHtml(false)}]◆[/color] ",
                _ => "",
            };
            string lohn = x.Belohnung is { } b ? T(" [color=#ffffff99]· {0}[/color]", b.Beschreiben(Mass.Euro)) : "";
            s.AppendLine(m.Erreicht.TryGetValue(x.Id, out int tag)
                ? T("✅ {0}{1} [color=#ffffff99](Tag {2})[/color]{3}", stufe, x.Text, tag, lohn)
                : T("[color=#ffffff66]○ {0}{1}[/color]{2}", stufe, x.Text, lohn));
        }
        return s.ToString();
    }

    /// <summary>Farbe des Abzeichens je Stufe (Bronze, Silber, Gold).</summary>
    public static Color Stufenfarbe(int stufe) => stufe switch { 3 => new Color("ffd34d"), 2 => new Color("d8dde3"), _ => new Color("d08a4a") };

    /// <summary>Paket Spezialisierung (Norman R35): Profil, Balken je Gästeklasse, nächste Stufe, Schonfrist.</summary>
    private static void Firmendaten(System.Text.StringBuilder s, Spielwelt welt)
    {
        if (welt.Art != Spielart.Motel) return;
        var p = welt.Profil;
        s.AppendLine(T("[b]Firmendaten[/b]"));
        if (p.Profil is { } profil)
        {
            s.AppendLine(T("Profil: [color=#{0}]◆ {1} ({2})[/color]", Stufenfarbe(p.Stufe).ToHtml(false), profil.Name, p.StufenName));
            s.AppendLine(T("Bringt: {0}", string.Join(" · ", Wirkungen(welt))));
        }
        else s.AppendLine(T("Profil: noch keins. Wer sich auf eine Gästegruppe ausrichtet (ab 70 % der Nächte), bekommt Boni."));
        s.AppendLine(T("Gästenächte der letzten {0} Tage (Ø {1} belegte Zimmer):", p.Regeln.Tage, p.ZimmerSchnitt.ToString("0.#", Mass.Deutsch)));
        foreach (var art in p.Regeln.Profile)
        {
            double anteil = p.Anteil(art.Klasse);
            int voll = (int)Math.Round(anteil * 20);
            s.AppendLine($"[code]{new string('█', voll)}{new string('░', 20 - voll)}[/code] {Mass.Prozent(anteil)} {welt.Gaeste.Regeln.Klasse(art.Klasse).Mehrzahl} [color=#ffffff99]→ {art.Name}[/color]");
        }
        if (p.BisZurNaechstenStufe() is { } bis) s.AppendLine(bis);
        if (p.Schonfrist is int rest) s.AppendLine(T("[color=#ffb347]⚠ Schonfrist: noch {0} Tage, dann ist das Profil weg.[/color]", rest));
        Gaesteklassen(s, welt);
        s.AppendLine();
    }

    /// <summary>Neue Gästeklassen (R39-1): was jeder Klasse noch fehlt, mit Haken; Internet (R39-2).</summary>
    private static void Gaesteklassen(System.Text.StringBuilder s, Spielwelt welt)
    {
        s.AppendLine(T("Neue Gäste:"));
        double ruf = welt.Bewertung.RufWirksam;
        foreach (var k in welt.Klassen.Anspruchsvolle)
        {
            var bed = welt.Klassen.Bedingungen(k, ruf);
            bool frei = bed.All(b => b.Erfuellt);
            string teile = string.Join(" · ", bed.Select(b => b.Erfuellt ? $"[color=#c8f0c0]✓[/color] {b.Text}" : $"[color=#ffffff99]✗ {b.Text}[/color]"));
            s.AppendLine(frei ? T("[color=#c8f0c0]✓ {0} kommen[/color]", k.Mehrzahl) : T("{0}: {1}", k.Mehrzahl, teile));
        }
        s.AppendLine(welt.InternetDa ? T("Internet: [color=#c8f0c0]✓ WLAN im ganzen Haus[/color]")
            : T("Internet: [color=#ff8a7a]✗ keins[/color] [color=#ffffff99](Forschung „Internet 1“, Router im Technikraum)[/color]"));
    }

    /// <summary>Was das Profil bringt, mit Namen aus Forschung und Gästeklassen.</summary>
    public static IEnumerable<string> Wirkungen(Spielwelt welt) => welt.Profil.Wirkungen(
        t => welt.Forschung.Regeln.Themen.FirstOrDefault(x => x.Id == t)?.Name ?? t, k => welt.Gaeste.Regeln.Klasse(k).Mehrzahl);

    private static void Zeile(System.Text.StringBuilder s, Meilensteine m, string wert, string name, Func<double, string> format)
    {
        if (m.Rekorde.TryGetValue(wert, out var r))
            s.AppendLine(T("{0}: {1} [color=#ffffff99](Tag {2})[/color]", name, format(r.Hoechst), r.Tag));
        else s.AppendLine(T("{0}: –", name));
    }
}
