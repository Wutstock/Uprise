using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Statik;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Infofenster zum ausgewaehlten Bauteil oder Raum, in Alltagssprache (Bauplan 0.2, Emre E-04/E-06). „Anheften“
/// (UI-Konzept 5) legt eine Kopie hin, die offen bleibt, waehrend man weiterklickt; so lassen sich zwei Dinge vergleichen.
/// Seit Normans Test (T-05, 09.12.2026): oeffnet sich schraeg ueber dem Ding, hat ein „×“ und laesst sich an der
/// Kopfzeile verschieben. Wann es zugeht (Klick daneben), entscheidet die Hauptszene.
/// </summary>
public partial class Infofenster : PanelContainer
{
    private readonly Label _text = new();
    private readonly Button _reparieren;

    /// <summary>Bei Raeumen: Reiter Ueberblick, Bau, Geld (UI-Konzept 5). Geld erst im Motel (U3).</summary>
    /// <summary>Feste Breite der Reiter: Ohne sie rechnet der Zeilenumbruch mit 1 Pixel Breite und das Fenster wird riesig hoch.</summary>
    private const float ReiterBreite = 420;

    /// <summary>ClipTabs aus: mit fuenf Reitern (Stufe 0.5) waechst das Fenster lieber etwas, als einen Reiter zu verstecken.</summary>
    private readonly TabContainer _reiter = new() { Visible = false, ClipTabs = false, CustomMinimumSize = new Vector2(ReiterBreite, 0) };
    private readonly Label _ueberblick = new() { Name = T("Überblick"), AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(ReiterBreite, 0) };
    private readonly Label _bau = new() { Name = T("Bau"), AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(ReiterBreite, 0) };
    private readonly Bilanzkarte _geld = new(T("Geld"), ReiterBreite);
    /// <summary>Rot/gruen je Beduerfnis (T-47), daher BBCode.</summary>
    private readonly Bilanzkarte _zufrieden = new(T("Zufriedenheit"), ReiterBreite);

    /// <summary>Strom, Wasser, Waerme des Raums (Bauplan 0.5, Abschnitt 9).</summary>
    private readonly Label _versorgung = new() { Name = T("Versorgung"), AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(ReiterBreite, 0) };

    public const int UeberblickReiter = 0, BauReiter = 1, GeldReiter = 2, ZufriedenReiter = 3, VersorgungReiter = 4, PersonalReiter = 5, AusstellungReiter = 6;

    /// <summary>Reiter „Personal“ im Serviceraum (Normans Test 0.9, T-192).</summary>
    internal Personalreiter Personal { get; } = new(ReiterBreite);

    /// <summary>Reiter „Ausstellung“ in Vitrine und Ausstellungsraum (Norman 22.12.2026).</summary>
    internal Ausstellungsreiter Ausstellung { get; } = new(ReiterBreite);

    public event Action? AbreissenGedrueckt;
    public event Action? ReparierenGedrueckt;

    /// <summary>Knopf „Einbauen / Aufrüsten…“ (T-170, Normans Test 0.8): öffnet die Liste der Einbauten.</summary>
    public event Action<Vector2>? EinbauenGedrueckt;
    public event Action? AnheftenGedrueckt;

    /// <summary>„×“ am nicht angehefteten Fenster: Auswahl aufheben.</summary>
    public event Action? SchliessenGedrueckt;

    /// <summary>Abstand zu Statusleiste oben und Hauptleiste unten (Bildschirmpixel).</summary>
    private const float RandOben = 56, RandUnten = 64, Rand = 12, Abstand = 16;

    private bool _ziehen;

    /// <summary>Angeheftete Kopie: Stand beim Anheften, nur „×“ zum Schliessen, keine Knoepfe zum Bauen.</summary>
    public bool Angeheftet { get; }

    public Infofenster() : this(false) { }

    private readonly Label _titel;
    private readonly string _kopfText;

    /// <summary>Kopfzeile „Info · Zimmer Komfort“, damit man immer weiß, was offen ist (Norman 10.12.2026, T-60).</summary>
    private void TitelSetzen(string? name) => _titel.Text = name is null ? _kopfText : _kopfText + " · " + name;

