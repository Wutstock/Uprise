using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Versorgung;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Hauptleiste unten (UI-Konzept 2 B, 3): die Gruppen des Baumenues (Räume, Tragwerk, Wege, Werkzeuge) stehen seit Norman 22.12.2026
/// als Icons in der <see cref="Seitenleiste"/> rechts (<see cref="Gruppenspalte"/>); hier oben rechts die
/// Knoepfe fuer die anderen Ebenen (Karte, Verwaltung, Forschung; <see cref="Ebenenspalte"/>, auf Wunsch auch rechts); darunter die Eintraege der gewaehlten Gruppe mit Material,
/// Fundamenttiefe bzw. Testlast; ganz unten die Tastenhilfe. Im Sandkasten nur Tragwerk und Werkzeuge, ohne Ebenen-Knoepfe.
/// Baumodus (Norman 09.12.2026, R1-2): Gruppe Räume zeigt gleich die Raumarten; erst Art waehlen, dann Rahmen ziehen.
/// Ein zweiter Klick auf die offene Gruppe schliesst sie: dann ist „Auswahl“ aktiv, ohne Raster.
/// Norman 22.12.2026: Steht die Leiste rechts (Standard), klappen die Einträge in der <see cref="Klappe"/> direkt neben den
/// Icons auf; in den Optionen lässt sich die Leiste nach unten legen (Icons waagerecht, Einträge darüber).
/// </summary>
public partial class Werkzeugleiste : PanelContainer
{
    /// <summary>Gewichte der Testlast in Tonnen (Bauplan 0.2, Abschnitt 2).</summary>
    public static readonly double[] Lastgewichte = { 0.5, 1, 5 };

