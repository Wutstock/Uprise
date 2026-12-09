using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Preise“ der Verwaltung (UI-Konzept 8 „Preise &amp; Ausgaben“; Zahlenpaket 11 Buchhaltung 1): Preis je Zimmerart in
/// 5-€-Schritten, daneben, was die Gaesteklassen hoechstens zahlen. Vor der Forschung nur zum Ansehen.
/// </summary>
public partial class Preisseite : VBoxContainer
{
    private readonly Label _kopf = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer _zeilen = new();
    private readonly Dictionary<string, (Button Billiger, Button Teurer)> _knoepfe = new();

    /// <summary>Neuer Preis fuer eine Zimmerart gewuenscht.</summary>
    public event Action<string, double>? PreisGewuenscht;

    public Preisseite()
    {
        Name = T("Preise");
        AddThemeConstantOverride("separation", 8);
        AddChild(_kopf);
        AddChild(_zeilen);
    }

    public void Fuellen(Spielwelt w)
    {
        bool frei = w.PreiseEinstellbar;
        _kopf.Text = (frei
            ? T("Preis je Nacht für ein Zimmer in Mindestbreite; größere Zimmer kosten bis zu 25 % mehr. Wer schon wohnt, zahlt seinen alten Preis.")
            : T("Eigene Preise gibt es nach der Forschung „Buchhaltung 1“ (Taste R). Bis dahin gilt der Grundpreis."))
            + T("\nIst der Preis höher als das, was ein Gast zahlen will, bucht er seltener; ein Drittel darüber gar nicht mehr.");
        foreach (var c in _zeilen.GetChildren())
        {
            _zeilen.RemoveChild(c);
            c.QueueFree();
        }
        _knoepfe.Clear();
        var markt = w.Gaeste.Markt;
        foreach (var z in w.Gaeste.Regeln.Zimmer)
        {
            string art = z.Art;
            double preis = markt.PreisVon(art);
            var zeile = Zeile(8);
            string klassen = string.Join(" · ", w.Gaeste.Regeln.Klassen.Select(k =>
                T("{0} bis {1}", k.Mehrzahl, Mass.Euro(z.Grundpreis * k.Faktor(art) * w.Schwierigkeit.Zahlungsbereitschaft))));
            zeile.AddChild(new Label
            {
                Text = T("{0}: {1}   [Grundpreis {2}]\n{3}", w.Raumplan.Katalog[art].Name, Mass.Euro(preis), Mass.Euro(z.Grundpreis), klassen),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            });
            var billiger = Knopf(T("−5 €"), T("Billiger"), () => PreisGewuenscht?.Invoke(art, preis - Zimmermarkt.PreisSchritt));
            var teurer = Knopf(T("+5 €"), T("Teurer"), () => PreisGewuenscht?.Invoke(art, preis + Zimmermarkt.PreisSchritt));
            billiger.Disabled = teurer.Disabled = !frei;
            zeile.AddChild(billiger);
            zeile.AddChild(teurer);
            _knoepfe[art] = (billiger, teurer);
            _zeilen.AddChild(zeile);
        }
    }

    internal Vector2 TeurerMitte(string art) => _knoepfe[art].Teurer.GetGlobalRect().GetCenter();
}