    internal string Titel => _titel.Text;

    public Infofenster(bool angeheftet)
    {
        Angeheftet = angeheftet;
        Gestalten(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        Position = new Vector2(Rand, 152);
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        var kopf = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop, TooltipText = T("Zum Verschieben hier ziehen") };
        kopf.GuiInput += KopfZiehen;
        _kopfText = angeheftet ? T("⠿ angeheftet") : T("⠿ Info");
        _titel = new Label { Text = _kopfText, MouseFilter = MouseFilterEnum.Pass };
        kopf.AddChild(_titel);
        kopf.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass });
        if (angeheftet)
            kopf.AddChild(Knopf("×", T("Angeheftetes Fenster schließen"), () => Visible = false));
        else
        {
            _anheften = Knopf(T("Anheften"), T("Fenster bleibt offen. Dann etwas anderes anklicken, um beides zu vergleichen."),
                () => AnheftenGedrueckt?.Invoke());
            kopf.AddChild(_anheften);
            _schliessen = Knopf("×", T("Schließen (oder einfach daneben klicken)"), () => SchliessenGedrueckt?.Invoke());
            kopf.AddChild(_schliessen);
        }
        spalte.AddChild(kopf);
        spalte.AddChild(_text);
        _reiter.AddChild(_ueberblick);
        _reiter.AddChild(_bau);
        _reiter.AddChild(_geld);
        _reiter.AddChild(_zufrieden);
        _reiter.AddChild(_versorgung);
        _reiter.AddChild(Personal);
        _reiter.AddChild(Ausstellung);
        _reiter.SetTabHidden(AusstellungReiter, true);
        spalte.AddChild(_reiter);
        _reparieren = Knopf("", T("Auf 100 % reparieren lassen (1 % Zustand kostet 0,5 % des Baupreises)"), () => ReparierenGedrueckt?.Invoke());
        _einbauen = Knopf("", T("Geräte einbauen oder Teile aufrüsten: was es bringt und kostet, steht im Tipp jedes Eintrags."),
            () => EinbauenGedrueckt?.Invoke(_einbauen!.GetGlobalRect().Position + new Vector2(0, _einbauen.Size.Y)));
        _einbauen.Visible = false;
        if (angeheftet) return;
        spalte.AddChild(_einbauen);
        spalte.AddChild(_reparieren);
        spalte.AddChild(Knopf(T("Abreißen (Entf)"), T("Dieses Bauteil abreißen"), () => AbreissenGedrueckt?.Invoke()));
    }

    private readonly Button? _anheften;
    private readonly Button? _schliessen;

    internal Vector2 AnheftenMitte => _anheften!.GetGlobalRect().GetCenter();
    internal Vector2 SchliessenMitte => _schliessen!.GetGlobalRect().GetCenter();

    /// <summary>Fenster an der Kopfzeile mit gedrueckter linker Maustaste verschieben; bleibt im Bild.</summary>
    private void KopfZiehen(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } knopf) _ziehen = knopf.Pressed;
        else if (e is InputEventMouseMotion bewegung && _ziehen) Position = ImBild(Position + bewegung.Relative, Size);
        else return;
        AcceptEvent();
    }

    /// <summary>Schraeg ueber dem Ding oeffnen (<paramref name="ziel"/> in Bildschirmpixeln), sonst darunter; nie ueber
    /// <paramref name="meiden"/> (angeheftetes Fenster) und nie aus dem Bild (T-05).</summary>
    public void Platzieren(Rect2 ziel, Rect2? meiden = null)
    {
        Size = Vector2.Zero;
        var g = GetCombinedMinimumSize();
        var pos = new Vector2(ziel.Position.X + ziel.Size.X * 0.6f, ziel.Position.Y - g.Y - Abstand);
        if (pos.Y < RandOben) pos.Y = ziel.End.Y + Abstand;
        Position = ImBild(pos, g);
        if (meiden is { } m && new Rect2(Position, g).Intersects(m)) Daneben(m, ziel.GetCenter().X);
    }

    /// <summary>Neben <paramref name="m"/>: auf der Seite, die Platz hat und naeher an <paramref name="nahX"/> liegt.</summary>
    public void Daneben(Rect2 m, float? nahX = null)
    {
        var g = GetCombinedMinimumSize();
        var rechts = ImBild(new Vector2(m.End.X + Rand, Position.Y), g);
        var links = ImBild(new Vector2(m.Position.X - g.X - Rand, Position.Y), g);
        bool rechtsFrei = rechts.X >= m.End.X, linksFrei = links.X + g.X <= m.Position.X;
        float ziel = nahX ?? m.End.X;
        bool nimmLinks = linksFrei && (!rechtsFrei || Math.Abs(links.X + g.X / 2 - ziel) < Math.Abs(rechts.X + g.X / 2 - ziel));
        Position = nimmLinks ? links : rechts;
    }

    private Vector2 ImBild(Vector2 pos, Vector2 groesse)
    {
        var bild = GetViewportRect().Size;
        return new Vector2(Math.Clamp(pos.X, Rand, Math.Max(Rand, bild.X - groesse.X - Rand)),
            Math.Clamp(pos.Y, RandOben, Math.Max(RandOben, bild.Y - groesse.Y - RandUnten)));
    }

    /// <summary>Inhalt eines anderen Infofensters uebernehmen (fuers Anheften), samt gewaehltem Reiter.</summary>
    public void Uebernehmen(Infofenster quelle)
    {
        _text.Text = quelle._text.Text;
        _text.Visible = quelle._text.Visible;
        _reiter.Visible = quelle._reiter.Visible;
        _ueberblick.Text = quelle._ueberblick.Text;
        _bau.Text = quelle._bau.Text;
        _geld.Setzen(quelle._geld.Inhalt);
        _zufrieden.Setzen(quelle._zufrieden.Inhalt);
        _versorgung.Text = quelle._versorgung.Text;
        _reiter.SetTabHidden(GeldReiter, quelle._reiter.IsTabHidden(GeldReiter));
        _reiter.SetTabHidden(VersorgungReiter, quelle._reiter.IsTabHidden(VersorgungReiter));
        _reiter.SetTabHidden(ZufriedenReiter, quelle._reiter.IsTabHidden(ZufriedenReiter));
        _reiter.SetTabHidden(PersonalReiter, true); // das angeheftete Fenster zeigt kein Personal (Knöpfe gehören zum offenen)
        _reiter.CurrentTab = quelle._reiter.CurrentTab;
        Size = Vector2.Zero;
        Position = quelle.Position;
        Visible = true;
    }

    internal string Text => _text.Visible ? _text.Text : ReiterText(Reiter);

    /// <summary>Knopf „Reparieren“ mit Preis; null = nichts zu reparieren.</summary>
    public void Reparatur(double? euro)
    {
        _reparieren.Visible = euro is > 0.005;
        if (euro is { } e) _reparieren.Text = T("Reparieren ({0})", Mass.Euro(e));
    }

    private readonly Button? _einbauen;

    /// <summary>Knopf „Einbauen / Aufrüsten…“ mit Text; null = ausblenden.</summary>
    public void Einbauten(string? text)
    {
        if (_einbauen is null) return;
        _einbauen.Visible = text is not null;
        if (text is not null) _einbauen.Text = text;
    }

    internal Vector2 EinbauenMitte => _einbauen!.GetGlobalRect().GetCenter();

    internal Vector2 ReparierenMitte => _reparieren.GetGlobalRect().GetCenter();

    /// <summary>Fertiger Text (z. B. zu einem Raum, <see cref="Infotexte.Raum"/>).</summary>
    public void ZeigeText(string text)
    {
        TitelSetzen(null);
        Visible = true;
        _reiter.Visible = false;
        _text.Visible = true;
        _text.Text = text;
    }

    /// <summary>Raum mit Reitern; <paramref name="geld"/>, <paramref name="zufrieden"/> bzw. <paramref name="versorgung"/> null = Reiter ausblenden.</summary>
    public void ZeigeRaum(string ueberblick, string bau, Bilanz? geld, Bilanz? zufrieden = null, string? versorgung = null,
        string? name = null, Uprise.Core.Belegschaft.Besetzung? personal = null, Uprise.Core.Belegschaft.Personalregeln? regeln = null)
    {
        TitelSetzen(name);
        if (regeln is not null) Personal.Setzen(personal, regeln);
        _reiter.SetTabHidden(PersonalReiter, personal is null);
        if (personal is null && _reiter.CurrentTab == PersonalReiter) _reiter.CurrentTab = UeberblickReiter;
        // Fehlt Personal, steht „Personal ⚠“ auf dem Reiter, damit man es sieht, ohne ihn zu öffnen.
        _reiter.SetTabTitle(PersonalReiter, personal is { Fehlen: > 0 } ? T("Personal ⚠") : T("Personal"));
        _versorgung.Text = versorgung ?? "";
        _reiter.SetTabHidden(VersorgungReiter, versorgung is null);
        if (versorgung is null && _reiter.CurrentTab == VersorgungReiter) _reiter.CurrentTab = UeberblickReiter;
        Visible = true;
        _text.Visible = false;
        _reiter.Visible = true;
        _ueberblick.Text = ueberblick;
        _bau.Text = bau;
        _geld.Setzen(geld);
        _zufrieden.Setzen(zufrieden);
        _reiter.SetTabHidden(GeldReiter, geld is null);
        _reiter.SetTabHidden(ZufriedenReiter, zufrieden is null);
        if ((geld is null && _reiter.CurrentTab == GeldReiter) || (zufrieden is null && _reiter.CurrentTab == ZufriedenReiter))
            _reiter.CurrentTab = UeberblickReiter;
    }

    /// <summary>Plätze für Funde zeigen (nach <see cref="ZeigeRaum"/>); ohne Plätze bleibt der Reiter verborgen.</summary>
    public void ZeigeAusstellung(Uprise.Core.Welt.Fundbuero? buero, Uprise.Core.Welt.Raum? raum)
    {
        bool zeigen = buero is not null && raum is not null && buero.PlaetzeIn(raum) > 0 && !Angeheftet;
        Ausstellung.Setzen(zeigen ? buero : null, zeigen ? raum : null);
        _reiter.SetTabHidden(AusstellungReiter, !zeigen);
        if (!zeigen && _reiter.CurrentTab == AusstellungReiter) _reiter.CurrentTab = UeberblickReiter;
        if (zeigen) _reiter.SetTabTitle(AusstellungReiter, buero!.PlaetzeVon(raum!).Any(f => f is null) ? T("Ausstellung +") : T("Ausstellung"));
    }

    internal int Reiter { get => _reiter.CurrentTab; set => _reiter.CurrentTab = value; }

    internal string ReiterText(int reiter) => reiter switch
    {
        BauReiter => _bau.Text, GeldReiter => _geld.Text, ZufriedenReiter => _zufrieden.Text, VersorgungReiter => _versorgung.Text, _ => _ueberblick.Text,
    };

    internal Vector2 ReiterMitte(int reiter) => _reiter.GetTabBar().GetTabRect(reiter).GetCenter() + _reiter.GetTabBar().GlobalPosition;

    public void Zeigen(Bauteil? b, Materialkatalog katalog, bool haengt, TeilErgebnis? statik, string? versagen, string? gruendung,
        string? zustand = null)
    {
        Visible = b is not null;
        if (b is null) return;
        TitelSetzen(Bauteil.ArtName(b.Art));
        _reiter.Visible = false;
        _text.Visible = true;
        var k = katalog.Berechne(b);
        _text.Text =
            T("{0} Nr. {1}\n", Bauteil.ArtName(b.Art), b.Id) +
            T("Material: {0}\n", katalog[b.MaterialId].Name) +
            (b.IstFundament ? T("Breite: {0} · Tiefe: {1}\n", Mass.Meter(b.LaengeMeter), Mass.Meter(b.TiefeMeter)) : T("Länge: {0}\n", Mass.Meter(b.LaengeMeter))) +
            T("Von {0} bis {1}\n", b.Start, b.Ende) +
            T("Preis: {0}\n", Mass.Euro(k.PreisEuro)) +
            T("Gewicht: {0}\n", Mass.Gewicht(k.GewichtKg)) +
            T("Bauzeit: {0}\n", Mass.Bauzeit(k.BauzeitStunden, k.AushaertenTage)) +
            (haengt ? T("Hängt in der Luft") : T("Steht sicher")) +
            (zustand is null ? "" : "\n" + zustand) +
            (b.IstFundament ? "" : StatikText(statik)) +
            (versagen is null ? "" : "\n" + versagen) +
            (gruendung is null ? "" : "\n\n" + gruendung);
    }

    /// <summary>Boden unter einem Fundament oder Fuss in Alltagssprache (Bauplan 0.3, Abschnitt 2, Punkt 7; Emre E-06).</summary>
    public static string GruendungText(Gruendung g, bool bodenBekannt, double setzungM)
    {
        string boden = !bodenBekannt ? T("noch unbekannt (Probebohrung machen)")
            : g.Links.Id == g.Rechts.Id ? T("{0} (trägt {1} je m²)", g.Boden.Name, Mass.Tonnen(g.Boden.TraegtKNm2 / Statikrechnung.Erdbeschleunigung))
            : T("links {0}, rechts {1}", g.Links.Name, g.Rechts.Name);
        string wie = g.Anteil switch
        {
            < 0.8 => T("hält"),
            < 1.0 => T("gibt langsam nach"),
            < 1.2 => T("gibt nach"),
            _ => T("gibt stark nach"),
        };
        string sinkt = g.CmJeTag > 0 ? T("Sinkt {0} cm am Tag ein", g.CmJeTag.ToString("0.#", Mass.Deutsch)) : T("Sinkt nicht ein");
        return (g.FundamentId is null ? T("Steht ohne Fundament auf dem Boden.\n") : "") +
            T("Boden: {0}\n", boden) +
            T("Bodendruck: {0} von dem, was der Boden trägt – {1}\n", Mass.Prozent(g.Anteil), wie) +
            T("{0} · bisher {1}", sinkt, Mass.Zentimeter(setzungM));
    }

    /// <summary>Statik in Alltagssprache: Auslastung, Druck oder Zug in Tonnen, Durchbiegung (Emre E-04).</summary>
    private static string StatikText(TeilErgebnis? e)
    {
        if (e is null) return "";
        if (e.AufDemBoden) return T("\n\nStatik: liegt auf dem Boden, trägt nichts.");
        var stufe = BauAnsicht.StufeVon(e.Auslastung) switch
        {
            BauAnsicht.Stufe.Gruen => T("entspannt"),
            BauAnsicht.Stufe.Gelb => T("gut beschäftigt"),
            BauAnsicht.Stufe.Orange => T("am Limit"),
            _ => T("überlastet ⚠"),
        };
        double tonnen = Math.Abs(e.NormalkraftKN) / Statikrechnung.Erdbeschleunigung;
        string kraft = tonnen < 0.05 ? T("Kaum Druck oder Zug")
            : e.NormalkraftKN < 0 ? T("Wird zusammengedrückt mit {0}", Mass.Tonnen(tonnen))
            : T("Wird auseinandergezogen mit {0}", Mass.Tonnen(tonnen));
        string auslastung = e.Riss && e.Auslastung <= 1.0
            ? T("gerissen – Mauerwerk hält keinen Zug aus")
            : $"{Mass.Prozent(e.Auslastung)} – {stufe}";
        return T("\n\nAuslastung: {0}\n", auslastung) +
            $"{kraft}\n" +
            T("Biegt sich durch: {0}", Mass.Zentimeter(e.DurchbiegungM)) +
            (e.Riss ? T("\nDer Riss zählt wie 100 % Überlast.") : "");
    }
}
