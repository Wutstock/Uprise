using static Uprise.Core.Texte.Sprache;
using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Statusleiste oben rechts: im Motel Kontostand mit Tagesbilanz (Klick oeffnet die Verwaltung) und Geld-Ansicht,
/// dazu Uhr und Tempo, im Sandkasten „Boden zeigen“; immer „Trümmer räumen“ (Bauplan 0.3 Abschnitt 2, 0.4 Abschnitt 14).
/// </summary>
public partial class Uhranzeige : PanelContainer
{
    private readonly Label _uhr = new() { CustomMinimumSize = new Vector2(120, 0) };
    private readonly Button _geld;
    private readonly Label _gaeste = new() { TooltipText = T("Bewertung der Gäste der letzten 3 Tage und belegte Zimmer") , MouseFilter = MouseFilterEnum.Pass };
    private readonly Dictionary<int, Button> _tempoKnoepfe = new();
    private readonly Button _bodenKnopf;
    private readonly Button _warnKnopf;

    public event Action<int>? TempoGewaehlt;
    public event Action<bool>? BodenUmgeschaltet;
    public event Action? TruemmerRaeumenGedrueckt;
    public event Action? GeldGedrueckt;
    public event Action? WarnungenGedrueckt;


    public Uhranzeige()
    {
        Gestalten(this);
        ObenRechts(this, 50);
        var zeile = Zeile(6);
        AddChild(zeile);
        // Warnsymbol mit Zahl der dringenden Probleme (Norman 09.12.2026, T-45); Klick oeffnet die Liste.
        _warnKnopf = Knopf("⚠ 0", T("Dringende Probleme: Klick öffnet die Liste. Dort springt ein Klick zur Stelle, Rechtsklick blendet einen Eintrag einen Spieltag aus."),
            () => WarnungenGedrueckt?.Invoke());
        _warnKnopf.Flat = true;
        zeile.AddChild(_warnKnopf);
        _geld = Knopf("", T("Kontostand und was der laufende Betrieb gestern gebracht hat (Einnahmen minus laufende Kosten, ohne Bauen und Forschung). Klick öffnet die Verwaltung (Taste O)."), () => GeldGedrueckt?.Invoke());
        _geld.Flat = true;
        zeile.AddChild(_geld);
        zeile.AddChild(_gaeste);
        zeile.AddChild(_uhr);
        var gruppe = new ButtonGroup();
        foreach (var (tempo, name, tipp) in new[]
        {
            (0, "II", T("Pause an/aus (Taste Q). Das Spiel startet in Pause. Bauen geht auch in der Pause.")),
            (1, "1×", T("Normale Geschwindigkeit (Taste 1): 2 Spielminuten je Sekunde")),
            (2, "2×", T("Doppelt so schnell (Taste 2)")),
            (4, "4×", T("Viermal so schnell (Taste 3). Bei einer Warnung geht es auf 1× zurück.")),
        })
        {
            int t = tempo;
            _tempoKnoepfe[t] = Gruppenknopf(name, tipp, gruppe, () => TempoGewaehlt?.Invoke(t));
            // Das laufende Tempo deutlich hervorheben (Norman, T-08): groesser, gelbe Schrift, gelber Rahmen.
            var aktiv = new StyleBoxFlat { BgColor = new Color(0.35f, 0.27f, 0.08f), BorderColor = Warngelb, ContentMarginLeft = 6, ContentMarginRight = 6 };
            aktiv.SetBorderWidthAll(2);
            SchriftSetzen(_tempoKnoepfe[t], 18);
            _tempoKnoepfe[t].CustomMinimumSize = new Vector2(40, 0); // gleich breit, auch mit dem breiteren Rahmen
            _tempoKnoepfe[t].AddThemeColorOverride("font_pressed_color", Warngelb);
            _tempoKnoepfe[t].AddThemeColorOverride("font_hover_pressed_color", Warngelb);
            _tempoKnoepfe[t].AddThemeStyleboxOverride("pressed", aktiv);
            _tempoKnoepfe[t].AddThemeStyleboxOverride("hover_pressed", aktiv);
            zeile.AddChild(_tempoKnoepfe[t]);
        }
        zeile.AddChild(new VSeparator());
        _bodenKnopf = Knopf(T("Boden zeigen"), T("Nur im Sandkasten: deckt alle Bodenschichten auf.\nIm Spiel sieht man den Boden nur dort, wo man eine Probebohrung gemacht hat."),
            () => BodenUmgeschaltet?.Invoke(_bodenKnopf!.ButtonPressed));
        _bodenKnopf.ToggleMode = true;
        zeile.AddChild(_bodenKnopf);
        zeile.AddChild(Knopf(T("Trümmer räumen"), T("Alle Trümmer wegräumen (in Stufe 0.3 kostenlos)"), () => TruemmerRaeumenGedrueckt?.Invoke()));
    }