    private static readonly (Werkzeug Wz, string Name, string Tipp)[] Werkzeuge =
    {
        (Werkzeug.Auswahl, T("Auswahl"), T("Normaler Mauszeiger: Überfahren zeigt die Kurzinfo, Rechtsklick Info und Aktionen")),
        (Werkzeug.Raum, T("Raum"), T("Rahmen auf einem Stockwerk ziehen, dann die Raumart wählen. Oben braucht ein Raum eine Decke darunter.")),
        (Werkzeug.Stuetze, T("Stütze"), T("Senkrecht. Steht auf dem Boden oder auf einem Träger bzw. einer Decke. Rastet auf 25 cm ein.")),
        (Werkzeug.Traeger, T("Träger"), T("Träger = Balken (schmal). Trägt Last und leitet sie zu den Stützen.\nLiegt auf mindestens zwei Stützen oder Wänden. Rastet auf 25 cm ein.")),
        (Werkzeug.Decke, T("Decke/Boden"), T("Decke/Boden = die Fläche, auf der man steht, über die ganze Gebäudetiefe (6 m).\n0,5 m dick, mit Zwischenboden für die Grundversorgung (Leitungen ab Stufe 0.5).\nLiegt auf Trägern, Stützen oder Wänden; Räume brauchen später eine Decke darunter.\nSpringt bevorzugt auf die Stockwerkslinien; die Oberkante ist der Fußboden.")),
        (Werkzeug.Wand, T("Wand"), T("Senkrecht, trennt Räume und kann tragen. Rastet auf 1 m ein.")),
        (Werkzeug.Fundament, T("Fundament"), T("Liegt im Boden und verteilt das Gewicht auf mehr Fläche. Auf der Bodenlinie ziehen:\nBreite = gezogene Länge, Tiefe 1, 2 oder 3 m (rechts wählen). Ein tieferes Fundament reicht in eine bessere Bodenschicht.\nAus Mauerwerk (Stein) oder Stahlbeton.")),
        (Werkzeug.Windverband, T("Windverband"), T("Gekreuzte Stahlstreben, die einen hohen Turm gegen den Wind halten: auf ein Feld zwischen zwei Stützen klicken.\nEin Kreuz je Stockwerk, 120 € je Stück, höchstens 12 m breit. Wind drückt über dem 8. Stockwerk.\nBraucht die Forschung „Hochbau 1“.")),
        (Werkzeug.Testlast, T("Testlast"), T("Sandsäcke zum Ausprobieren: auf einen Träger, eine Decke oder einen Stützenkopf klicken.\nAuf vorhandene Sandsäcke klicken = wieder wegnehmen.")),
        (Werkzeug.Bohrung, T("Probebohrung"), T("Auf den Boden klicken: zeigt die Bodenschichten an dieser Stelle bis 10 m Tiefe.\nIm Motel kostet sie 150 €, im Sandkasten nichts. Wo schon gebohrt wurde, kostet es nichts.")),
        (Werkzeug.Gutachten, T("Bodengutachten"), T("Auf den Boden klicken: Ein Gutachter deckt einen 5 m breiten Streifen bis 15 m Tiefe auf.\nKostet 150 € und braucht die Forschung „Bodengutachten“.")),
        (Werkzeug.Abriss, T("Abriss"), T("Bauteil anklicken und abreißen. Was dann nicht mehr aufliegt, stürzt mit ein (das Spiel fragt vorher).\nAuf Trümmer klicken = wegräumen.")),
        (Werkzeug.Aufwerten, T("Aufwerten"), T("Material wählen, dann ein fertiges Bauteil anklicken: Es wird in diesem Material neu gebaut.\nKosten: neues Teil minus die Hälfte des alten. Die Statik rechnet vorher nach – bricht danach etwas, geht es nicht.\nKabel und Rohre: in der Gruppe „Versorgung“ wählen und die Leitung anklicken.")),
        (Werkzeug.Treppe, T("Treppe"), T("Rahmen ziehen und eine Treppe bauen. Ab dem 1. Stock braucht jedes Stockwerk eine Treppe nach unten.")),
        (Werkzeug.Aufzug, T("Aufzug"), T("Rahmen ziehen (1 m breit) und ein Stück Aufzugsschacht bauen. Stücke genau übereinander bilden einen Schacht über mehrere Stockwerke.\nGäste kommen damit viel schneller nach oben als über die Treppe. Braucht Strom (2 kW) und die Forschung „Aufzug 1“.\nKosten: 300 € je Stockwerk, am Schachtfuß dazu 900 € für Antrieb und Kabine.")),
        (Werkzeug.Flur, T("Flur"), T("Rahmen ziehen und einen Flur bauen: günstiger Durchgang, schon ab 1 m breit. Füllt Lücken zwischen Räumen und Treppe.")),
        (Werkzeug.Stromkabel, T("Stromkabel"), T("Kabel ziehen: waagrecht in einer Decke oder Zwischendecke, senkrecht in einer Wand. Rastet auf 1 m ein.\nEine Decke fasst 4 Leitungen, eine normale Wand nur 1 dünne.")),
        (Werkzeug.Wasserrohr, T("Wasserrohr"), T("Rohr ziehen: waagrecht in einer Decke oder Zwischendecke, senkrecht in einer Wand. Rastet auf 1 m ein.\nEine Decke fasst 4 Leitungen, eine normale Wand nur 1 dünne.")),
        (Werkzeug.Heizungsrohr, T("Heizungsrohr"), T("Rohr vom Heizkessel zu den Räumen ziehen; darin läuft heißes Wasser. Rastet auf 1 m ein und braucht Platz wie ein Wasserrohr.\nBraucht die Forschung „Zentralheizung Öl“, einen Kessel im Technikraum und Heizkörper in den Räumen (Rechtsklick auf den Raum).")),
        (Werkzeug.Installationswand, T("Installationswand"), T("Dicke Wand (0,5 m), anfangs leer, mit Platz für 6 Leitungen. Zwei nebeneinander = 1 m = 12 Leitungen. Wird gezogen wie eine Wand und trägt mit.\nKostet das 1,6-Fache und wiegt das 1,5-Fache einer Wand.\nAb etwa 10 Stockwerken nur aus Stahl: Holz und Stein brechen unter der Last.")),
        (Werkzeug.Zwischendecke, T("Zwischendecke"), T("In einen fertigen Raum klicken: hängt 0,25 m unter der Decke und fasst 6 Leitungen.\nKostet 25 € je Meter Raumbreite.")),
        (Werkzeug.Holzschild, T("Holzschild"), T("An die Außenwand eines Raums im Erdgeschoss klicken: Schild mit dem Hausnamen für 150 €.\n+0,3 Zufallsgäste am Tag, braucht keinen Strom.")),
        (Werkzeug.Leuchtkasten, T("Leuchtkasten"), T("An eine Außenwand klicken: beleuchtetes Schild für 600 €, +0,6 Zufallsgäste am Tag, braucht 0,3 kW.\nBraucht die Forschung „Werbung 1“. Ohne Strom wirkt es nur halb.")),
        (Werkzeug.Neonschrift, T("Neon-Dachschrift"), T("Auf das Dach eines Hauses mit mindestens 2 Stockwerken klicken: Neonschrift für 2.000 €, +1,0 Zufallsgäste am Tag und Ruf +0,1, braucht 1 kW.\nBraucht die Forschung „Werbung 2“. Farbe unten wählen.\nAlle Schilder zusammen bringen höchstens +1,5 Gäste am Tag.")),
        (Werkzeug.Holzofen, T("Holzofen"), T("In einen Raum klicken: Holzofen für 40 € (neue Räume haben ihn schon). Im Herbst und Winter brauchen Zimmer, Rezeption, Bad, Imbiss und Büro Wärme.\nDer Hausmeister legt Holz nach (12 Öfen am Tag).")),
    };

    private static readonly (Baugruppe Gruppe, string Name, string Tipp)[] Gruppen =
    {
        (Baugruppe.Raeume, T("Räume"), T("Zimmer, Rezeption, Bad und mehr: erst die Raumart wählen, dann den Rahmen ziehen")),
        (Baugruppe.Tragwerk, T("Tragwerk"), T("Stützen, Träger, Decken, Wände und Fundamente einzeln bauen")),
        (Baugruppe.Wege, T("Wege"), T("Treppen, Aufzüge und Flure")),
        (Baugruppe.Versorgung, T("Versorgung"), T("Stromkabel, Wasser- und Heizungsrohre, Installationswand, Zwischendecke und Holzofen; Leitungen aufwerten")),
        (Baugruppe.Werkzeuge, T("Werkzeuge"), T("Auswählen, Probebohrung, Bodengutachten, Abriss, Aufwerten")),
        (Baugruppe.Deko, T("Deko"), T("Schilder mit dem Hausnamen: Holzschild, Leuchtkasten und Neon-Dachschrift locken Gäste an")),
    };

