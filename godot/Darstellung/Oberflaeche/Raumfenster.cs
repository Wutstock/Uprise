using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Fenster „Raum einrichten“ (Bauplan 0.4, Abschnitt 7.3; UI-Konzept 3.3): je Raumart ein Knopf mit Gesamtpreis und Bauzeit,
/// darueber das Standard-Tragwerk (was neu gebaut, was mitgenutzt wird, was das spart). Was nicht passt, ist gesperrt und
/// sagt im Tipp, warum. „⚠ Das wird knapp“, wenn die Statik mit dem fertigen Raum ueber 100 % kaeme; Bauen bleibt erlaubt.
/// </summary>
public partial class Raumfenster : PanelContainer
{
    private readonly VBoxContainer _liste = new();
    private readonly Label _kopf = new();
    private readonly Label _tragwerk = new();
    private readonly Dictionary<string, Button> _knoepfe = new();
    private Action<Raumangebot>? _gewaehlt;
    private Action? _abgebrochen;

    public Raumfenster()
    {
        Gestalten(this);
        // Oben links, damit der gezogene Rahmen sichtbar bleibt (der steht meist mittig am Gebaeude).
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        OffsetLeft = 12;
        OffsetTop = 56;
        Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 6);
        AddChild(spalte);
        _kopf.AddThemeFontSizeOverride("font_size", 18);
        spalte.AddChild(_kopf);
        spalte.AddChild(_tragwerk);
        spalte.AddChild(_liste);
        spalte.AddChild(Knopf(T("Abbrechen"), T("Keinen Raum bauen (Esc)"), Schliessen));
    }

    /// <summary>Bis zu drei Engstellen: „⚠ Stütze Nr. 4: 128 %“; neue Teile heissen „neu“.</summary>
    private static string Engstellen(Raumangebot a) => string.Concat(a.Stellen.Take(3).Select(e => T("\n⚠ {0} Nr. {1}: {2}",
        Uprise.Core.Bauteil.ArtName(e.Art), a.NeueTeile.Any(n => n.Id == e.TeilId) ? T("neu") : e.TeilId.ToString(), Mass.Prozent(e.Auslastung))));

    /// <param name="mitStelle">Nach „Statik-Grundlagen“ (im Sandkasten immer): welches Teil wie stark ueberlastet waere.</param>
    public void Anbieten(Raumplan plan, IReadOnlyList<Raumangebot> angebote, Action<Raumangebot> gewaehlt, Action abgebrochen, bool mitStelle = true,
        string material = "Holz")
    {
        _gewaehlt = gewaehlt;
        _abgebrochen = abgebrochen;
        var erstes = angebote[0];
        _kopf.Text = T("Raum einrichten: {0} m breit, {1}", erstes.BisM - erstes.VonM, Infotexte.Stockwerk(erstes.Stockwerk));
        _tragwerk.Text = TragwerkText(angebote.FirstOrDefault(a => a.Moeglich) ?? erstes, material);
        foreach (var k in _liste.GetChildren()) k.QueueFree();
        _knoepfe.Clear();
        foreach (var a in angebote)
        {
            var art = plan.Katalog[a.ArtId];
            string text = T("{0} · {1} · {2}", art.Name, Mass.Euro(a.GesamtEuro), Mass.Bauzeit(a.BauzeitStunden, a.AushaertenTage))
                + (!a.Knapp ? "" : mitStelle && a.Stellen.Count > 0
                    ? T("  ⚠ {0} käme auf {1}", Uprise.Core.Bauteil.ArtName(a.Stellen[0].Art), Mass.Prozent(a.Stellen[0].Auslastung))
                    : T("  ⚠ Das wird knapp"));
            string tipp = a.Grund ?? T("Ausbau {0}, Tragwerk {1}. Ab {2} m breit, Last {3:0} kg je m².",
                Mass.Euro(a.AusbauEuro), Mass.Euro(a.TragwerkEuro), art.MinBreiteM, art.NutzlastKgM2)
                + (a.Knapp ? T("\nMit diesem Raum wäre etwas am Tragwerk überlastet. Bauen geht trotzdem.") : "")
                + (a.Knapp && mitStelle ? Engstellen(a) : "")
                + (a.Knapp && !mitStelle ? T("\nWo genau, zeigt die Forschung „Statik-Grundlagen“ (Taste R).") : "");
            var k = Knopf(text, tipp, () => Waehlen(a));
            k.Disabled = !a.Moeglich;
            k.Alignment = HorizontalAlignment.Left;
            if (a.Knapp) k.AddThemeColorOverride("font_color", new Color("ffc04a"));
            _knoepfe[a.ArtId] = k;
            _liste.AddChild(k);
        }
        Visible = true;
    }

    private static string TragwerkText(Raumangebot a, string material)
    {
        if (!a.Moeglich) return a.Grund ?? "";
        int stuetzen = a.NeueTeile.Count(t => t.Art == Uprise.Core.BauteilArt.Stuetze);
        int decken = a.NeueTeile.Count(t => t.Art == Uprise.Core.BauteilArt.Decke);
        string teile = string.Join(", ", new[]
        {
            stuetzen == 0 ? null : stuetzen == 1 ? T("1 Stütze") : T("{0} Stützen", stuetzen),
            decken == 0 ? null : decken == 1 ? T("1 Decke") : T("{0} Decken", decken),
        }.Where(t => t is not null));
        string neu = a.NeueTeile.Count == 0 ? T("Tragwerk: alles schon da")
            : T("Tragwerk aus {0} neu: {1} ({2}, {3})", material, teile, Mass.Euro(a.TragwerkEuro), Mass.Gewicht(a.GewichtKg));
        int n = a.MitgenutzteTeile.Count;
        string mit = n == 0 ? "" : n == 1 ? T("\n1 vorhandenes Teil mitgenutzt, spart {0}", Mass.Euro(a.GespartEuro))
            : T("\n{0} vorhandene Teile mitgenutzt, spart {1}", n, Mass.Euro(a.GespartEuro));
        return neu + mit + T("\nMaterial: unten im Baumenü wählen.");
    }

    public void Schliessen()
    {
        if (!Visible) return;
        Visible = false;
        _abgebrochen?.Invoke();
    }

    private void Waehlen(Raumangebot a)
    {
        Visible = false;
        _gewaehlt?.Invoke(a);
    }

    /// <summary>Fuer die Eingabeprobe.</summary>
    internal Vector2 KnopfMitte(string artId) => _knoepfe[artId].GetGlobalRect().GetCenter();

    internal bool Gesperrt(string artId) => _knoepfe[artId].Disabled;

    internal string TragwerkZeile => _tragwerk.Text;
}
