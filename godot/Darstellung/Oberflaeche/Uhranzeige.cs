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
    private readonly Button _geldAnsicht;
    private readonly Button _karte;
    private readonly Label _gaeste = new() { TooltipText = T("Bewertung der Gäste der letzten 3 Tage und belegte Zimmer") , MouseFilter = MouseFilterEnum.Pass };
    private readonly Dictionary<int, Button> _tempoKnoepfe = new();
    private readonly Button _bodenKnopf;

    public event Action<int>? TempoGewaehlt;
    public event Action<bool>? BodenUmgeschaltet;
    public event Action? TruemmerRaeumenGedrueckt;
    public event Action? GeldGedrueckt;
    public event Action<bool>? GeldAnsichtUmgeschaltet;

    /// <summary>Knopf „Karte“ bzw. „Turm“ (Taste M).</summary>
    public event Action? KarteGedrueckt;

    public Uhranzeige()
    {
        Gestalten(this);
        ObenRechts(this, 50);
        var zeile = Zeile(6);
        AddChild(zeile);
        _geld = Knopf("", T("Kontostand und Bilanz des letzten Tages. Klick öffnet die Verwaltung (Taste O)."), () => GeldGedrueckt?.Invoke());
        _geld.Flat = true;
        zeile.AddChild(_geld);
        zeile.AddChild(_gaeste);
        zeile.AddChild(_uhr);
        var gruppe = new ButtonGroup();
        foreach (var (tempo, name, tipp) in new[]
        {
            (0, "⏸", T("Pause an/aus (Taste Q). Das Spiel startet in Pause. Bauen geht auch in der Pause.")),
            (1, "1×", T("Normale Geschwindigkeit (Taste 1): 2 Spielminuten je Sekunde")),
            (2, "2×", T("Doppelt so schnell (Taste 2)")),
            (4, "4×", T("Viermal so schnell (Taste 3). Bei einer Warnung geht es auf 1× zurück.")),
        })
        {
            int t = tempo;
            _tempoKnoepfe[t] = Gruppenknopf(name, tipp, gruppe, () => TempoGewaehlt?.Invoke(t));
            zeile.AddChild(_tempoKnoepfe[t]);
        }
        zeile.AddChild(new VSeparator());
        _bodenKnopf = Knopf(T("Boden zeigen"), T("Nur im Sandkasten: deckt alle Bodenschichten auf.\nIm Spiel sieht man den Boden nur dort, wo man eine Probebohrung gemacht hat."),
            () => BodenUmgeschaltet?.Invoke(_bodenKnopf!.ButtonPressed));
        _bodenKnopf.ToggleMode = true;
        zeile.AddChild(_bodenKnopf);
        _geldAnsicht = Knopf(T("Geld-Ansicht"), T("Zeigt an jedem Raum, was er am Tag bringt (▲ grün) oder kostet (▼ rot).\nMittel der letzten 7 Tage, ohne Bau und Reparatur."),
            () => GeldAnsichtUmgeschaltet?.Invoke(_geldAnsicht!.ButtonPressed));
        _geldAnsicht.ToggleMode = true;
        zeile.AddChild(_geldAnsicht);
        _karte = Knopf(T("Karte"), T("Draufsicht aufs Grundstück mit Bushaltestelle und Parkplatz (Taste M)"), () => KarteGedrueckt?.Invoke());
        zeile.AddChild(_karte);
        zeile.AddChild(Knopf(T("Trümmer räumen"), T("Alle Trümmer wegräumen (in Stufe 0.3 kostenlos)"), () => TruemmerRaeumenGedrueckt?.Invoke()));
    }

    public void ZeigeSpielart(Uprise.Core.Welt.Spielart art)
    {
        bool motel = art == Uprise.Core.Welt.Spielart.Motel;
        _bodenKnopf.Visible = !motel;
        _geld.Visible = motel;
        _gaeste.Visible = motel;
        _geldAnsicht.Visible = motel;
        _karte.Visible = motel;
        if (!motel) _geldAnsicht.SetPressedNoSignal(false);
    }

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

    internal Vector2 TempoKnopfMitte(int tempo) => _tempoKnoepfe[tempo].GetGlobalRect().GetCenter();

    public void ZeigeUhr(string uhrzeit, int tempo)
    {
        _uhr.Text = uhrzeit;
        if (_tempoKnoepfe.TryGetValue(tempo, out var k) && !k.ButtonPressed) k.SetPressedNoSignal(true);
    }

    public void SetzeBoden(bool an) => _bodenKnopf.SetPressedNoSignal(an);

    public void SetzeKarte(bool offen)
    {
        _karte.Text = offen ? T("Turm") : T("Karte");
        _karte.TooltipText = offen ? T("Zurück zur Seitenansicht (Taste M oder Esc)") : T("Draufsicht aufs Grundstück mit Bushaltestelle und Parkplatz (Taste M)");
    }

    internal Vector2 KarteMitte => _karte.GetGlobalRect().GetCenter();

    public void SetzeGeldAnsicht(bool an) => _geldAnsicht.SetPressedNoSignal(an);
}