    /// <summary>Zu welcher Gruppe ein Werkzeug gehoert.</summary>
    public static Baugruppe GruppeVon(Werkzeug wz) => wz switch
    {
        Werkzeug.Raum => Baugruppe.Raeume,
        Werkzeug.Treppe or Werkzeug.Flur or Werkzeug.Aufzug => Baugruppe.Wege,
        Werkzeug.Stromkabel or Werkzeug.Wasserrohr or Werkzeug.Heizungsrohr or Werkzeug.Installationswand or Werkzeug.Zwischendecke or Werkzeug.Holzofen => Baugruppe.Versorgung,
        Werkzeug.Stuetze or Werkzeug.Traeger or Werkzeug.Decke or Werkzeug.Wand or Werkzeug.Fundament or Werkzeug.Windverband => Baugruppe.Tragwerk,
        Werkzeug.Holzschild or Werkzeug.Leuchtkasten or Werkzeug.Neonschrift => Baugruppe.Deko,
        _ => Baugruppe.Werkzeuge,
    };

    private readonly Dictionary<Baugruppe, Button> _gruppenKnoepfe = new();
    private readonly Dictionary<Baugruppe, Werkzeug> _zuletzt = new();
    private readonly HBoxContainer _kopf = Zeile(6);

    /// <summary>Die Baugruppen als Icons; die Oberfläche hängt sie in die Seitenleiste rechts (Norman 22.12.2026).</summary>
    public BoxContainer Gruppenspalte { get; } = new() { Vertical = true };

    /// <summary>Aufklappfeld links neben den Gruppen-Icons, wenn die Leiste rechts steht (Norman 22.12.2026).</summary>
    public PanelContainer Klappe { get; } = new();

    /// <summary>Breite der Klappe; die Einträge brechen darin um.</summary>
    public const float KlappeBreite = 480;

    /// <summary>Leiste rechts (true) oder unten (false), aus den Optionen.</summary>
    public bool Rechts { get; private set; } = true;

    /// <summary>Eine Gruppe ist neu aufgeklappt (die Oberfläche klappt dann die Übersicht rechts zu).</summary>
    public event Action? GruppeGeoeffnet;

    private readonly VBoxContainer _spalte = new();
    private bool _klappeOffen;

    /// <summary>Knöpfe für Karte, Verwaltung und Forschung; stehen rechts als eigene Gruppe in der Seitenleiste oder unten rechts
    /// in der Hauptleiste (Norman 30.12.2026, T-216, Optionen).</summary>
    public BoxContainer Ebenenspalte { get; } = new() { Vertical = true };
    private readonly List<Control> _materialTeile = new();
    private readonly List<Control> _tiefeTeile = new();
    private Label? _hilfe;
    private Button _karte = null!;
    /// <summary>Offene Gruppe; null = keine offen, dann ist „Auswahl“ aktiv (Baumodus aus).</summary>
    private Baugruppe? _gruppe = Baugruppe.Tragwerk;
    private readonly Raumauswahl _raumarten = new();
    private string? _letzteRaumart;
    private bool _motel;
    private bool _nurEbenen;

    public event Action? KarteGedrueckt;
    public event Action? VerwaltungGedrueckt;
    public event Action? ForschungGedrueckt;

    private readonly Dictionary<Werkzeug, Button> _werkzeugKnoepfe = new();
    private readonly Dictionary<string, Button> _materialKnoepfe = new();
    private readonly Dictionary<double, Button> _lastKnoepfe = new();
    private readonly Dictionary<int, Button> _tiefeKnoepfe = new();
    private readonly HFlowContainer _zeile = Fluss(6);

    public event Action<Werkzeug>? WerkzeugGewaehlt;
    public event Action<string>? MaterialGewaehlt;
    public event Action<double>? LastGewaehlt;
    public event Action<int>? TiefeGewaehlt;

    /// <summary>Raumart in der Gruppe Räume gewaehlt (Id aus dem Raumkatalog).</summary>
    public event Action<string>? RaumartGewaehlt;

    public Werkzeugleiste()
    {
        Gestalten(this, Rahmenart.Planke);
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        GrowVertical = GrowDirection.Begin;
    }

