using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Ebene 2 im Kleinen (Bauplan 0.4, Abschnitt 13; UI-Konzept 10), Taste M: Draufsicht auf das eigene Grundstueck mit Motel,
/// Strasse, Bushaltestelle und Parkplatz. Klick auf Haltestelle oder Parkplatz oeffnet ein kleines Popup mit Preis, Wirkung
/// und Bau-Knopf. Statusleiste und Meldungen bleiben sichtbar. Fog of War, Nachbargrundstuecke, Strassenausbau ⏸.
/// Zeichnet und meldet nur; bauen tut der Kern.
/// </summary>
public partial class Kartenansicht : Control
{
    /// <summary>Wie tief das Grundstueck in der Draufsicht ist (Meter, nur Darstellung).</summary>
    public const float TiefeM = 22;

    /// <summary>Gebaeudetiefe wie in der Statik (Meter).</summary>
    public const float GebaeudeTiefeM = 6;

    private const float StellplatzBreiteM = 2.5f, StellplatzTiefeM = 5;

    private static readonly Color Gras = new("5d7a3a");
    private static readonly Color Grasdunkel = new("4e6830");
    private static readonly Color Asphalt = new("4a4d52");
    private static readonly Color Gehweg = new("9a968c");
    private static readonly Color Dach = new("8a5a3a");
    private static readonly Color Markierung = new("e8e4d0");
    private static readonly Color Hervorhebung = new(1, 0.85f, 0.3f, 0.9f);

    private readonly PanelContainer _popup = new() { Visible = false };
    private readonly Label _popupText = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(320, 0) };
    private readonly Button _bauen;
    private Spielwelt? _welt;
    private Anlage? _gewaehlt;
    private Anlage? _unterMaus;

    public enum Anlage { Haltestelle, Parkplatz }

    public event Action? HaltestelleGewuenscht;
    public event Action? StellplaetzeGewuenscht;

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
            else StellplaetzeGewuenscht?.Invoke();
        });
        knoepfe.AddChild(_bauen);
        knoepfe.AddChild(Knopf(T("Schließen"), "", () => Waehlen(null)));
        spalte.AddChild(knoepfe);
        AddChild(_popup);
    }

    public void Oeffnen(Spielwelt welt)
    {
        _welt = welt;
        Visible = true;
        Waehlen(null);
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

    /// <summary>Pixel je Meter: Grundstueck plus Strasse passen mit Rand zwischen Statusleiste und unteren Rand.</summary>
    private float Massstab => Math.Min((Size.X - 160) / (Breite + 8), (Size.Y - 260) / (TiefeM + 9));

    /// <summary>Meter (x nach rechts, y vom Strassenrand nach hinten) in Bildschirmpunkte.</summary>
    private Vector2 P(float xM, float yM)
    {
        float m = Massstab;
        var links = new Vector2((Size.X - Breite * m) / 2, Size.Y - 150 - 9 * m);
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
        return a == Anlage.Haltestelle
            ? R(1, -3.5f, 5, 2.5f)
            : R(bis + 1.5f, 1, Math.Max(StellplatzBreiteM * 4, Breite - bis - 2.5f), StellplatzTiefeM * 2 + 1);
    }

    // ---------- Zeichnen ----------

    public override void _Draw()
    {
        if (_welt is null) return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("2c3a24"));
        // Grundstueck, Strasse mit Mittellinie, Gehweg
        DrawRect(R(0, 0, Breite, TiefeM), Gras);
        for (float y = 2; y < TiefeM; y += 4) DrawRect(R(0, y, Breite, 2), Grasdunkel);
        DrawRect(R(-4, -9, Breite + 8, 6), Asphalt);
        for (float x = -3; x < Breite + 3; x += 4) DrawRect(R(x, -6.1f, 2, 0.2f), Markierung);
        DrawRect(R(-4, -3, Breite + 8, 3), Gehweg);
        DrawRect(R(0, 0, Breite, TiefeM), Colors.White, false, 2);
        DrawString(ThemeDB.FallbackFont, P(0.3f, TiefeM - 0.3f) + new Vector2(0, 16), T("Dein Grundstück ({0} m)", Breite),
            HorizontalAlignment.Left, -1, Schrift(16), Colors.White);
        DrawString(ThemeDB.FallbackFont, P(Breite - 9, -8.5f), T("Landstraße"), HorizontalAlignment.Left, -1, Schrift(15), Markierung);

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
        if (_unterMaus is { } u && u != _gewaehlt) DrawRect(Flaeche(u).Grow(3), Hervorhebung, false, 2);
        if (_gewaehlt is { } g) DrawRect(Flaeche(g).Grow(3), Hervorhebung, false, 3);
        DrawString(ThemeDB.FallbackFont, new Vector2(P(-4, 0).X, P(0, -9).Y + 26), T("Klick auf Haltestelle oder Parkplatz zum Bauen · M oder Esc = zurück zum Turm"),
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
        int jeReihe = Math.Max(1, (int)(f.Size.X / (StellplatzBreiteM * Massstab)));
        for (int i = 0; i < plaetze; i++)
        {
            int reihe = i / jeReihe, spalte = i % jeReihe;
            var platz = R(bis + 1.5f + spalte * StellplatzBreiteM, 1 + reihe * (StellplatzTiefeM + 1), StellplatzBreiteM, StellplatzTiefeM);
            DrawRect(platz, Markierung, false, 1);
            if (i < belegt) DrawRect(platz.Grow(-platz.Size.X * 0.18f), new Color("b04a3a"));
        }
        DrawString(ThemeDB.FallbackFont, f.Position + new Vector2(4, -6), T("Parkplatz: {0} Stellplätze, {1} belegt", plaetze, belegt),
            HorizontalAlignment.Left, -1, Schrift(14), Colors.White);
    }

    // ---------- Eingabe ----------

    public override void _GuiInput(InputEvent ereignis)
    {
        if (ereignis is InputEventMouseMotion bewegung)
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
        : null;

    private void Waehlen(Anlage? a)
    {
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
        _popup.Position = new Vector2(Math.Clamp(f.GetCenter().X - 170, 10, Size.X - 360), Math.Max(110, f.Position.Y - 230));
    }
}
