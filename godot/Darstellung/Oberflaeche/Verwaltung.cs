using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Geld;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Verwaltung (UI-Konzept 8; Bauplan 0.4, Abschnitt 14), Taste O: grosses Fenster mit den Reitern Übersicht, Finanzen und
/// Berichte, Personal, Preise und Dienstleister. Das Spiel laeuft weiter (F-UI-03).
/// Zeigt nur an und meldet Kredit-Wuensche; rechnen tut der Kern.
/// </summary>
public partial class Verwaltung : Control
{
    public const int UebersichtReiter = 0, FinanzenReiter = 1, BerichteReiter = 2, PersonalReiter = 3, PreiseReiter = 4, DienstleisterReiter = 5;

    /// <summary>Kredit-Knoepfe: so viel auf einmal.</summary>
    public const double KreditSchritt = 1000;

    private readonly TabContainer _reiter = new();
    private readonly RichTextLabel _uebersicht = Textfeld();
    private readonly RichTextLabel _finanzen = Textfeld();
    private readonly RichTextLabel _bericht = Textfeld();
    private readonly OptionButton _berichtWahl = new();
    private readonly Button _aufnehmen;
    private readonly Button _tilgen;
    private readonly Button _allesTilgen;
    private Spielwelt? _welt;
    private readonly VBoxContainer _probleme = new();
    private readonly List<Button> _sprungKnoepfe = new();

    /// <summary>„Zur Stelle“ bei einem Problem (Meter); die Verwaltung schliesst sich dabei.</summary>
    public event Action<double, double>? ZurStelle;

    /// <summary>Reiter Personal (Teil F).</summary>
    internal Personalseite Personal { get; } = new();

    internal Preisseite Preise { get; } = new();

    internal Dienstleisterseite Dienstleister { get; } = new();

    /// <summary>Betrag &gt; 0 = Kredit aufnehmen, &lt; 0 = tilgen.</summary>
    public event Action<double>? KreditGewuenscht;