    /// <summary>Knoepfe anlegen; die Materialien kommen aus dem Katalog.</summary>
    public void Aufbauen(Materialkatalog katalog)
    {
        var spalte = _spalte;
        AddChild(spalte);
        Gestalten(Klappe);
        Klappe.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        Klappe.GrowHorizontal = GrowDirection.Begin;
        Klappe.OffsetLeft = Klappe.OffsetRight = -(Seitenleiste.Breite + 4);
        Klappe.Visible = false;
        spalte.AddChild(_kopf);
        spalte.AddChild(_zeile);
        var gruppen = new ButtonGroup { AllowUnpress = true };
        int bild = 3; // Icons 3–8 in grafik/leiste.png
        foreach (var (g, name, tipp) in Gruppen)
        {
            // Norman 22.12.2026: Die Gruppen stehen als Icons in der Seitenleiste rechts (Gruppenspalte), ihre Einträge hier unten.
            var k = Seitenleiste.Symbolknopf(Leistenbilder.Bild(bild++), name, name + ": " + tipp, () => GruppeGewaehlt(g));
            k.ToggleMode = true;
            k.ButtonGroup = gruppen;
            _gruppenKnoepfe[g] = k;
            Gruppenspalte.AddChild(k);
        }
        _kopf.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _karte = Seitenleiste.Symbolknopf(null, T("Karte"), "", () => KarteGedrueckt?.Invoke());
        Ebenenspalte.AddChild(_karte);
        Ebenenspalte.AddChild(Seitenleiste.Symbolknopf(Leistenbilder.Bild(Leistenbilder.Verwaltung), T("Verwaltung"),
            T("Finanzen, Berichte, Preise, Personal, Dienstleister, Inventar (F1)"), () => VerwaltungGedrueckt?.Invoke()));
        Ebenenspalte.AddChild(Seitenleiste.Symbolknopf(Leistenbilder.Bild(Leistenbilder.Forschung), T("Forschung"), T("Forschungsliste (F4)"), () => ForschungGedrueckt?.Invoke()));
        SetzeKarte(false);
        _raumarten.Gewaehlt += id => RaumartGewaehlt?.Invoke(id);
        _zeile.AddChild(_raumarten);
        var werkzeugGruppe = new ButtonGroup();
        foreach (var (wz, name, tipp) in Werkzeuge)
        {
            _werkzeugKnoepfe[wz] = Gruppenknopf(name, tipp, werkzeugGruppe, () => WerkzeugGewaehlt?.Invoke(wz));
            _zeile.AddChild(_werkzeugKnoepfe[wz]);
        }
        MaterialReihe(katalog);
        LastReihe();
        TiefeReihe();
        KranReihe();
        FarbReihe();
        _hilfe = Hilfe();
        spalte.AddChild(_hilfe);
        LeisteSetzen(true);
    }

    private static HFlowContainer Fluss(int abstand)
    {
        var f = new HFlowContainer();
        f.AddThemeConstantOverride("h_separation", abstand);
        f.AddThemeConstantOverride("v_separation", 4);
        return f;
    }

    /// <summary>
    /// Norman 22.12.2026: Leiste rechts (Icons senkrecht in der Seitenleiste, Einträge in der Klappe daneben) oder unten
    /// (Icons waagerecht links in der Hauptleiste, Einträge darüber). Die Icons hängt bei „rechts“ die Seitenleiste ein.
    /// </summary>
    public void LeisteSetzen(bool rechts)
    {
        Rechts = rechts;
        _zeile.GetParent()?.RemoveChild(_zeile);
        if (rechts) Klappe.AddChild(_zeile);
        else
        {
            _spalte.AddChild(_zeile);
            _spalte.MoveChild(_zeile, 1);
        }
        float breite = rechts ? KlappeBreite : 0;
        _zeile.CustomMinimumSize = new Vector2(breite, 0);
        _raumarten.CustomMinimumSize = new Vector2(breite, 0);
        _raumarten.Anordnen(rechts);
        Gruppenspalte.Vertical = Ebenenspalte.Vertical = rechts;
        foreach (var spalte in new[] { Gruppenspalte, Ebenenspalte })
        {
            if (!rechts || spalte.GetParent() == _kopf) spalte.GetParent()?.RemoveChild(spalte);
            if (!rechts) _kopf.AddChild(spalte);
        }
        if (!rechts) _kopf.MoveChild(Gruppenspalte, 0); // links die Gruppen, dann Luft, rechts die Ebenen
        _kopf.Visible = !rechts; // rechts stehen alle Knöpfe in der Seitenleiste
        Sichtbarkeit();
    }

    /// <summary>Höchste Oberkante der Klappe und zusätzlicher Abstand nach links, wenn die große Turmübersicht dort steht.</summary>
    public float KlappeOben { get; set; } = Seitenleiste.Oben;
    public float KlappeRand { get; set; }

    /// <summary>Klappe neben dem Icon der offenen Gruppe halten (jedes Bild, die Icons stehen erst nach dem Layout fest).</summary>
    public override void _Process(double delta)
    {
        // Unten: die Raumarten bekommen eine ganze Zeile (sonst bricht ihr Fluss nach jedem Knopf um).
        if (!Rechts && Mathf.Abs(_raumarten.CustomMinimumSize.X - _zeile.Size.X) > 1)
            _raumarten.CustomMinimumSize = new Vector2(_zeile.Size.X, 0);
        bool zeigen = KlappeZeigen();
        if (zeigen && !_klappeOffen) GruppeGeoeffnet?.Invoke();
        _klappeOffen = zeigen;
        if (!zeigen) return;
        // Oben bündig mit der Icon-Spalte: so bleibt die Klappe beim Gruppenwechsel stehen.
        var knopf = Gruppenspalte.GetGlobalRect();
        float unten = GetGlobalRect().Position.Y - 4;
        float oben = Mathf.Max(KlappeOben, Mathf.Min(knopf.Position.Y - 6, unten - Klappe.Size.Y));
        Klappe.OffsetTop = Klappe.OffsetBottom = oben;
        // Rechts bündig an die Seitenleiste (deren Rahmen breiter sein kann als die Icons).
        Klappe.OffsetLeft = Klappe.OffsetRight = Mathf.Min(-(Seitenleiste.Breite + 4), knopf.Position.X - 14 - GetViewportRect().End.X) - KlappeRand;
    }

