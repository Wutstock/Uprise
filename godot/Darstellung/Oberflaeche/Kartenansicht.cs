using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Ebene 2 im Kleinen (Bauplan 0.4, Abschnitt 13; UI-Konzept 10), Taste M: Draufsicht auf das eigene Grundstueck mit Motel,
/// Strasse, Bushaltestelle und Parkplatz. Klick auf Haltestelle, Parkplatz oder Nachbarland oeffnet ein kleines Popup mit Preis, Wirkung
/// und Bau-Knopf. Statusleiste und Meldungen bleiben sichtbar. Herausgezoomt zeigt sie die
/// Umgebung (<see cref="Umgebungsbild"/>, Norman R43). Rechts neben dem Grundstueck steht das naechste
/// Nachbargrundstueck zum Kauf. Strassenausbau kommt spaeter.
/// Zeichnet und meldet nur; bauen tut der Kern.
/// </summary>
public partial class Kartenansicht : Control
{
    /// <summary>Wie tief das Grundstueck in der Draufsicht ist (Meter, nur Darstellung).</summary>
    public const float TiefeM = 22;

    /// <summary>Gebaeudetiefe wie in der Statik (Meter).</summary>
    public const float GebaeudeTiefeM = 6;

    private const float StellplatzBreiteM = 2.5f, StellplatzTiefeM = 5;

    private static readonly Color Tischfarbe = new("3a281a");
    private static readonly Color Gras = new("5d7a3a");
    private static readonly Color Grasdunkel = new("4e6830");
    private static readonly Color Asphalt = new("4a4d52");
    private static readonly Color Gehweg = new("9a968c");
    private static readonly Color Moor = new("3c4a34");
    private static readonly Color Ruine = new("7a6e62");
    private static readonly Color Dach = new("8a5a3a");
    private static readonly Color Markierung = new("e8e4d0");
    private static readonly Color Hervorhebung = new(1, 0.85f, 0.3f, 0.9f);