    public Verwaltung()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var hintergrund = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
        hintergrund.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(hintergrund);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(640, 460) };
        Gestalten(panel);
        mitte.AddChild(panel);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 8);
        panel.AddChild(spalte);

        var kopf = Zeile(8);
        var titel = new Label { Text = T("Verwaltung"), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        SchriftSetzen(titel, 22);
        kopf.AddChild(titel);
        kopf.AddChild(Knopf("✕", T("Schließen (O oder Esc)"), Schliessen));
        spalte.AddChild(kopf);

        _reiter.SizeFlagsVertical = SizeFlags.ExpandFill;
        spalte.AddChild(_reiter);
        var uebersicht = Seite(T("Übersicht"), _probleme);
        uebersicht.AddChild(_uebersicht);
        _reiter.AddChild(uebersicht);

        var finanzen = Seite(T("Finanzen"), _finanzen);
        var kredit = Zeile(6);
        _aufnehmen = Knopf(T("+{0} Kredit", Mass.Euro(KreditSchritt)), T("Geld von der Bank leihen. Zinsen am Ende jeder Jahreszeit."), () => KreditGewuenscht?.Invoke(KreditSchritt));
        _tilgen = Knopf(T("{0} tilgen", Mass.Euro(KreditSchritt)), T("Einen Teil des Kredits zurückzahlen"), () => KreditGewuenscht?.Invoke(-KreditSchritt));
        _allesTilgen = Knopf(T("Alles tilgen"), T("Den ganzen Kredit zurückzahlen"), () => KreditGewuenscht?.Invoke(-double.MaxValue));
        kredit.AddChild(_aufnehmen);
        kredit.AddChild(_tilgen);
        kredit.AddChild(_allesTilgen);
        finanzen.AddChild(kredit);
        _reiter.AddChild(finanzen);

        var berichte = new VBoxContainer { Name = T("Berichte") };
        _berichtWahl.ItemSelected += _ => ZeigeBericht();
        berichte.AddChild(_berichtWahl);
        berichte.AddChild(_bericht);
        _reiter.AddChild(berichte);

        var rollen = new ScrollContainer { Name = T("Personal"), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        Personal.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rollen.AddChild(Personal);
        _reiter.AddChild(rollen);
        _reiter.AddChild(Preise);
        _reiter.AddChild(Dienstleister);
    }

    public int Reiter => _reiter.CurrentTab;

    public void Oeffnen(Spielwelt welt, int reiter)
    {
        _welt = welt;
        _reiter.CurrentTab = reiter;
        Visible = true;
        Auffrischen();
    }

    public void Schliessen() => Visible = false;

    /// <summary>Inhalt neu schreiben (nach Buchungen); nur wenn offen.</summary>
    public void Auffrischen()
    {
        if (!Visible || _welt is null) return;
        _uebersicht.Text = UebersichtText(_welt);
        ProblemeFuellen(_welt);
        _finanzen.Text = FinanzenText(_welt);
        _aufnehmen.Disabled = _welt.Kredit.Frei < KreditSchritt;
        _tilgen.Disabled = _welt.Kredit.Schuld <= 0;
        _allesTilgen.Disabled = _welt.Kredit.Schuld <= 0;
        BerichteFuellen(_welt.Berichte);
        Personal.Fuellen(_welt);
        Preise.Fuellen(_welt);
        Dienstleister.Fuellen(_welt);
    }

    internal Vector2 KreditKnopfMitte => _aufnehmen.GetGlobalRect().GetCenter();

    internal string Text(int reiter) => reiter switch
    {
        UebersichtReiter => _uebersicht.GetParsedText(),
        FinanzenReiter => _finanzen.GetParsedText(),
        _ => _bericht.GetParsedText(),
    };

    // ---------- Inhalte ----------

    private static string UebersichtText(Spielwelt w)
    {
        int heute = w.Kalender.Tag;
        var t = new System.Text.StringBuilder();
        t.AppendLine(T("[font_size={1}]Kontostand: {0}[/font_size]", Farbig(w.Kasse.Kontostand, Mass.Euro(w.Kasse.Kontostand)), Schrift(20)));
        t.AppendLine(T("Kredit: {0} von {1} Rahmen", Mass.Euro(w.Kredit.Schuld), Mass.Euro(w.Kredit.Rahmen)));
        t.AppendLine(T("Bewertung: {0:0.0} Sterne · Ruf: {1:0.0} · Schwierigkeit: {2}", w.Bewertung.Bewertung, w.Ruf, w.Schwierigkeit.Name));
        t.AppendLine(T("Belegt: {0} von {1} Zimmern · heute eingecheckt: {2}", w.Gaeste.Gaeste.Count, w.Gaeste.ZimmerAnzahl, w.Gaeste.CheckinsHeute));
        if (w.Gaeste.Weitergezogen.Values.Sum() is > 0 and var weg)
            t.AppendLine(T("[color=#ffd27a]Heute weitergezogen: {0} ({1})[/color]", weg,
                string.Join(", ", w.Gaeste.Weitergezogen.Select(x => T("{0}× {1}", x.Value, x.Key)))));
        if (w.Kasse.ImMinus) t.AppendLine(Pleitezeile(w));
        t.AppendLine();
        t.AppendLine(T("[b]Bilanz der letzten Tage[/b]"));
        if (heute == 1) t.AppendLine(T("Noch kein Tag vorbei. Voraussichtlich kostet ein Tag {0} (ohne Gäste).", Mass.Euro(w.Betriebskosten.Tageskosten())));
        for (int tag = heute - 1; tag >= Math.Max(1, heute - 7); tag--)
        {
            double b = w.Kasse.Tagesbilanz(tag);
            t.AppendLine(T("Tag {0}: {1}", tag, Farbig(b, Mass.EuroVorzeichen(b))));
        }
        return t.ToString();
    }

    private static string FinanzenText(Spielwelt w)
    {
        var k = w.Kalender;
        int gestern = k.Tag - 1, ab = k.Tag - k.TagDerJahreszeit + 1;
        var t = new System.Text.StringBuilder();
        t.AppendLine(T("[b]Einnahmen und Ausgaben[/b]   [color=#9aa](gestern · diese Jahreszeit)[/color]"));
        foreach (var g in Enum.GetValues<Buchungsgruppe>().Where(g => g != Buchungsgruppe.Finanzierung))
        {
            double a = gestern >= 1 ? w.Kasse.Summe(gestern, gestern, b => b.Gruppe == g) : 0;
            double s = w.Kasse.Summe(ab, k.Tag, b => b.Gruppe == g);
            if (a == 0 && s == 0) continue;
            t.AppendLine(T("{0}: {1} · {2}", Buchung.GruppenName(g), Farbig(a, Mass.EuroVorzeichen(a)), Farbig(s, Mass.EuroVorzeichen(s))));
        }
        double summe = w.Kasse.Summe(ab, k.Tag, b => b.Gruppe != Buchungsgruppe.Finanzierung);
        t.AppendLine(T("[b]Gewinn diese Jahreszeit: {0}[/b]", Farbig(summe, Mass.EuroVorzeichen(summe))));
        t.AppendLine();
        t.AppendLine(T("[b]Kredit[/b]"));
        t.AppendLine(T("Schuld {0} · frei {1} · Zinsen {2} je Jahreszeit (nächste: {3})",
            Mass.Euro(w.Kredit.Schuld), Mass.Euro(w.Kredit.Frei), Mass.Prozent(w.Schwierigkeit.ZinsenJeJahreszeit),
            Mass.Euro(w.Kredit.Schuld * w.Schwierigkeit.ZinsenJeJahreszeit)));
        t.AppendLine(T("Tilgen geht jederzeit, eine Pflichtrate gibt es nicht."));
        if (w.Kasse.ImMinus) t.AppendLine(Pleitezeile(w));
        return t.ToString();
    }

    private static string Pleitezeile(Spielwelt w) => w.Pleite.OhnePleite
        ? T("[color=#ffd27a]Im Minus: Bauaufträge gehen erst wieder mit Geld.[/color]")
        : T("[color=#ff8a7a]Im Minus seit {0} Tagen: noch {1} Tage bis zur Pleite.[/color]", w.Pleite.TageImMinus, w.Pleite.RestTage);

    private void BerichteFuellen(Berichtswesen berichte)
    {
        int alt = _berichtWahl.ItemCount;
        if (alt == berichte.Archiv.Count) return;
        _berichtWahl.Clear();
        for (int i = berichte.Archiv.Count - 1; i >= 0; i--) _berichtWahl.AddItem(Titel(berichte.Archiv[i]), i);
        if (_berichtWahl.ItemCount > 0) _berichtWahl.Select(0);
        ZeigeBericht();
    }

    private void ZeigeBericht()
    {
        if (_welt is null || _berichtWahl.ItemCount == 0)
        {
            _bericht.Text = T("Noch kein Bericht. Der erste kommt am Ende des Frühlings (nach Tag 7).");
            return;
        }
        var b = _welt.Berichte.Archiv[_berichtWahl.GetSelectedId()];
        _bericht.Text = BerichtText(b, _welt.Berichte.Vorher(b));
    }

    public static string Titel(Bericht b) => b.Jahreszeit is { } j
        ? T("{0}, Jahr {1} (Tag {2}–{3})", Kalender.Name(j), b.Jahr, b.VonTag, b.BisTag)
        : T("Jahresabschluss Jahr {0}", b.Jahr);

    public static string BerichtText(Bericht b, Bericht? vorher)
    {
        var t = new System.Text.StringBuilder();
        t.AppendLine(T("[font_size={1}]{0}[/font_size]", Titel(b), Schrift(18)));
        foreach (var (g, betrag) in b.Summen.Where(s => s.Key != Buchungsgruppe.Finanzierung).OrderByDescending(s => s.Value))
        {
            string vergleich = vorher is null ? "" : T("   [color=#9aa](vorher {0})[/color]", Mass.EuroVorzeichen(vorher.Summen.GetValueOrDefault(g)));
            t.AppendLine(T("{0}: {1}", Buchung.GruppenName(g), Farbig(betrag, Mass.EuroVorzeichen(betrag))) + vergleich);
        }
        t.AppendLine(T("Einnahmen {0} · Ausgaben {1}", Mass.Euro(b.Einnahmen), Mass.Euro(b.Ausgaben)));
        string gewinnVorher = vorher is null ? "" : T("   [color=#9aa](vorher {0})[/color]", Mass.EuroVorzeichen(vorher.Gewinn));
        t.AppendLine(T("[b]Gewinn: {0}[/b]", Farbig(b.Gewinn, Mass.EuroVorzeichen(b.Gewinn))) + gewinnVorher);
        t.AppendLine(T("Kontostand am Ende: {0} · Kredit: {1}", Mass.Euro(b.Kontostand), Mass.Euro(b.Schuld)));
        if (b.Belegung is { } belegung) t.AppendLine(T("Belegung: {0}", Mass.Prozent(belegung))
            + (vorher?.Belegung is { } vb ? T("   [color=#9aa](vorher {0})[/color]", Mass.Prozent(vb)) : ""));
        if (b.Bewertung is { } sterne) t.AppendLine(T("Bewertung am Ende: {0:0.0} Sterne", sterne)
            + (vorher?.Bewertung is { } vs ? T("   [color=#9aa](vorher {0:0.0})[/color]", vs) : ""));
        return t.ToString();
    }

    private static string Farbig(double wert, string text) =>
        wert < 0 ? $"[color=#ff8a7a]{text}[/color]" : wert > 0 ? $"[color=#c8f0c0]{text}[/color]" : text;

    private static RichTextLabel Textfeld() => new()
    {
        BbcodeEnabled = true,
        FitContent = true,
        ScrollActive = true,
        SizeFlagsVertical = SizeFlags.ExpandFill,
        CustomMinimumSize = new Vector2(600, 300),
    };

    /// <summary>Die 3 dringendsten Probleme oben in der Uebersicht, mit „Zur Stelle“, wo es eine gibt.</summary>
    private void ProblemeFuellen(Spielwelt w)
    {
        foreach (var c in _probleme.GetChildren())
        {
            _probleme.RemoveChild(c);
            c.QueueFree();
        }
        _sprungKnoepfe.Clear();
        var liste = Uprise.Core.Hilfe.Problemliste.Dringendste(w);
        var kopf = new Label { Text = liste.Count == 0 ? T("Keine dringenden Probleme. Weiter so!") : T("Dringendste Probleme:") };
        kopf.AddThemeColorOverride("font_color", liste.Count == 0 ? Okgruen : Warngelb);
        _probleme.AddChild(kopf);
        foreach (var p in liste)
        {
            var zeile = Zeile(8);
            zeile.AddChild(new Label { Text = T("⚠ {0}", p.Text), SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart });
            if (p.XMeter is { } x && p.YMeter is { } y)
            {
                var k = Knopf(T("Zur Stelle"), T("Verwaltung schließen und dorthin springen"), () =>
                {
                    Schliessen();
                    ZurStelle?.Invoke(x, y);
                });
                zeile.AddChild(k);
                _sprungKnoepfe.Add(k);
            }
            _probleme.AddChild(zeile);
        }
    }

    internal IReadOnlyList<Vector2> SprungMitten => _sprungKnoepfe.Select(k => k.GetGlobalRect().GetCenter()).ToList();

    private static VBoxContainer Seite(string name, Control inhalt)
    {
        var seite = new VBoxContainer { Name = name };
        seite.AddChild(inhalt);
        return seite;
    }
}