    /// <summary>Klappe sichtbar, wenn die Leiste rechts steht und eine Gruppe offen ist (sofort, nicht erst im nächsten Bild).</summary>
    private bool KlappeZeigen()
    {
        bool zeigen = Rechts && IsVisibleInTree() && !_nurEbenen && _gruppe is { } g && _gruppenKnoepfe.ContainsKey(g);
        Klappe.Visible = zeigen;
        return zeigen;
    }

    /// <summary>Baumenü zu, „Auswahl“ aktiv (wenn rechts die Übersicht aufklappt).</summary>
    public void BaumenueZu()
    {
        if (_gruppe is null) return;
        GruppeSchliessen();
        WerkzeugGewaehlt?.Invoke(Werkzeug.Auswahl);
    }

    /// <summary>Raumarten der Gruppe Räume anlegen; Treppe und Flur stehen unter „Wege“.</summary>
    public void RaumartenSetzen(Uprise.Core.Welt.Raumkatalog katalog)
    {
        _raumarten.Aufbauen(katalog);
        _raumarten.Anordnen(Rechts);
        Sichtbarkeit();
    }

    /// <summary>Gruppe oben angeklickt: ihr zuletzt benutztes Werkzeug waehlen (sonst das erste); bei Räume die zuletzt
    /// gewaehlte Raumart. War die Gruppe schon offen, schliesst der Klick sie (Baumodus aus).</summary>
    private void GruppeGewaehlt(Baugruppe g)
    {
        if (g == _gruppe)
        {
            GruppeSchliessen();
            WerkzeugGewaehlt?.Invoke(Werkzeug.Auswahl);
            return;
        }
        if (g == Baugruppe.Raeume && !_raumarten.Leer)
        {
            RaumartGewaehlt?.Invoke(_letzteRaumart ?? _raumarten.Erste);
            return;
        }
        var wz = _zuletzt.TryGetValue(g, out var z) ? z : Werkzeuge.Select(w => w.Wz).First(w => GruppeVon(w) == g && Erlaubt(w));
        WerkzeugGewaehlt?.Invoke(wz);
    }

    /// <summary>Taste E (Norman 11.12.2026, T-108): Baumenü auf (im Motel „Räume“, sonst „Tragwerk“) oder wieder zu.</summary>
    public void BaumenueUmschalten() => GruppeGewaehlt(_gruppe ?? (_motel ? Baugruppe.Raeume : Baugruppe.Tragwerk));

    /// <summary>Keine Gruppe offen: Leiste zeigt nur die Gruppen, „Auswahl“ ist aktiv.</summary>
    public void GruppeSchliessen()
    {
        _gruppe = null;
        foreach (var k in _gruppenKnoepfe.Values) k.SetPressedNoSignal(false);
        NurDiesen(_werkzeugKnoepfe, Werkzeug.Auswahl);
        Sichtbarkeit();
    }

    /// <summary>Raumart als gewaehlt zeigen (Gruppe Räume offen).</summary>
    public void WaehleRaumart(string id)
    {
        _letzteRaumart = id;
        _raumarten.Waehlen(id);
        _gruppe = Baugruppe.Raeume;
        Sichtbarkeit();
    }

    internal bool RaumartSichtbar(string id) => _raumarten.Sichtbar(id);
    internal bool HatRaumart(string id) => _raumarten.Hat(id);
    internal Vector2 RaumartMitte(string id) => _raumarten.Mitte(id);
    internal Vector2 RaumgruppeMitte(string id) => _raumarten.Kopf(id).GetCenter();
    internal Rect2 RaumgruppeKopf(string id) => _raumarten.Kopf(id);

    /// <summary>„Aufwerten“ steht auch unter „Versorgung“ (Kabel und Rohre, T-221) und bleibt dort, wo man es gewählt hat.</summary>
    public Baugruppe GruppeFuer(Werkzeug wz) => wz == Werkzeug.Aufwerten && _gruppe == Baugruppe.Versorgung ? Baugruppe.Versorgung : GruppeVon(wz);

    private bool Erlaubt(Werkzeug wz) => wz switch
    {
        Werkzeug.Raum => _motel && _raumarten.Leer, // sonst stehen die Raumarten selbst in der Leiste
        Werkzeug.Treppe or Werkzeug.Flur or Werkzeug.Aufzug => _motel,
        Werkzeug.Testlast => !_motel,
        Werkzeug.Gutachten => _motel,
        _ => true,
    };

    private bool GruppeErlaubt(Baugruppe g) => g is not (Baugruppe.Raeume or Baugruppe.Wege or Baugruppe.Deko) || _motel;

