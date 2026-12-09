using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Geld;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Verwaltung (UI-Konzept 8; Bauplan 0.4, Abschnitt 14), Taste O: grosses Fenster mit den Reitern Übersicht, Finanzen und
/// Berichte. Das Spiel laeuft weiter (F-UI-03). Preise, Personal und Dienstleister kommen mit den Teilen E und F.
/// Zeigt nur an und meldet Kredit-Wuensche; rechnen tut der Kern.
/// </summary>
public partial class Verwaltung : Control
{
    public const int UebersichtReiter = 0, FinanzenReiter = 1, BerichteReiter = 2, AussenReiter = 3, PersonalReiter = 4;

    /// <summary>Kredit-Knoepfe: so viel auf einmal.</summary>
    public const double KreditSchritt = 1000;

    private readonly TabContainer _reiter = new();
    private readonly RichTextLabel _uebersicht = Textfeld();
    private readonly RichTextLabel _finanzen = Textfeld();
    private readonly RichTextLabel _bericht = Textfeld();
    private readonly OptionButton _berichtWahl = new();
    private readonly RichTextLabel _aussen = Textfeld();
    private readonly Button _haltestelle;
    private readonly Button _stellplaetze;
    private readonly Button _aufnehmen;
    private readonly Button _tilgen;
    private readonly Button _allesTilgen;
    private Spielwelt? _welt;

    /// <summary>Reiter Personal (Teil F).</summary>
    internal Personalseite Personal { get; } = new();

    /// <summary>Betrag &gt; 0 = Kredit aufnehmen, &lt; 0 = tilgen.</summary>
    public event Action<double>? KreditGewuenscht;

    /// <summary>Bushaltestelle bauen oder ausbauen (bis die Karte kommt, Teil G).</summary>
    public event Action? HaltestelleGewuenscht;

    /// <summary>4 Stellplaetze dazubauen.</summary>
    public event Action? StellplaetzeGewuenscht;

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
        titel.AddThemeFontSizeOverride("font_size", 22);
        kopf.AddChild(titel);
        kopf.AddChild(Knopf("✕", T("Schließen (O oder Esc)"), Schliessen));
        spalte.AddChild(kopf);

        _reiter.SizeFlagsVertical = SizeFlags.ExpandFill;
        spalte.AddChild(_reiter);
        _reiter.AddChild(Seite(T("Übersicht"), _uebersicht));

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

        var aussen = Seite(T("Außenanlagen"), _aussen);
        var knoepfe = Zeile(6);
        _haltestelle = Knopf("", T("Busse bringen Gäste, vor allem Rucksacktouristen. Hebt die Anbindung."), () => HaltestelleGewuenscht?.Invoke());
        _stellplaetze = Knopf("", T("Jeder Stellplatz bringt etwa 0,3 Standardgäste am Tag, solange er frei ist."), () => StellplaetzeGewuenscht?.Invoke());
        knoepfe.AddChild(_haltestelle);
        knoepfe.AddChild(_stellplaetze);
        aussen.AddChild(knoepfe);
        _reiter.AddChild(aussen);
        var rollen = new ScrollContainer { Name = T("Personal"), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        Personal.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rollen.AddChild(Personal);
        _reiter.AddChild(rollen);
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
        _finanzen.Text = FinanzenText(_welt);
        _aufnehmen.Disabled = _welt.Kredit.Frei < KreditSchritt;
        _tilgen.Disabled = _welt.Kredit.Schuld <= 0;
        _allesTilgen.Disabled = _welt.Kredit.Schuld <= 0;
        BerichteFuellen(_welt.Berichte);
        var a = _welt.Aussenanlagen;
        _aussen.Text = AussenText(_welt);
        _haltestelle.Text = a.HaltestellePreis is { } hp
            ? (a.HaltestelleStufe == 0 ? T("Bushaltestelle bauen ({0})", Mass.Euro(hp)) : T("Haltestelle Stufe 2 ({0})", Mass.Euro(hp)))
            : T("Haltestelle fertig ausgebaut");
        _haltestelle.Disabled = a.HaltestellePreis is null || a.HaltestelleStufe == 1 && !a.Stufe2Erlaubt;
        _stellplaetze.Text = a.StellplatzPreis is { } sp ? T("+4 Stellplätze ({0})", Mass.Euro(sp)) : T("Parkplatz voll ausgebaut");
        _stellplaetze.Disabled = a.StellplatzPreis is null;
        Personal.Fuellen(_welt);
    }

    internal Vector2 HaltestelleKnopfMitte => _haltestelle.GetGlobalRect().GetCenter();

    private static string AussenText(Spielwelt w)
    {
        var a = w.Aussenanlagen;
        var t = new System.Text.StringBuilder();
        t.AppendLine(T("[color=#9aa]Bis die Karte kommt, baust du Haltestelle und Parkplatz hier.[/color]"));
        t.AppendLine();
        t.AppendLine(a.HaltestelleStufe switch
        {
            0 => T("Bushaltestelle: keine. Ohne sie kommt etwa 1 Gast am Tag zufällig vorbei."),
            1 => T("Bushaltestelle: vorhanden. 4 Busse am Tag (8, 12, 16, 20 Uhr)."),
            _ => T("Bushaltestelle: Stufe 2, überdacht mit Fahrplan. 5 Busse am Tag."),
        });
        if (a.HaltestelleStufe == 1 && !a.Stufe2Erlaubt) t.AppendLine(T("Stufe 2 braucht die Forschung „Haltestelle Stufe 2“."));
        t.AppendLine(T("Parkplatz: {0} von {1} Stellplätzen, {2} gerade belegt.", a.Stellplaetze, a.HoechstensStellplaetze, w.Gaeste.Stellplaetzebelegt));
        t.AppendLine(T("Unterhalt: {0} am Tag.", Mass.Euro(a.UnterhaltJeTag)));
        return t.ToString();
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
        t.AppendLine(T("[font_size=20]Kontostand: {0}[/font_size]", Farbig(w.Kasse.Kontostand, Mass.Euro(w.Kasse.Kontostand))));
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
        t.AppendLine();
        t.AppendLine(T("[color=#9aa]Die dringendsten Probleme mit Sprung-Knopf kommen mit dem Rest der Oberfläche.[/color]"));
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
        t.AppendLine(T("[font_size=18]{0}[/font_size]", Titel(b)));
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

    private static VBoxContainer Seite(string name, Control inhalt)
    {
        var seite = new VBoxContainer { Name = name };
        seite.AddChild(inhalt);
        return seite;
    }
}
