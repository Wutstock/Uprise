using static Uprise.Core.Texte.Sprache;
using System.Text;
using Godot;
using Uprise.Core.Geld;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Unterreiter „Konten“ unter Finanzen (R28-2, Norman 21.12.2026): links das Vermögen (Gebäude zum Baupreis, Kasse), rechts
/// Eigenkapital und Schulden; darunter die Erfolgskonten dieser Jahreszeit, je Gruppe mit Unterkonten.
/// </summary>
public partial class Kontenseite : ScrollContainer
{
    private readonly RichTextLabel _text = new()
    {
        BbcodeEnabled = true,
        FitContent = true,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        CustomMinimumSize = new Vector2(600, 300),
    };

    public Kontenseite()
    {
        Name = T("Konten");
        HorizontalScrollMode = ScrollMode.Disabled;
        AddChild(_text);
    }

    internal string Text => _text.GetParsedText();

    public void Fuellen(Spielwelt w)
    {
        var k = w.Kalender;
        int ab = k.Tag - k.TagDerJahreszeit + 1;
        var blatt = w.Konten(ab, k.Tag);
        var t = new StringBuilder();
        t.AppendLine(T("[b]Bilanz[/b]   [color=#9aa](heute; Gebäude zum Baupreis)[/color]"));
        t.Append(Tabelle(T("[b]Aktiva (Vermögen)[/b]"), blatt.Aktiva, T("[b]Passiva (woher es kommt)[/b]"), blatt.Passiva, "c8f0c0", "e8d48a"));
        t.AppendLine();
        t.AppendLine(T("[b]Erfolgskonten[/b]   [color=#9aa](diese Jahreszeit, Tag {0} bis heute)[/color]", ab));
        t.Append(Tabelle(T("[b]Erträge[/b]"), blatt.Ertraege, T("[b]Aufwand[/b]"), blatt.Aufwand, "c8f0c0", "ff8a7a"));
        double ergebnis = blatt.Ertraege.Sum(x => x.Euro) - blatt.Aufwand.Sum(x => x.Euro);
        t.AppendLine(T("[b]Ergebnis: {0}[/b]", Mass.EuroVorzeichen(ergebnis)));
        _text.Text = Stilthema.Farben(t.ToString());
    }

    /// <summary>Zwei Spalten, jedes Konto fett mit Summe, die Unterkonten eingerückt darunter.</summary>
    private static string Tabelle(string links, IReadOnlyList<Konto> l, string rechts, IReadOnlyList<Konto> r, string farbeL, string farbeR)
    {
        var zl = Zeilen(l, farbeL);
        var zr = Zeilen(r, farbeR);
        var t = new StringBuilder("[table=2]");
        t.Append(Zelle(links)).Append(Zelle(rechts));
        int n = Math.Max(1, Math.Max(zl.Count, zr.Count));
        for (int i = 0; i < n; i++)
            t.Append(Zelle(i < zl.Count ? zl[i] : i == 0 ? T("– noch keine –") : "")).Append(Zelle(i < zr.Count ? zr[i] : i == 0 ? T("– noch keine –") : ""));
        t.Append(Zelle(T("[b]Summe: {0}[/b]", Mass.Euro(l.Sum(x => x.Euro))))).Append(Zelle(T("[b]Summe: {0}[/b]", Mass.Euro(r.Sum(x => x.Euro)))));
        return t.Append("[/table]\n").ToString();
    }

    private static List<string> Zeilen(IReadOnlyList<Konto> konten, string farbe)
    {
        var z = new List<string>();
        foreach (var k in konten)
        {
            z.Add($"[b]{k.Name}:[/b] [color=#{farbe}]{Mass.Euro(k.Euro)}[/color]");
            foreach (var u in k.Unterkonten) z.Add($"[color=#9aa]   {u.Name}: {Mass.Euro(u.Euro)}[/color]");
        }
        return z;
    }

    private static string Zelle(string inhalt) => $"[cell padding=0,0,24,1]{inhalt}[/cell]";
}