    private void Sichtbarkeit()
    {
        foreach (var (g, k) in _gruppenKnoepfe)
        {
            k.Visible = !_nurEbenen && GruppeErlaubt(g);
            k.SetPressedNoSignal(g == _gruppe);
        }
        _zeile.Visible = !_nurEbenen && _gruppe is not null;
        _raumarten.Visible = _gruppe == Baugruppe.Raeume && _motel;
        if (_hilfe is not null) _hilfe.Visible = !_nurEbenen;
        foreach (var (wz, k) in _werkzeugKnoepfe) k.Visible = GruppeFuer(wz) == _gruppe && Erlaubt(wz);
        foreach (var c in _materialTeile) c.Visible = _gruppe is not (Baugruppe.Werkzeuge or Baugruppe.Versorgung or Baugruppe.Deko) || _aktiv is Werkzeug.Installationswand || _aktiv == Werkzeug.Aufwerten && _gruppe != Baugruppe.Versorgung;
        var medium = _aktiv switch { Werkzeug.Stromkabel => Medium.Strom, Werkzeug.Wasserrohr => (Medium?)Medium.Wasser, Werkzeug.Heizungsrohr => Medium.Waerme, _ => null };
        foreach (var c in _leitungTitel) c.Visible = _gruppe == Baugruppe.Versorgung && medium is not null;
        foreach (var (m, k) in _leitungKnoepfe) k.Visible = _gruppe == Baugruppe.Versorgung && m.Medium == medium;
        foreach (var c in _tiefeTeile) c.Visible = _gruppe == Baugruppe.Tragwerk;
        foreach (var c in _kranTeile) c.Visible = _gruppe == Baugruppe.Tragwerk && _motel;
        foreach (var c in _farbTeile) c.Visible = _gruppe == Baugruppe.Deko && _aktiv == Werkzeug.Neonschrift;
        foreach (var c in _lastTeile) c.Visible = _gruppe == Baugruppe.Werkzeuge && !_motel;
        Ebenenspalte.Visible = _motel;
        Gruppenspalte.Visible = !_nurEbenen; // leer würde sie die Ebenen um einen Abstand verschieben
        Visible = !(_nurEbenen && Rechts); // auf der Karte bliebe sonst eine leere Leiste stehen
        KlappeZeigen();
    }

    /// <summary>Auf der Karte: nur die Ebenen-Knoepfe (Turm, Verwaltung, Forschung), kein Baumenue.</summary>
    public void NurEbenen(bool an)
    {
        _nurEbenen = an;
        Sichtbarkeit();
    }

    internal bool BauenSichtbar => Visible && _zeile.Visible;

    internal Baugruppe? Gruppe => _gruppe;

    internal bool GruppeSichtbar(Baugruppe g) => _gruppenKnoepfe[g].Visible;

    internal Vector2 GruppeMitte(Baugruppe g) => _gruppenKnoepfe[g].GetGlobalRect().GetCenter();

    internal bool WerkzeugSichtbar(Werkzeug wz) => _werkzeugKnoepfe[wz].Visible;

    internal Vector2 KarteMitte => _karte.GetGlobalRect().GetCenter();

    public void SetzeKarte(bool offen)
    {
        _karte.Text = offen ? T("Turm") : T("Karte");
        _karte.Icon = Leistenbilder.Bild(offen ? Leistenbilder.Turm : Leistenbilder.Karte);
        _karte.TooltipText = offen ? T("Zurück zur Seitenansicht (F3 oder Esc)") : T("Draufsicht aufs Grundstück mit Bushaltestelle und Parkplatz (F3)");
    }

    internal Vector2 KnopfMitte(Werkzeug wz) => _werkzeugKnoepfe[wz].GetGlobalRect().GetCenter();
    internal Vector2 KnopfMitte(string materialId) => _materialKnoepfe[materialId].GetGlobalRect().GetCenter();
    internal bool MaterialGesperrt(string materialId) => _materialKnoepfe[materialId].Disabled;
    internal Vector2 LastKnopfMitte(double tonnen) => _lastKnoepfe[tonnen].GetGlobalRect().GetCenter();
    internal Vector2 TiefeKnopfMitte(int tiefe) => _tiefeKnoepfe[tiefe].GetGlobalRect().GetCenter();

    /// <summary>Raeume gibt es nur im Motel; Testlasten nur im Sandkasten.</summary>
    public void ZeigeSpielart(Uprise.Core.Welt.Spielart art)
    {
        _motel = art == Uprise.Core.Welt.Spielart.Motel;
        if (_gruppe is { } g && !GruppeErlaubt(g)) _gruppe = Baugruppe.Tragwerk;
        _zuletzt.Clear();
        Sichtbarkeit();
    }

    /// <summary>Alles, was zur Testlast-Reihe gehoert (Trenner, Titel, Knoepfe).</summary>
    private readonly List<Control> _lastTeile = new();

    /// <summary>Gibt es die Testlast in dieser Spielart (im Sandkasten unter „Werkzeuge“)?</summary>
    internal bool TestlastSichtbar => Erlaubt(Werkzeug.Testlast);

    /// <summary>Werkzeug gewaehlt (Knopf, Taste oder Rechtsklick-Menue): seine Gruppe kommt nach vorn.</summary>
    public void WaehleWerkzeug(Werkzeug wz)
    {
        if (wz == Werkzeug.Auswahl && _gruppe is null)
        {
            GruppeSchliessen();
            return;
        }
        NurDiesen(_werkzeugKnoepfe, wz);
        _aktiv = wz;
        var gruppe = GruppeFuer(wz);
        _gruppe = gruppe;
        _zuletzt[gruppe] = wz;
        Sichtbarkeit();
    }
    public void WaehleMaterial(string id) => NurDiesen(_materialKnoepfe, id);

