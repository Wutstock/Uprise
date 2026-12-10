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

    public void Fuellen(Spielwelt welt) => _text.Text = TurmText(welt);

    /// <summary>Der ganze Text des Reiters (für Test und Anzeige).</summary>
    public static string TurmText(Spielwelt welt)
    {
        var s = new System.Text.StringBuilder();
        var summe = welt.Bauwerk.Summe();
        var raeume = welt.Raumplan.Raeume.ToList();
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
        foreach (var x in m.Katalog.OrderBy(x => m.Erreicht.ContainsKey(x.Id) ? 0 : 1))
            s.AppendLine(m.Erreicht.TryGetValue(x.Id, out int tag)
                ? T("✅ {0} [color=#ffffff99](Tag {1})[/color]", x.Text, tag)
                : T("[color=#ffffff66]○ {0}[/color]", x.Text));
        return s.ToString();
    }

    private static void Zeile(System.Text.StringBuilder s, Meilensteine m, string wert, string name, Func<double, string> format)
    {
        if (m.Rekorde.TryGetValue(wert, out var r))
            s.AppendLine(T("{0}: {1} [color=#ffffff99](Tag {2})[/color]", name, format(r.Hoechst), r.Tag));
        else s.AppendLine(T("{0}: –", name));
    }
}