    public void ZeigeSpielart(Uprise.Core.Welt.Spielart art)
    {
        bool motel = art == Uprise.Core.Welt.Spielart.Motel;
        _bodenKnopf.Visible = !motel;
        _geld.Visible = motel;
        _gaeste.Visible = motel;
        _warnKnopf.Visible = motel;
    }

    /// <summary>„⚠ 3“ in Gelb, bei 0 grau.</summary>
    public void ZeigeWarnzahl(int anzahl)
    {
        _warnKnopf.Text = $"⚠ {anzahl}";
        _warnKnopf.AddThemeColorOverride("font_color", anzahl > 0 ? Warngelb : new Color("8a8a8a"));
    }

    internal Vector2 WarnKnopfMitte => _warnKnopf.GetGlobalRect().GetCenter();
    internal string WarnKnopfText => _warnKnopf.Text;

    /// <summary>„3.120 € ▼ −48 €/Tag“; rot im Minus. Vorschau = noch kein Tag vorbei, die Bilanz ist geschaetzt.</summary>
    public void ZeigeGeld(double kontostand, double bilanz, bool vorschau)
    {
        string pfeil = bilanz < 0 ? "▼" : "▲";
        _geld.Text = T("{0}  {1} {2}/Tag", Mass.Euro(kontostand), pfeil, Mass.EuroVorzeichen(bilanz)) + (vorschau ? T(" (geschätzt)") : "");
        _geld.AddThemeColorOverride("font_color", kontostand < 0 ? Fehlerrot : bilanz < 0 ? Warngelb : Okgruen);
    }

    /// <summary>„★★½☆☆ · 3/6 belegt“ (UI-Konzept, Statusleiste A).</summary>
    public void ZeigeGaeste(double halbeSterne, int belegt, int zimmer)
    {
        int voll = (int)Math.Floor(halbeSterne);
        bool halb = halbeSterne - voll >= 0.5;
        string sterne = new string('★', voll) + (halb ? "½" : "") + new string('☆', Math.Max(0, 5 - voll - (halb ? 1 : 0)));
        _gaeste.Text = T("{0} · {1}/{2} belegt", sterne, belegt, zimmer);
    }

    internal string GaesteText => _gaeste.Text;

    internal Vector2 GeldMitte => _geld.GetGlobalRect().GetCenter();
    internal string GeldText => _geld.Text;

    internal int GedrueckteTempoKnoepfe => _tempoKnoepfe.Values.Count(k => k.ButtonPressed);

    internal Vector2 TempoKnopfMitte(int tempo) => _tempoKnoepfe[tempo].GetGlobalRect().GetCenter();

    public void ZeigeUhr(string uhrzeit, int tempo)
    {
        _uhr.Text = uhrzeit;
        NurDiesen(_tempoKnoepfe, tempo); // sonst leuchten 1× und 4× zugleich (T-34)
    }

    public void SetzeBoden(bool an) => _bodenKnopf.SetPressedNoSignal(an);



}