    // ---------- Leitungsmaterialien (Stufe 0.5, Teil B) ----------

    private Werkzeug _aktiv = Werkzeug.Stuetze;
    private readonly List<Control> _leitungTitel = new();
    private readonly List<(Leitungsmaterial Material, Button Knopf)> _leitungKnoepfe = new();

    /// <summary>Leitungsmaterial gewaehlt (Id aus <c>leitungen.json</c>).</summary>
    public event Action<string>? LeitungsmaterialGewaehlt;

    /// <summary>Knoepfe je kaufbarem Leitungsmaterial: Name, Preis je Meter, Kapazitaet.</summary>
    public void LeitungenAufbauen(Leitungsregeln regeln)
    {
        _leitungTitel.AddRange(Abschnitt(T("Leitung:")));
        var gruppe = new ButtonGroup();
        foreach (var m in regeln.Materialien.Where(m => m.Kaufbar))
        {
            string id = m.Id;
            string einheit = m.Medium.Menge(m.Kapazitaet);
            var k = Gruppenknopf($"{m.Name} · {Mass.Euro(m.PreisJeMeter)}/m", T("Kapazität {0}", einheit), gruppe, () => LeitungsmaterialGewaehlt?.Invoke(id));
            _leitungKnoepfe.Add((m, k));
            _zeile.AddChild(k);
        }
        Sichtbarkeit();
    }

    /// <summary>Sperrt Leitungsmaterialien ohne Forschung (Grund im Tooltip) und drueckt die gewaehlten.</summary>
    public void LeitungenZeigen(Func<Leitungsmaterial, string?> gesperrt, IEnumerable<string> gewaehlt)
    {
        var wahl = gewaehlt.ToHashSet();
        foreach (var (m, k) in _leitungKnoepfe)
        {
            string? grund = gesperrt(m);
            k.Disabled = grund is not null;
            k.TooltipText = grund ?? T("Kapazität {0}", m.Medium.Menge(m.Kapazitaet));
            k.SetPressedNoSignal(wahl.Contains(m.Id));
        }
    }

    internal Vector2 LeitungKnopfMitte(string id) => _leitungKnoepfe.First(x => x.Material.Id == id).Knopf.GetGlobalRect().GetCenter();
    public void WaehleLast(double tonnen) => NurDiesen(_lastKnoepfe, tonnen);
    public void WaehleTiefe(int tiefe) => NurDiesen(_tiefeKnoepfe, tiefe);

    /// <summary>Graut Materialien aus, die es fuer die Bauteilart nicht gibt oder die noch nicht erforscht sind
    /// (<paramref name="gesperrt"/> liefert dann den Grund).</summary>
    public void MaterialienFuer(BauteilArt? art, Materialkatalog katalog, bool testlast, Func<string, string?>? gesperrt = null)
    {
        foreach (var m in katalog.Alle)
        {
            var k = _materialKnoepfe[m.Id];
            string? forschung = gesperrt?.Invoke(m.Id);
            bool erlaubt = !testlast && (art is null || m.Erlaubt(art.Value)) && forschung is null;
            k.Disabled = !erlaubt;
            k.TooltipText = erlaubt ? "" : forschung is not null && (art is null || m.Erlaubt(art.Value)) ? forschung : art == BauteilArt.Fundament
                ? T("Fundamente gibt es aus Mauerwerk (Stein) oder Stahlbeton.")
                : (m.Hinweis ?? T("Für dieses Bauteil nicht möglich."));
        }
    }

    private Control[] Abschnitt(string titel)
    {
        var trenner = new VSeparator();
        var label = new Label { Text = titel };
        _zeile.AddChild(trenner);
        _zeile.AddChild(label);
        return new Control[] { trenner, label };
    }

    private void MaterialReihe(Materialkatalog katalog)
    {
        _materialTeile.AddRange(Abschnitt(T("Material:")));
        var gruppe = new ButtonGroup();
        foreach (var m in katalog.Alle)
        {
            string id = m.Id;
            var k = Gruppenknopf(m.Name, "", gruppe, () => MaterialGewaehlt?.Invoke(id));
            k.AddThemeColorOverride("font_color", new Color(m.Farbe).Darkened(0.62f));
            _materialKnoepfe[id] = k;
            _materialTeile.Add(k);
            _zeile.AddChild(k);
        }
    }

    /// <summary>Baukran aufstellen oder abbauen (Paket Hochbau, R45-1).</summary>
    public event Action? KranGedrueckt;
    private readonly List<Control> _kranTeile = new();
    private Button _kran = null!;

    private void KranReihe()
    {
        _kranTeile.AddRange(Abschnitt(T("Baukran:")));
        _kran = Knopf(T("Aufstellen…"), "", () => KranGedrueckt?.Invoke());
        _kranTeile.Add(_kran);
        _zeile.AddChild(_kran);
    }