    private readonly PanelContainer _popup = new() { Visible = false };
    private readonly Label _popupText = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(320, 0) };
    private readonly Button _bauen;
    private Spielwelt? _welt;
    private Anlage? _gewaehlt;
    private Anlage? _unterMaus;

    public enum Anlage { Haltestelle, Parkplatz, Nachbar }

    /// <summary>Wie weit herausgezoomt ist (Norman R43): vom eigenen Grundstück bis zur ganzen Region.</summary>
    public enum Kartenstufe { Grundstueck, Nachbarschaft, Region }

    /// <summary>Platz oben für Kopfleiste und „PAUSE“, unten für die Leiste; rechts beginnen Zoomknöpfe und Tafel unter der Warnkarte.</summary>
    private const float RandOben = 162, RandUnten = 60, KnoepfeOben = 208, TafelOben = 268, Abstand = 16, Rahmen = 8, TippBreite = 460;

    /// <summary>Platz rechts für die Seitenleiste mit Karte, Verwaltung und Forschung (T-216); 0, wenn die Knöpfe unten stehen.</summary>
    public float Seitenrand { get; set; }

    private readonly Umgebungsbild _umgebung = new() { Visible = false };
    private readonly Umgebungstafel _tafel = new() { Visible = false };
    private readonly Dictionary<Kartenstufe, Button> _stufen = new();
    private readonly PanelContainer _stufenleiste = new();

    public Kartenstufe Stufe { get; private set; } = Kartenstufe.Grundstueck;

    /// <summary>Jemanden an diese Stelle schicken (Kilometer vom Haus).</summary>
    public event Action<double, double>? AusflugGewuenscht;

    /// <summary>Diesen Ort anbinden (R43-2).</summary>
    public event Action<Uprise.Core.Umgebung.Ort>? AnbindungGewuenscht;

    private Uprise.Core.Umgebung.Ort? _ort;

    public event Action? HaltestelleGewuenscht;
    public event Action? StellplaetzeGewuenscht;
    public event Action? NachbarlandGewuenscht;

    public Kartenansicht()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        Gestalten(_popup);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 8);
        _popup.AddChild(spalte);
        spalte.AddChild(_popupText);
        var knoepfe = Zeile(6);
        _bauen = Knopf("", "", () =>
        {
            if (_gewaehlt == Anlage.Haltestelle) HaltestelleGewuenscht?.Invoke();
            else if (_gewaehlt == Anlage.Nachbar) NachbarlandGewuenscht?.Invoke();
            else StellplaetzeGewuenscht?.Invoke();
        });
        knoepfe.AddChild(_bauen);
        knoepfe.AddChild(Knopf(T("Schließen"), "", () => Waehlen(null)));
        spalte.AddChild(knoepfe);
        AddChild(_popup);
        AddChild(_umgebung);
        AddChild(_tafel);
        Gestalten(_stufenleiste, Rahmenart.Planke);
        var knopfreihe = Zeile(6);
        _stufenleiste.AddChild(knopfreihe);
        var gruppe = new ButtonGroup();
        foreach (var (stufe, text) in new[] { (Kartenstufe.Grundstueck, T("Grundstück")), (Kartenstufe.Nachbarschaft, T("Nachbarschaft")), (Kartenstufe.Region, T("Region")) })
        {
            _stufen[stufe] = Gruppenknopf(text, T("Auch mit dem Mausrad"), gruppe, () => StufeSetzen(stufe));
            knopfreihe.AddChild(_stufen[stufe]);
        }
        AddChild(_stufenleiste);
        _umgebung.Gewaehlt += (x, y) =>
        {
            _ort = null;
            _umgebung.ZielSetzen((x, y));
            TafelAuffrischen();
        };
        _umgebung.OrtGewaehlt += OrtWaehlen;
        _tafel.AnbindungGewuenscht += o => AnbindungGewuenscht?.Invoke(o);
        _tafel.AusflugGewuenscht += (x, y) => AusflugGewuenscht?.Invoke(x, y);
        Resized += Anordnen;
    }

    /// <summary>Einen entdeckten Ort auf der Tafel zeigen.</summary>
    internal void OrtWaehlen(Uprise.Core.Umgebung.Ort o)
    {
        _ort = o;
        _umgebung.ZielSetzen(null);
        TafelAuffrischen();
    }

    /// <summary>Grundstück, Nachbarschaft oder Region zeigen.</summary>
    public void StufeSetzen(Kartenstufe stufe)
    {
        Stufe = stufe;
        NurDiesen(_stufen, stufe);
        bool umgebung = stufe != Kartenstufe.Grundstueck;
        _umgebung.Visible = _tafel.Visible = umgebung;
        if (umgebung && _welt is not null)
        {
            Waehlen(null);
            Anordnen();
            _umgebung.Zeigen(_welt.Umgebung, _welt.Ortsanbindung, stufe == Kartenstufe.Region ? 1 : 2);
            TafelAuffrischen();
        }
        QueueRedraw();
    }

    /// <summary>Das Blatt ist quadratisch; wenn der Platz reicht, in ganzen Bildpunkten, damit die Pixel gleich groß bleiben.</summary>
    private void Anordnen()
    {
        float platz = Math.Min(Size.Y - RandOben - RandUnten, Size.X - Umgebungstafel.Breite - 5 * Abstand - Seitenrand);
        float blatt = (_welt?.Umgebung.Landschaft.Felder ?? 80) * Kartenbilder.Feld;
        float seite = platz >= blatt ? blatt * Mathf.Floor(platz / blatt) : platz;
        _umgebung.Size = new Vector2(seite, seite);
        float rechts = Size.X - Umgebungstafel.Breite - Abstand;
        _stufenleiste.Position = new Vector2(rechts, KnoepfeOben); // über der Seitenleiste ist Platz bis zum Rand
        rechts -= Seitenrand;
        _tafel.Position = new Vector2(rechts, TafelOben);
        // Mitte des freien Platzes; links oben steht am Anfang die Tippkarte.
        _umgebung.Position = new Vector2(Math.Min((TippBreite + rechts - seite) / 2, rechts - seite - 2 * Abstand), RandOben + Rahmen).Round();
    }

    private void TafelAuffrischen()
    {
        if (_welt is not null) _tafel.Zeigen(_welt, _umgebung.Ziel, _ort);
    }

    /// <summary>Nebel, Ausflug oder Orte haben sich geändert.</summary>
    public void UmgebungAuffrischen()
    {
        if (!Visible || Stufe == Kartenstufe.Grundstueck) return;
        if (_welt!.Umgebung.Unterwegs is not null) _umgebung.ZielSetzen(null);
        _umgebung.BlattErneuern();
        TafelAuffrischen();
    }

    internal Umgebungsbild Umgebungsbild => _umgebung;
    internal Umgebungstafel Tafel => _tafel;
    internal Vector2 StufeMitte(Kartenstufe s) => _stufen[s].GetGlobalRect().GetCenter();

    public void Oeffnen(Spielwelt welt)
    {
        _welt = welt;
        Visible = true;
        Waehlen(null);
        _ort = null;
        _umgebung.ZielSetzen(null);
        Anordnen();
        StufeSetzen(Kartenstufe.Grundstueck);
        QueueRedraw();
    }

    public void Schliessen()
    {
        Visible = false;
        Waehlen(null);
    }

    /// <summary>Nach dem Bauen: Popup und Bild neu.</summary>
    public void Auffrischen()
    {
        if (!Visible) return;
        Waehlen(_gewaehlt);
        QueueRedraw();
    }

    internal bool PopupOffen => _popup.Visible;
    internal string PopupText => _popupText.Text;
    internal Vector2 Mitte(Anlage a) => Flaeche(a).GetCenter();
    internal Vector2 BauenKnopfMitte => _bauen.GetGlobalRect().GetCenter();

    // ---------- Massstab ----------

    private float Breite => _welt?.Bauwerk.Grundstueck.BreiteMeter ?? 30;

    /// <summary>Rechter Rand des Bilds: mit dem Nachbargrundstück, das zum Verkauf steht oder abgerissen wird.</summary>
    private float Rechts => Breite + (Nachbar?.BreiteM ?? 0);

    private Uprise.Core.Umgebung.Nachbarangebot? Nachbar => _welt?.Nachbarland.ImAbriss ?? _welt?.Nachbarland.Angebot;

    /// <summary>Pixel je Meter: Grundstueck plus Strasse passen mit Rand zwischen Statusleiste und unteren Rand.</summary>
    private float Massstab => Math.Min((Size.X - 160) / (Rechts + 8), (Size.Y - 260) / (TiefeM + 9));

    /// <summary>Meter (x nach rechts, y vom Strassenrand nach hinten) in Bildschirmpunkte.</summary>
    private Vector2 P(float xM, float yM)
    {
        float m = Massstab;
        var links = new Vector2((Size.X - Rechts * m) / 2, Size.Y - 150 - 9 * m);
        return links + new Vector2(xM * m, -yM * m);
    }

    private Rect2 R(float xM, float yM, float bM, float tM)
    {
        var a = P(xM, yM + tM);
        var b = P(xM + bM, yM);
        return new Rect2(a, b - a);
    }

    private (int Von, int Bis) Motel()
    {
        var raeume = _welt?.Raumplan.Raeume.ToList();
        return raeume is { Count: > 0 } ? (raeume.Min(r => r.VonM), raeume.Max(r => r.BisM)) : (1, 15);
    }

    private Rect2 Flaeche(Anlage a)
    {
        var (_, bis) = Motel();
        if (a == Anlage.Nachbar) return R(Breite + 0.3f, 0, (Nachbar?.BreiteM ?? 0) - 0.3f, TiefeM);
        return a == Anlage.Haltestelle
            ? R(1, -3.5f, 5, 2.5f)
            : R(ParkplatzEcke(bis).X, ParkplatzEcke(bis).Y, ParkplatzBreite(bis), StellplatzTiefeM * 2 + 1);
    }

    /// <summary>Passt neben dem Haus keine Reihe mehr hin, liegt der Parkplatz dahinter, statt über das Nachbargrundstück zu ragen.</summary>
    private bool ParkplatzDahinter(int bis) => Breite - bis - 2.5f < StellplatzBreiteM * 4;
    private Vector2 ParkplatzEcke(int bis) => ParkplatzDahinter(bis) ? new(1, GebaeudeTiefeM + 3.8f) : new(bis + 1.5f, 1);
    private float ParkplatzBreite(int bis) => ParkplatzDahinter(bis) ? Breite - 2 : Breite - bis - 2.5f;

    // ---------- Zeichnen ----------

    public override void _Draw()
    {
        if (_welt is null) return;
        if (Stufe != Kartenstufe.Grundstueck)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Tischfarbe);
            DrawStyleBox(Stilthema.Rahmen(Rahmenart.Planke), _umgebung.GetRect().Grow(Rahmen));
            return;
        }
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("2c3a24"));
        // Grundstueck, Strasse mit Mittellinie, Gehweg
        DrawRect(R(0, 0, Breite, TiefeM), Gras);
        for (float y = 2; y < TiefeM; y += 4) DrawRect(R(0, y, Breite, 2), Grasdunkel);
        DrawRect(R(-4, -9, Rechts + 8, 6), Asphalt);
        for (float x = -3; x < Rechts + 3; x += 4) DrawRect(R(x, -6.1f, 2, 0.2f), Markierung);
        DrawRect(R(-4, -3, Rechts + 8, 3), Gehweg);
        DrawRect(R(0, 0, Breite, TiefeM), Colors.White, false, 2);
        DrawString(ThemeDB.FallbackFont, P(0.3f, TiefeM - 0.3f) + new Vector2(0, 16), T("Dein Grundstück ({0} m)", Breite),
            HorizontalAlignment.Left, -1, Schrift(16), Colors.White);
        DrawString(ThemeDB.FallbackFont, P(Rechts - 9, -8.5f), T("Landstraße"), HorizontalAlignment.Left, -1, Schrift(15), Markierung);

        // Motel als Dach von oben, Zufahrt
        var (von, bis) = Motel();
        var motel = R(von, 3, bis - von, GebaeudeTiefeM);
        DrawRect(motel, Dach);
        DrawLine(new Vector2(motel.Position.X, motel.GetCenter().Y), new Vector2(motel.End.X, motel.GetCenter().Y), Dach.Darkened(0.35f), 2);
        DrawRect(motel, Dach.Darkened(0.5f), false, 2);
        DrawString(ThemeDB.FallbackFont, motel.GetCenter() + new Vector2(-30, 6), T("Motel"), HorizontalAlignment.Left, -1, Schrift(17), Colors.White);
        DrawRect(R(von + 1, 0, 3, 3), Gehweg.Darkened(0.15f));

        ZeichneHaltestelle();
        ZeichneParkplatz(bis);
        if (Nachbar is { } n) ZeichneNachbar(n);
        if (_unterMaus is { } u && u != _gewaehlt) DrawRect(Flaeche(u).Grow(3), Hervorhebung, false, 2);
        if (_gewaehlt is { } g) DrawRect(Flaeche(g).Grow(3), Hervorhebung, false, 3);
        DrawString(ThemeDB.FallbackFont, new Vector2(P(-4, 0).X, P(0, -9).Y + 26), T("Klick auf Haltestelle, Parkplatz oder Nachbarland zum Bauen und Kaufen · M oder Esc = zurück zum Turm"),
            HorizontalAlignment.Left, -1, Schrift(15), Colors.White);
    }

    private void ZeichneHaltestelle()
    {
        var f = Flaeche(Anlage.Haltestelle);
        int stufe = _welt!.Aussenanlagen.HaltestelleStufe;
        if (stufe == 0)
        {
            DrawDashedLine(f.Position, f.Position + new Vector2(f.Size.X, 0), Markierung, 2, 6);
            DrawDashedLine(f.Position + new Vector2(0, f.Size.Y), f.End, Markierung, 2, 6);
            DrawString(ThemeDB.FallbackFont, f.Position + new Vector2(4, f.Size.Y / 2 + 6), T("+ Haltestelle"), HorizontalAlignment.Left, -1, Schrift(14), Markierung);
            return;
        }
        DrawRect(R(1, -6, 6, 2.5f), new Color("c8b020") with { A = 0.55f }); // Busbucht
        DrawRect(f, stufe >= 2 ? new Color("3a6ea8") : new Color("6c7a88"));
        DrawRect(f, Colors.White, false, 1);
        DrawString(ThemeDB.FallbackFont, f.Position + new Vector2(4, f.Size.Y / 2 + 6), stufe >= 2 ? T("🚌 Haltestelle ★") : T("🚌 Haltestelle"),
            HorizontalAlignment.Left, -1, Schrift(14), Colors.White);
    }

    private void ZeichneParkplatz(int bis)
    {
        var f = Flaeche(Anlage.Parkplatz);
        int plaetze = _welt!.Aussenanlagen.Stellplaetze, belegt = _welt.Gaeste.Stellplaetzebelegt;
        if (plaetze == 0)
        {
            DrawRect(f, Markierung, false, 2);
            DrawString(ThemeDB.FallbackFont, f.Position + new Vector2(6, 22), T("+ Parkplatz"), HorizontalAlignment.Left, -1, Schrift(14), Markierung);
            return;
        }
        DrawRect(f, Asphalt);
        var ecke = ParkplatzEcke(bis);
        int jeReihe = Math.Max(1, (int)(f.Size.X / (StellplatzBreiteM * Massstab)));
        for (int i = 0; i < plaetze; i++)
        {
            int reihe = i / jeReihe, spalte = i % jeReihe;
            var platz = R(ecke.X + spalte * StellplatzBreiteM, ecke.Y + reihe * (StellplatzTiefeM + 1), StellplatzBreiteM, StellplatzTiefeM);
            DrawRect(platz, Markierung, false, 1);
            if (i < belegt) DrawRect(platz.Grow(-platz.Size.X * 0.18f), new Color("b04a3a"));
        }
        var schrift = ParkplatzDahinter(bis) ? new Vector2(f.Position.X + 4, f.End.Y + 13) : f.Position + new Vector2(4, -6); // hinten steht oben schon die Grundstücksbreite
        DrawString(ThemeDB.FallbackFont, schrift, T("Parkplatz: {0} Stellplätze, {1} belegt", plaetze, belegt),
            HorizontalAlignment.Left, -1, Schrift(14), Colors.White);
    }

    /// <summary>Nachbargrundstück: blasser als das eigene, mit Schild; altes Haus und Moor sind am Bild erkennbar.</summary>
    private void ZeichneNachbar(Uprise.Core.Umgebung.Nachbarangebot n)
    {
        var f = Flaeche(Anlage.Nachbar);
        DrawRect(f, Grasdunkel.Darkened(0.2f));
        if (n.Art == Uprise.Core.Umgebung.Nachbarart.WeicherBoden)
            foreach (var (x, y, b, t) in new[] { (1.5f, 4f, 4f, 2f), (5f, 9f, 3.5f, 2.5f), (2f, 14f, 5f, 2f) })
                DrawRect(R(Breite + x, y, b, t), Moor);
        if (n.Art == Uprise.Core.Umgebung.Nachbarart.AltesHaus)
        {
            var haus = R(Breite + 2, 4, n.BreiteM - 4, GebaeudeTiefeM);
            DrawRect(haus, Ruine);
            DrawLine(haus.Position, haus.End, Ruine.Darkened(0.4f), 3);
            DrawRect(haus, Ruine.Darkened(0.5f), false, 2);
        }
        DrawRect(f, Markierung, false, 2);
        string text = _welt!.Nachbarland.ImAbriss is not null ? T("Abriss läuft") : _welt.Nachbarland.GenugSterne ? T("Zu verkaufen") : T("Ab {0} Sternen", _welt.Nachbarland.Regeln.AbSternen);
        var schild = new Rect2(new Vector2(f.Position.X + 6, f.End.Y - 38), new Vector2(f.Size.X - 12, 28));
        DrawRect(schild, Dach);
        DrawString(ThemeDB.FallbackFont, schild.Position + new Vector2(0, 20), text, HorizontalAlignment.Center, schild.Size.X, Schrift(14), Colors.White);
    }

    // ---------- Eingabe ----------

    public override void _GuiInput(InputEvent ereignis)
    {
        if (ereignis is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } rad)
        {
            int weiter = (int)Stufe + (rad.ButtonIndex == MouseButton.WheelDown ? 1 : -1);
            if (Enum.IsDefined((Kartenstufe)weiter)) StufeSetzen((Kartenstufe)weiter);
            AcceptEvent();
        }
        else if (Stufe != Kartenstufe.Grundstueck) return;
        else if (ereignis is InputEventMouseMotion bewegung)
        {
            var neu = Treffer(bewegung.Position);
            if (neu != _unterMaus)
            {
                _unterMaus = neu;
                MouseDefaultCursorShape = neu is null ? CursorShape.Arrow : CursorShape.PointingHand;
                QueueRedraw();
            }
        }
        else if (ereignis is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } klick)
        {
            Waehlen(Treffer(klick.Position));
            AcceptEvent();
        }
    }

    private Anlage? Treffer(Vector2 punkt) =>
        Flaeche(Anlage.Haltestelle).Grow(6).HasPoint(punkt) ? Anlage.Haltestelle
        : Flaeche(Anlage.Parkplatz).Grow(6).HasPoint(punkt) ? Anlage.Parkplatz
        : Nachbar is not null && Flaeche(Anlage.Nachbar).HasPoint(punkt) ? Anlage.Nachbar
        : null;

    internal void Waehlen(Anlage? a)
    {
        if (a == Anlage.Nachbar && Nachbar is null) a = null; // alles gekauft
        _gewaehlt = a;
        _popup.Visible = a is not null && _welt is not null;
        QueueRedraw();
        if (!_popup.Visible) return;
        var aussen = _welt!.Aussenanlagen;
        if (a == Anlage.Haltestelle)
        {
            _popupText.Text = aussen.HaltestelleStufe switch
            {
                0 => T("Bushaltestelle\nOhne sie kommt etwa 1 Gast am Tag zufällig vorbei. Mit Haltestelle halten 4 Busse am Tag (8, 12, 16, 20 Uhr), vor allem mit Rucksacktouristen. Die Anbindung steigt von 20 auf 50."),
                1 => T("Bushaltestelle\n4 Busse am Tag. Stufe 2 (überdacht, mit Fahrplan) bringt einen fünften Bus und mehr Gäste je Bus.")
                    + (aussen.Stufe2Erlaubt ? "" : T("\nStufe 2 braucht die Forschung „Haltestelle Stufe 2“ (Taste R).")),
                _ => T("Bushaltestelle Stufe 2\n5 Busse am Tag. Weiter ausbauen geht in dieser Stufe nicht."),
            } + T("\nUnterhalt der Außenanlagen: {0} am Tag.", Mass.Euro(aussen.UnterhaltJeTag));
            _bauen.Text = aussen.HaltestellePreis is { } p
                ? (aussen.HaltestelleStufe == 0 ? T("Bauen ({0})", Mass.Euro(p)) : T("Ausbauen ({0})", Mass.Euro(p))) : T("Fertig ausgebaut");
            _bauen.Disabled = aussen.HaltestellePreis is null || aussen.HaltestelleStufe == 1 && !aussen.Stufe2Erlaubt;
        }
        else if (a == Anlage.Nachbar) NachbarText(Nachbar!);
        else
        {
            _popupText.Text = T("Parkplatz\n{0} von {1} Stellplätzen, {2} gerade belegt. Jeder freie Stellplatz bringt etwa 0,3 Standardgäste am Tag; sie zahlen mehr als Rucksacktouristen und bleiben länger.",
                aussen.Stellplaetze, aussen.HoechstensStellplaetze, _welt.Gaeste.Stellplaetzebelegt)
                + T("\nUnterhalt der Außenanlagen: {0} am Tag.", Mass.Euro(aussen.UnterhaltJeTag));
            _bauen.Text = aussen.StellplatzPreis is { } p ? T("+4 Stellplätze ({0})", Mass.Euro(p)) : T("Voll ausgebaut");
            _bauen.Disabled = aussen.StellplatzPreis is null;
        }
        var f = Flaeche(a!.Value);
        _popup.ResetSize();
        _popup.Position = a == Anlage.Nachbar // links daneben, damit das Grundstück sichtbar bleibt
            ? new Vector2(Math.Max(10, f.Position.X - 370), Math.Max(RandOben, f.Position.Y + 20))
            : new Vector2(Math.Clamp(f.GetCenter().X - 170, 10, Size.X - 360), Math.Max(110, f.Position.Y - 230));
    }

    private void NachbarText(Uprise.Core.Umgebung.Nachbarangebot n)
    {
        var land = _welt!.Nachbarland;
        _popupText.Text = T("Nachbargrundstück {0} von {1}", n.Nummer, land.Regeln.Anzahl) + "\n" + n.Art switch
        {
            Uprise.Core.Umgebung.Nachbarart.AltesHaus => T("Hier steht ein altes Haus. Es wird für {0} abgerissen, das dauert {1} Tage. Danach kannst du bauen.", Mass.Euro(n.Abriss), n.Wartetage),
            Uprise.Core.Umgebung.Nachbarart.WeicherBoden => T("Weicher Boden, deshalb billiger. Oben liegt überall Moor, dein Bau braucht hier tiefe Fundamente."),
            _ => T("Freie Wiese. Du kannst sofort bauen."),
        } + "\n" + T("Dein Grundstück wächst nach rechts von {0} auf {1} m.", Breite, Breite + n.BreiteM)
            + "\n" + T("Stehen dort Gästezimmer, fällt dein Haus mehr auf: etwa {0:0.#} Gäste mehr am Tag.", land.Regeln.GaesteJeGrundstueck)
            + (land.GenugSterne ? "" : "\n" + T("Der Nachbar verkauft erst ab {0} Sternen.", land.Regeln.AbSternen));
        _bauen.Text = land.FreiAbTag is { } tag ? T("Fertig an Tag {0}", tag) : T("Kaufen ({0})", Mass.Euro(n.Gesamt));
        _bauen.Disabled = land.FreiAbTag is not null || !land.GenugSterne;
    }
}
