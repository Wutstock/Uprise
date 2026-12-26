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
    public const int UebersichtReiter = 0, FinanzenReiter = 1, BerichteReiter = 2, PersonalReiter = 3, PreiseReiter = 4, DienstleisterReiter = 5, TurmReiter = 6, GrafikReiter = 7, InventarReiter = 8;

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
    private List<Bericht>? _gezeigteBerichte;
    private readonly VBoxContainer _probleme = new();
    private readonly List<Button> _sprungKnoepfe = new();

    /// <summary>„Zur Stelle“ bei einem Problem (Meter); die Verwaltung schliesst sich dabei.</summary>
    public event Action<double, double>? ZurStelle;

    /// <summary>Reiter Personal (Teil F).</summary>
    internal Personalseite Personal { get; } = new();

    internal Preisseite Preise { get; } = new();

    internal Dienstleisterseite Dienstleister { get; } = new();

    /// <summary>Reiter Turm: Rohdaten, Bestwerte, Meilensteine (T-71).</summary>
    internal Turmseite Turm { get; } = new();

    /// <summary>Unterreiter „Konten“ unter Finanzen (R28-2).</summary>
    internal Kontenseite Konten { get; } = new();

    /// <summary>Unterreiter unter Finanzen: Überblick und Konten.</summary>
    private readonly TabContainer _finanzReiter = new() { Name = T("Finanzen") };

    /// <summary>Reiter Grafiken: Finanzen, Gäste, Personal (T-92).</summary>
    internal Grafikseite Grafiken { get; } = new();

    /// <summary>Reiter Inventar: behaltene Funde (Norman 22.12.2026).</summary>
    internal Inventarseite Inventar { get; } = new();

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
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(800, 560) };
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

        var finanzen = Seite(T("Überblick"), _finanzen);
        var kredit = Zeile(6);
        _aufnehmen = Knopf(T("+{0} Kredit", Mass.Euro(KreditSchritt)), T("Geld von der Bank leihen. Zinsen am Ende jeder Jahreszeit."), () => KreditGewuenscht?.Invoke(KreditSchritt));
        _tilgen = Knopf(T("{0} tilgen", Mass.Euro(KreditSchritt)), T("Einen Teil des Kredits zurückzahlen"), () => KreditGewuenscht?.Invoke(-KreditSchritt));
        _allesTilgen = Knopf(T("Alles tilgen"), T("Den ganzen Kredit zurückzahlen"), () => KreditGewuenscht?.Invoke(-double.MaxValue));
        kredit.AddChild(_aufnehmen);
        kredit.AddChild(_tilgen);
        kredit.AddChild(_allesTilgen);
        finanzen.AddChild(kredit);
        _finanzReiter.AddChild(finanzen);
        _finanzReiter.AddChild(Konten);
        _reiter.AddChild(_finanzReiter);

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
        _reiter.AddChild(Turm);
        _reiter.AddChild(Grafiken);
        _reiter.AddChild(Inventar);
        _reiter.TabChanged += _ => Auffrischen();
    }

    public int Reiter => _reiter.CurrentTab;

    /// <summary>Für Probefoto und Eingabeprobe: Finanzen → Konten.</summary>
    internal void KontenZeigen()
    {
        _reiter.CurrentTab = FinanzenReiter;
        _finanzReiter.CurrentTab = 1;
    }

    public void Oeffnen(Spielwelt welt, int reiter)
    {
        _welt = welt;
        _reiter.CurrentTab = reiter;
        Visible = true;
        Auffrischen();
    }

    public void Schliessen() => Visible = false;

    /// <summary>
    /// Den sichtbaren Reiter neu schreiben (nach Buchungen); nur wenn offen. Die anderen Reiter füllen sich beim
    /// Umschalten, sonst schriebe jede Buchung alle neun neu.
    /// </summary>
    public void Auffrischen()
    {
        if (!Visible || _welt is null) return;
        switch (Reiter)
        {
            case UebersichtReiter:
                _uebersicht.Text = Stilthema.Farben(UebersichtText(_welt));
                ProblemeFuellen(_welt);
                break;
            case FinanzenReiter: FinanzenFuellen(_welt); break;
            case BerichteReiter: BerichteFuellen(_welt.Berichte); break;
            case PersonalReiter: Personal.Fuellen(_welt); break;
            case PreiseReiter: Preise.Fuellen(_welt); break;
            case DienstleisterReiter: Dienstleister.Fuellen(_welt); break;
            case TurmReiter: Turm.Fuellen(_welt); break;
            case GrafikReiter: Grafiken.Fuellen(_welt); break;
            case InventarReiter: Inventar.Fuellen(_welt); break;
        }
    }

    private void FinanzenFuellen(Spielwelt w)
    {
        _finanzen.Text = Stilthema.Farben(FinanzenText(w));
        Konten.Fuellen(w);
        _aufnehmen.Disabled = w.Kredit.Frei < KreditSchritt;
        _tilgen.Disabled = w.Kredit.Schuld <= 0;
        _allesTilgen.Disabled = w.Kredit.Schuld <= 0;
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
        // Gewinn- und Verlustrechnung im Buchhaltungsstil (Norman 09.12.2026, R7-2, T-48): links Erträge, rechts Aufwendungen.
        var guv = Gewinnrechnung.Erstellen(w.Kasse, ab, k.Tag);
        t.AppendLine(T("[b]Gewinn- und Verlustrechnung[/b]   [color=#9aa](diese Jahreszeit, Tag {0} bis heute)[/color]", ab));
        t.Append(GuvTabelle(guv));
        t.AppendLine(T("Betriebsergebnis (ohne Bau und Forschung): {0}", Farbig(guv.Betriebsergebnis, Mass.EuroVorzeichen(guv.Betriebsergebnis))));
        t.AppendLine(T("[b]Ergebnis: {0}[/b]", Farbig(guv.Ergebnis, Mass.EuroVorzeichen(guv.Ergebnis))));
        if (gestern >= 1)
        {
            var g = Gewinnrechnung.Erstellen(w.Kasse, gestern, gestern);
            t.AppendLine(T("[color=#9aa]Gestern: Erträge {0} · Aufwendungen {1} · Ergebnis {2}[/color]",
                Mass.Euro(g.SummeErtraege), Mass.Euro(g.SummeAufwendungen), Mass.EuroVorzeichen(g.Ergebnis)));
        }
        t.AppendLine();
        t.AppendLine(T("[color=#9aa]Bilanz mit Gebäude und alle Unterkonten: Unterreiter „Konten“ oben.[/color]"));
        t.AppendLine(T("[color=#9aa]Zimmer, Imbiss, Löhne und laufende Kosten werden alle 4 Stunden gebucht.[/color]"));
        t.AppendLine();
        t.AppendLine(T("[b]Kredit[/b]"));
        t.AppendLine(T("Schuld {0} · frei {1} · Zinsen {2} je Jahreszeit (nächste: {3})",
            Mass.Euro(w.Kredit.Schuld), Mass.Euro(w.Kredit.Frei), Mass.Prozent(w.Schwierigkeit.ZinsenJeJahreszeit),
            Mass.Euro(w.Kredit.Schuld * w.Schwierigkeit.ZinsenJeJahreszeit)));
        t.AppendLine(T("Tilgen geht jederzeit, eine Pflichtrate gibt es nicht."));
        if (w.Kasse.ImMinus) t.AppendLine(Pleitezeile(w));
        return t.ToString();
    }

    /// <summary>Zwei Spalten: Erträge grün links, Aufwendungen rot rechts, darunter die Summen.</summary>
    private static string GuvTabelle(Gewinnrechnung guv)
    {
        var t = new System.Text.StringBuilder("[table=2]");
        t.Append(Zelle(T("[b]Erträge[/b]"))).Append(Zelle(T("[b]Aufwendungen[/b]")));
        int n = Math.Max(1, Math.Max(guv.Ertraege.Count, guv.Aufwendungen.Count));
        for (int i = 0; i < n; i++)
        {
            t.Append(Zelle(i < guv.Ertraege.Count ? Posten(guv.Ertraege[i], "c8f0c0") : i == 0 ? T("– noch keine –") : ""));
            t.Append(Zelle(i < guv.Aufwendungen.Count ? Posten(guv.Aufwendungen[i], "ff8a7a") : i == 0 ? T("– noch keine –") : ""));
        }
        t.Append(Zelle(T("[b]Summe: [color=#c8f0c0]{0}[/color][/b]", Mass.Euro(guv.SummeErtraege))));
        t.Append(Zelle(T("[b]Summe: [color=#ff8a7a]{0}[/color][/b]", Mass.Euro(guv.SummeAufwendungen))));
        return t.Append("[/table]\n").ToString();
    }

    private static string Posten(GuvPosten p, string farbe) => $"{p.Name}: [color=#{farbe}]{Mass.Euro(p.Euro)}[/color]";

    private static string Zelle(string inhalt) => $"[cell padding=0,0,24,2]{inhalt}[/cell]";

    private static string Pleitezeile(Spielwelt w) => w.Pleite.OhnePleite
        ? T("[color=#ffd27a]Im Minus: Bauaufträge gehen erst wieder mit Geld.[/color]")
        : T("[color=#ff8a7a]Im Minus seit {0} Tagen: noch {1} Tage bis zur Pleite.[/color]", w.Pleite.TageImMinus, w.Pleite.RestTage);

    private void BerichteFuellen(Berichtswesen berichte)
    {
        // Die Berichte selbst vergleichen, nicht nur ihre Zahl: Ein anderer Spielstand kann gleich viele haben.
        if (_gezeigteBerichte is not null && _gezeigteBerichte.SequenceEqual(berichte.Archiv)) return;
        _gezeigteBerichte = berichte.Archiv.ToList();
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
        _bericht.Text = Stilthema.Farben(BerichtText(b, _welt.Berichte.Vorher(b)));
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
        kopf.AddThemeColorOverride("font_color", liste.Count == 0 ? Gut : Warnung);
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