    /// <summary>Knopf passend zum Kran: aufstellen, abbauen oder gesperrt mit Grund.</summary>
    public void KranZeigen(Uprise.Core.Welt.Baukran kran)
    {
        _kran.Text = kran.Steht ? T("Abbauen…") : T("Aufstellen…");
        _kran.Disabled = !kran.Steht && !kran.Erforscht;
        _kran.TooltipText = _kran.Disabled ? T("Braucht die Forschung „{0}“ (Taste R).", T("Baukran"))
            : T("Mit Kran dauert Bauen weit oben nicht länger als unten, und Stahlteile gehen doppelt so schnell.\nAufstellen {0}, danach {1} Miete am Tag.",
                Mass.Euro(kran.Regeln.AufstellenEuro), Mass.Euro(kran.Regeln.EuroJeTag));
    }

    internal bool KranGesperrt => _kran.Disabled;
    internal Vector2 KranKnopfMitte => _kran.GetGlobalRect().GetCenter();

    /// <summary>Neonfarbe für die Dachschrift (Paket Fassade, R38-2: Schrift = Hausname, nur die Farbe ist wählbar).</summary>
    public event Action<string>? FarbeGewaehlt;
    private readonly List<Control> _farbTeile = new();

    private void FarbReihe()
    {
        _farbTeile.AddRange(Abschnitt(T("Farbe:")));
        var gruppe = new ButtonGroup();
        foreach (var (id, name, farbe) in new[] { ("rot", T("Rot"), "ff4a5a"), ("blau", T("Blau"), "4ab4ff"), ("gruen", T("Grün"), "5aff8a"), ("pink", T("Pink"), "ff5ab4") })
        {
            string f = id;
            var k = Gruppenknopf(name, T("Neonfarbe {0}", name), gruppe, () => FarbeGewaehlt?.Invoke(f));
            k.AddThemeColorOverride("font_color", new Color(farbe));
            k.ButtonPressed = id == "rot";
            _zeile.AddChild(k);
            _farbTeile.Add(k);
        }
    }

    private void LastReihe()
    {
        _lastTeile.AddRange(Abschnitt(T("Testlast:")));
        var gruppe = new ButtonGroup();
        foreach (double t in Lastgewichte)
        {
            _lastKnoepfe[t] = Gruppenknopf(Mass.Tonnen(t), T("Sandsäcke mit {0}", Mass.Tonnen(t)), gruppe, () => LastGewaehlt?.Invoke(t));
            _zeile.AddChild(_lastKnoepfe[t]);
            _lastTeile.Add(_lastKnoepfe[t]);
        }
    }

    private void TiefeReihe()
    {
        _tiefeTeile.AddRange(Abschnitt(T("Tiefe:")));
        var gruppe = new ButtonGroup();
        for (int t = Bauwerk.MinFundamentTiefe; t <= Bauwerk.MaxFundamentTiefe; t++)
        {
            int tiefe = t;
            _tiefeKnoepfe[t] = Gruppenknopf($"{t} m", T("Fundament {0} m tief", t), gruppe, () => TiefeGewaehlt?.Invoke(tiefe));
            _zeile.AddChild(_tiefeKnoepfe[t]);
            _tiefeTeile.Add(_tiefeKnoepfe[t]);
        }
    }

    private static Label Hilfe()
    {
        string N(string aktion) => Tastenbelegung.Name(aktion);
        // OF-076 (22.12.2026): sichtbar nur das Wichtigste samt F-Tasten; alle Tasten stehen im Tooltip.
        var hilfe = new Label
        {
            Text = T("Linksklick ziehen = bauen · Mausrad = Zoom · WASD = verschieben · Entf = löschen · Esc = abbrechen · {0} Firma · {1} Baumenü · {2} Karte · {3} Forschung · {4} Schnellspeichern · Maus hierher = alle Tasten",
                N(Tastenbelegung.Verwaltung), N(Tastenbelegung.Baumenue), N(Tastenbelegung.Karte), N(Tastenbelegung.Forschung), N(Tastenbelegung.Schnellspeichern)),
            TooltipText = T("Linksklick ziehen = bauen (fängt an Enden und Kanten, gelbe Hilfslinien) · Mausrad = Zoom · mittlere Maustaste / WASD / Pfeile = Ansicht verschieben · Entf = löschen · Strg+Z / Strg+Y · Esc = abbrechen · {0} = Ansicht (halten = Liste) · {1} = Baumenü · V = Verformung · {2} = Pause · 1 2 3 = Tempo · Leertaste = zur letzten Meldung · F11 = Vollbild", N(Tastenbelegung.StatikAnsicht), N(Tastenbelegung.Baumenue), N(Tastenbelegung.Pause))
                + "\n" + T("{0} Firma · {1} Karte · {2} Forschung · {3} Übersicht · {4} Inventar · {5} Schnellspeichern · Alle Tasten lassen sich in den Optionen ändern.",
                    N(Tastenbelegung.Verwaltung), N(Tastenbelegung.Karte), N(Tastenbelegung.Forschung), N(Tastenbelegung.Uebersicht), N(Tastenbelegung.Inventar), N(Tastenbelegung.Schnellspeichern)),
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        hilfe.ClipText = true; // lange Tastenhilfe schneidet ab, statt die Leiste breiter als den Bildschirm zu machen
        hilfe.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        hilfe.AddThemeColorOverride("font_color", Stilthema.PlankeTextBlass); // steht auf der Holzplanke
        SchriftSetzen(hilfe, 13);
        return hilfe;
    }
}
