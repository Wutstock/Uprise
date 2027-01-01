using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Fenster „Raum einrichten“ (Bauplan 0.4, Abschnitt 7.3; UI-Konzept 3.3): je Raumart ein Knopf mit Gesamtpreis und Bauzeit,
/// darueber das Standard-Tragwerk (was neu gebaut, was mitgenutzt wird, was das spart). Was nicht passt, ist gesperrt und
/// sagt im Tipp, warum. „⚠ Das wird knapp“, wenn die Statik mit dem fertigen Raum ueber 100 % kaeme; Bauen bleibt erlaubt.
/// Darunter die Stuetzen: verschieben, dazu, weg, Standard (UI-Konzept 3.3; Warnzeichen ohne Zahlen).
/// </summary>
public partial class Raumfenster : PanelContainer
{
    private readonly VBoxContainer _liste = new();
    private readonly Label _kopf = new();
    private readonly Label _tragwerk = new();
    private readonly Dictionary<string, Button> _knoepfe = new();
    private readonly Dictionary<string, Label> _gruende = new();
    private Action<Raumangebot>? _gewaehlt;
    private Action? _abgebrochen;
    private readonly VBoxContainer _stuetzen = new();
    private Button? _dazuKnopf;

    public Raumfenster()
    {
        Gestalten(this);
        // Oben links im Stapel der Oberflaeche (unter dem Tipp), damit der gezogene Rahmen sichtbar bleibt; eigene Breite.
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 6);
        AddChild(spalte);
        SchriftSetzen(_kopf, 18);
        spalte.AddChild(_kopf);
        spalte.AddChild(_tragwerk);
        spalte.AddChild(_stuetzen);
        spalte.AddChild(_liste);
        spalte.AddChild(Knopf(T("Abbrechen"), T("Keinen Raum bauen (Esc)"), Schliessen));
    }

    /// <summary>Bis zu drei Engstellen ohne Zahlen (UI-Konzept 3.3): „⚠ Stütze Nr. 4“, neue Teile „⚠ Stütze (neu)“.</summary>
    private static string Engstellen(Raumangebot a) => string.Concat(a.Stellen.Take(3).Select(e =>
        a.NeueTeile.Any(n => n.Id == e.TeilId) ? T("\n⚠ {0} (neu)", Uprise.Core.Bauteil.ArtName(e.Art))
            : T("\n⚠ {0} Nr. {1}", Uprise.Core.Bauteil.ArtName(e.Art), e.TeilId)));

    /// <param name="mitStelle">Nach „Statik-Grundlagen“ (im Sandkasten immer): welches Teil wie stark ueberlastet waere.</param>
    public void Anbieten(Raumplan plan, IReadOnlyList<Raumangebot> angebote, Action<Raumangebot> gewaehlt, Action abgebrochen, bool mitStelle = true,
        string material = "Holz", Action<Stuetzenplan>? stuetzenGeaendert = null, string? versorgung = null)
    {
        _gewaehlt = gewaehlt;
        _abgebrochen = abgebrochen;
        var erstes = angebote[0];
        _kopf.Text = T("Raum einrichten: {0} m breit, {1}", erstes.BisM - erstes.VonM, Infotexte.Stockwerk(erstes.Stockwerk));
        bool baubar = angebote.Any(a => a.Moeglich);
        _tragwerk.Text = TragwerkText(angebote.FirstOrDefault(a => a.Moeglich) ?? erstes, material);
        if (baubar && versorgung is not null) _tragwerk.Text += "\n" + versorgung; // Stufe 0.5: „Noch ohne Anschluss“
        // Geht hier gar nichts, steht der Grund rot oben und es gibt keine Stuetzen zum Verschieben (T-03).
        if (baubar) _tragwerk.RemoveThemeColorOverride("font_color");
        else _tragwerk.AddThemeColorOverride("font_color", Gefahr);
        StuetzenZeigen(erstes.Stuetzenplan, baubar ? stuetzenGeaendert : null);
        foreach (var k in _liste.GetChildren()) k.QueueFree();
        _knoepfe.Clear();
        _gruende.Clear();
        foreach (var a in angebote)
        {
            var art = plan.Katalog[a.ArtId];
            string schluessel = Schluessel(a);
            string text = T("{0} · {1} · {2}", Knopfname(a, art.Name), Mass.Euro(a.GesamtEuro), Mass.Bauzeit(a.BauzeitStunden, a.AushaertenTage))
                + (!a.Knapp ? "" : mitStelle && a.Stellen.Count > 0
                    ? T("  ⚠ Hohe Belastung: {0}", Uprise.Core.Bauteil.ArtName(a.Stellen[0].Art))
                    : T("  ⚠ Das wird knapp"));
            string tipp = (a.Einbauliste.Count == 0 || EinbauWirkung is null ? "" : string.Join("\n", a.Einbauliste.Select(e => EinbauName?.Invoke(e) + ": " + EinbauWirkung(e).Replace("\n", " · "))) + "\n")
                + (a.Grund ?? T("Ausbau {0}, Tragwerk {1}. Ab {2} m breit, Last {3:0} kg je m².",
                Mass.Euro(a.AusbauEuro), Mass.Euro(a.TragwerkEuro), art.MinBreiteM, art.NutzlastKgM2)
                + (a.Knapp ? T("\nMit diesem Raum wäre etwas am Tragwerk überlastet. Bauen geht trotzdem.") : "")
                + (a.Knapp && mitStelle ? Engstellen(a) : "")
                + (a.Knapp && !mitStelle ? T("\nWo genau, zeigt die Forschung „Statik-Grundlagen“ (Taste R).") : ""));
            var k = Knopf(text, tipp, () => Waehlen(a));
            k.Disabled = !a.Moeglich;
            k.Alignment = HorizontalAlignment.Left;
            if (a.Knapp) k.AddThemeColorOverride("font_color", Warnung);
            _knoepfe[schluessel] = k;
            _liste.AddChild(k);
            // Gesperrt: der Grund steht klein direkt darunter, nicht nur im Tipp (Norman 09.12.2026, T-38; Leitplanke L13).
            if (!a.Moeglich && a.Grund is { } grund && angebote.Count > 1)
            {
                var zeile = new Label { Text = "   " + grund, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(360, 0) };
                SchriftSetzen(zeile, 12);
                zeile.AddThemeColorOverride("font_color", Textblass);
                _gruende[schluessel] = zeile;
                _liste.AddChild(zeile);
            }
        }
        Visible = true;
    }

    /// <summary>Technikraum in mehreren Ausstattungen (Bauplan 0.8): Schlüssel „technikraum+generator+wassertank“.</summary>
    internal static string Schluessel(Raumangebot a) => string.Join("+", a.Einbauliste.Prepend(a.ArtId));

    /// <summary>Einbauten-Namen für Knopf und Meldung, z. B. „Technikraum mit Generator + Wassertank“.</summary>
    public Func<string, string>? EinbauName { get; set; }

    /// <summary>Was ein Einbau bringt und kostet (T-166).</summary>
    public Func<string, string>? EinbauWirkung { get; set; }

    private string Knopfname(Raumangebot a, string artName) => a.Einbauliste.Count == 0
        ? artName + (a.ArtId == Uprise.Core.Welt.Einbauplan.Technikraum ? T(" (leer)") : "")
        : T("{0} mit {1}", artName, string.Join(" + ", a.Einbauliste.Select(e => EinbauName?.Invoke(e) ?? e)));

    private static string TragwerkText(Raumangebot a, string material)
    {
        if (!a.Moeglich) return a.Grund ?? "";
        int stuetzen = a.NeueTeile.Count(t => t.Art == Uprise.Core.BauteilArt.Stuetze);
        int traeger = a.NeueTeile.Count(t => t.Art == Uprise.Core.BauteilArt.Traeger);
        int decken = a.NeueTeile.Count(t => t.Art == Uprise.Core.BauteilArt.Decke);
        string teile = string.Join(", ", new[]
        {
            stuetzen == 0 ? null : stuetzen == 1 ? T("1 Stütze") : T("{0} Stützen", stuetzen),
            traeger == 0 ? null : traeger == 1 ? T("1 Kragträger") : T("{0} Kragträger", traeger),
            decken == 0 ? null : decken == 1 ? T("1 Decke") : T("{0} Decken", decken),
        }.Where(t => t is not null));
        string neu = a.NeueTeile.Count == 0 ? T("Tragwerk: alles schon da")
            : T("Tragwerk aus {0} neu: {1} ({2}, {3})", material, teile, Mass.Euro(a.TragwerkEuro), Mass.Gewicht(a.GewichtKg));
        int n = a.MitgenutzteTeile.Count;
        string mit = n == 0 ? "" : n == 1 ? T("\n1 vorhandenes Teil mitgenutzt, spart {0}", Mass.Euro(a.GespartEuro))
            : T("\n{0} vorhandene Teile mitgenutzt, spart {1}", n, Mass.Euro(a.GespartEuro));
        string ueberstand = (a.UeberstandM > Uprise.Core.Tragpruefung.KragarmMeter ? T("\nÜberstand: {0:0.#} m ragen frei hinaus, das hält.", a.UeberstandM) : "")
            + (a.Hinweis is null ? "" : "\n⚠ " + a.Hinweis.Replace(". ", ".\n"));
        return neu + mit + ueberstand + T("\nMaterial: unten im Baumenü wählen.");
    }

    /// <summary>Je Stuetze eine Zeile „Stütze bei 2 m  ◀ ▶ ✕“ (Meter ab der linken Raumkante), dazu „+ Stütze“ und „Standard“.</summary>
    private void StuetzenZeigen(Stuetzenplan plan, Action<Stuetzenplan>? geaendert)
    {
        foreach (var k in _stuetzen.GetChildren()) k.QueueFree();
        _dazuKnopf = null;
        _stuetzen.Visible = geaendert is not null;
        if (geaendert is null) return;
        void Knopfzeile(HBoxContainer zeile, string text, string tipp, Stuetzenplan? neu)
        {
            var k = Knopf(text, tipp, () => { if (neu is not null) geaendert(neu); });
            k.Disabled = neu is null;
            zeile.AddChild(k);
        }
        for (int i = 0; i < plan.Positionen.Count; i++)
        {
            var zeile = new HBoxContainer();
            zeile.AddChild(new Label { Text = T("Stütze bei {0} m", plan.Positionen[i] - plan.VonM), CustomMinimumSize = new Vector2(130, 0) });
            Knopfzeile(zeile, "◀", T("1 m nach links"), plan.Verschieben(i, -1));
            Knopfzeile(zeile, "▶", T("1 m nach rechts"), plan.Verschieben(i, 1));
            Knopfzeile(zeile, "✕", T("Stütze weglassen (mindestens 2 bleiben)"), plan.Entfernen(i));
            _stuetzen.AddChild(zeile);
        }
        var unten = new HBoxContainer();
        Knopfzeile(unten, T("+ Stütze"), T("Zusätzliche Stütze in die größte Lücke: kürzere Decke, trägt mehr, kostet mehr"), plan.Dazu());
        _dazuKnopf = (Button)unten.GetChild(0);
        Knopfzeile(unten, T("Standard"), T("Stützen wieder an beide Ecken"), plan.IstStandard ? null : Stuetzenplan.Standard(plan.VonM, plan.BisM));
        _stuetzen.AddChild(unten);
    }

    public void Schliessen()
    {
        if (!Visible) return;
        Visible = false;
        _abgebrochen?.Invoke();
    }

    /// <summary>Geht die Ausgabe nicht (zu wenig Geld), bleibt das Fenster offen (Norman 11.12.2026, T-112).</summary>
    public Func<Raumangebot, string?>? GeldPruefen { get; set; }

    /// <summary>Zu wenig Geld: Grund, damit Werkzeug und Ansicht den Rahmen blinken lassen.</summary>
    public Action<string>? GeldFehlt { get; set; }

    private void Waehlen(Raumangebot a)
    {
        if (GeldPruefen?.Invoke(a) is { } grund)
        {
            if (_knoepfe.TryGetValue(Schluessel(a), out var k))
            {
                var blinken = k.CreateTween().SetLoops(3);
                blinken.TweenProperty(k, "modulate", new Color(1, 0.35f, 0.3f), 0.12);
                blinken.TweenProperty(k, "modulate", Colors.White, 0.12);
            }
            GeldFehlt?.Invoke(grund);
            return;
        }
        Visible = false;
        _gewaehlt?.Invoke(a);
    }

    /// <summary>Fuer die Eingabeprobe.</summary>
    internal Vector2 KnopfMitte(string artId) => _knoepfe[artId].GetGlobalRect().GetCenter();

    internal bool Gesperrt(string artId) => _knoepfe[artId].Disabled;

    internal IEnumerable<string> Arten => _knoepfe.Keys;

    /// <summary>Grund unter einer gesperrten Stufe (leer, wenn sie geht).</summary>
    internal string GrundText(string artId) => _gruende.TryGetValue(artId, out var l) ? l.Text.Trim() : "";

    internal string TragwerkZeile => _tragwerk.Text;

    internal Vector2 StuetzeDazuMitte => _dazuKnopf!.GetGlobalRect().GetCenter();
}
