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
    private readonly Grundlinienzeile _zeile = new(4); // T-217: alle Texte auf einer Linie
    private readonly Button _geld;
    private readonly Button _bilanz;
    private readonly Label _profil = new() { Visible = false, MouseFilter = MouseFilterEnum.Pass };
    private readonly Label _gaeste = new() { TooltipText = T("Bewertung der Gäste der letzten 3 Tage") , MouseFilter = MouseFilterEnum.Pass };
    /// <summary>Gäste im Haus mit Pfeil (T-72) und Belegung, Klick schaltet Zahl/Prozent um (T-73).</summary>
    private readonly Button _belegung = new() { Flat = true, FocusMode = FocusModeEnum.None };
    private bool _prozent;
    /// <summary>Strom und Wasser: gebraucht / verfügbar (Normans Test 0.8, T-188); Klick öffnet die Versorgungsansicht.</summary>
    private readonly Button _strom = new() { Flat = true, FocusMode = FocusModeEnum.None };
    private readonly Button _wasser = new() { Flat = true, FocusMode = FocusModeEnum.None };
    private (double Sterne, int Belegt, int Zimmer, int Gaeste, int An, int Ab) _letzte;
    private readonly Dictionary<int, Button> _tempoKnoepfe = new();
    private readonly Button _bodenKnopf;
    private readonly Button _warnKnopf;

    public event Action<int>? TempoGewaehlt;
    public event Action<bool>? BodenUmgeschaltet;
    public event Action? TruemmerRaeumenGedrueckt;
    public event Action? DachRaeumenGedrueckt;
    public event Action? GeldGedrueckt;
    public event Action? VersorgungGedrueckt;
    public event Action? WarnungenGedrueckt;

    /// <summary>Rechtsklick auf ⚠: alle Warnungen einen Spieltag ausblenden (Norman 11.12.2026, T-111).</summary>
    public event Action? WarnungenAlleAus;


    /// <summary>In die Kopfleiste setzen (T-69): ohne eigenen Kasten, die Leiste ist der Kasten.</summary>
    public void InKopfleiste()
    {
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
    }

    public Uhranzeige()
    {
        Gestalten(this, Rahmenart.Planke);
        ObenRechts(this, 50);
        var zeile = _zeile;
        AddChild(zeile);
        // Warnsymbol mit Zahl der dringenden Probleme (Norman 09.12.2026, T-45); Klick oeffnet die Liste.
        _warnKnopf = Knopf("0", T("Dringende Probleme: Klick öffnet die Liste, Rechtsklick blendet alle einen Spieltag aus. In der Liste springt ein Klick zur Stelle, Rechtsklick blendet einen Eintrag aus."),
            () => WarnungenGedrueckt?.Invoke());
        // T-67 (Norman 10.12.2026): eigenes rundes Symbol unter der Leiste, das bei Problemen aufpoppt; die Oberfläche
        // hängt es selbst ein (Warnknopf).
        var rund = new StyleBoxFlat { BgColor = new Color(0.55f, 0.12f, 0.08f), BorderColor = Warngelb };
        rund.SetBorderWidthAll(3);
        rund.SetCornerRadiusAll(28);
        rund.SetContentMarginAll(10);
        foreach (var zustand in new[] { "normal", "hover", "pressed", "focus" }) _warnKnopf.AddThemeStyleboxOverride(zustand, rund);
        SchriftSetzen(_warnKnopf, 22);
        Infoleiste.Schmuecken(_warnKnopf, Infoleiste.Probleme); // eigenes Icon (Norman 25.12.2026)
        _warnKnopf.CustomMinimumSize = new Vector2(56, 56);
        _warnKnopf.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        _warnKnopf.GrowHorizontal = GrowDirection.Both;
        _warnKnopf.OffsetTop = 54;
        _warnKnopf.Visible = false;
        _warnKnopf.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }) return;
            WarnungenAlleAus?.Invoke();
            _warnKnopf.AcceptEvent();
        };
        _geld = Knopf("", T("Kontostand und was der laufende Betrieb gestern gebracht hat (Einnahmen minus laufende Kosten, ohne Bauen und Forschung). Klick öffnet die Verwaltung (Taste O)."), () => GeldGedrueckt?.Invoke());
        _geld.Flat = true;
        zeile.AddChild(_geld);
        zeile.Bezug = _geld;
        // T-184 (Normans Test 0.8): Tagesbilanz eigene Farbe – grün bei Gewinn, auch wenn die Kasse im Minus ist.
        _bilanz = Knopf("", _geld.TooltipText, () => GeldGedrueckt?.Invoke());
        _bilanz.Flat = true;
        zeile.AddChild(_bilanz);
        zeile.AddChild(_gaeste);
        zeile.AddChild(_profil);
        _belegung.Pressed += () =>
        {
            _prozent = !_prozent;
            ZeigeGaeste(_letzte.Sterne, _letzte.Belegt, _letzte.Zimmer, _letzte.Gaeste, _letzte.An, _letzte.Ab);
        };
        zeile.AddChild(_belegung);
        _strom.Pressed += () => VersorgungGedrueckt?.Invoke();
        _wasser.Pressed += () => VersorgungGedrueckt?.Invoke();
        zeile.AddChild(_strom);
        zeile.AddChild(_wasser);
        zeile.AddChild(_uhr);
        // Normans Test 0.9 Teil 2: Feste Mindestbreiten, damit die Leiste nicht springt, wenn sich eine Zahl oder die Uhrzeit ändert.
        _geld.CustomMinimumSize = new Vector2(66, 0);
        _bilanz.CustomMinimumSize = new Vector2(105, 0);
        _belegung.CustomMinimumSize = new Vector2(150, 0);
        _strom.CustomMinimumSize = _wasser.CustomMinimumSize = new Vector2(86, 0);
        _uhr.CustomMinimumSize = new Vector2(240, 0);
        _uhr.HorizontalAlignment = HorizontalAlignment.Center;
        var gruppe = new ButtonGroup();
        foreach (var (tempo, name, tipp) in new[]
        {
            (0, "II", T("Pause an/aus (Taste {0}). Das Spiel startet in Pause. Bauen geht auch in der Pause.", Tastenbelegung.Name(Tastenbelegung.Pause))),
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
        _bodenKnopf = Knopf(T("Boden zeigen"), T("Nur im Sandkasten: deckt alle Bodenschichten auf.\nIm Spiel sieht man den Boden nur dort, wo man eine Probebohrung gemacht hat."),
            () => BodenUmgeschaltet?.Invoke(_bodenKnopf!.ButtonPressed));
        _bodenKnopf.ToggleMode = true;
        zeile.AddChild(_bodenKnopf);
        _truemmerKnopf = Knopf(T("Trümmer"), T("Alle Trümmer wegräumen (kostenlos)"), () => TruemmerRaeumenGedrueckt?.Invoke());
        zeile.AddChild(_truemmerKnopf);
        // Paket Wetter (Norman R33): nur sichtbar, wenn Schnee auf den Dächern liegt.
        _dachKnopf = Knopf("", "", () => DachRaeumenGedrueckt?.Invoke());
        _dachKnopf.Visible = false;
        zeile.AddChild(_dachKnopf);
    }

    private readonly Button _dachKnopf;
    private readonly Button _truemmerKnopf;

    /// <summary>Paket Wetter: Platz in der Kopfleiste. „Trümmer räumen“ steht nur da, wenn es Trümmer gibt (im Sandkasten immer).</summary>
    public void ZeigeTruemmer(bool sichtbar) => _truemmerKnopf.Visible = sichtbar;

    internal Button DachKnopf => _dachKnopf;

    /// <summary>„Dach räumen“ zeigen, sobald ein paar Zentimeter Schnee liegen; gelb ab der Warngrenze.</summary>
    public void ZeigeSchnee(double cm, double kosten, double warnCm)
    {
        _dachKnopf.Visible = cm >= 5;
        if (!_dachKnopf.Visible) return;
        _dachKnopf.Text = T("Dach räumen ({0} cm)", Math.Round(cm));
        _dachKnopf.TooltipText = T("Schnee belastet die Dächer. Räumen kostet {0} (2 € je Meter Dach) und wird auch bei knapper Kasse erledigt.", Mass.Euro(kosten));
        if (cm >= warnCm) _dachKnopf.AddThemeColorOverride("font_color", Warngelb);
        else _dachKnopf.RemoveThemeColorOverride("font_color");
    }

    public void ZeigeSpielart(Uprise.Core.Welt.Spielart art)
    {
        bool motel = art == Uprise.Core.Welt.Spielart.Motel;
        _bodenKnopf.Visible = !motel;
        _geld.Visible = motel;
        _bilanz.Visible = motel;
        _gaeste.Visible = motel;
        if (!motel) _profil.Visible = false;
        _belegung.Visible = motel;
        _strom.Visible = _wasser.Visible = motel;
        _motel = motel;
        _warnKnopf.Visible = motel && _warnzahl > 0;
    }

    private bool _motel;
    private int _warnzahl;

    /// <summary>Das runde Warnsymbol (T-67); die Oberfläche hängt es als eigenes Element ein.</summary>
    internal Button Warnknopf => _warnKnopf;

    /// <summary>„⚠ 3“ in Gelb, bei 0 grau.</summary>
    public void ZeigeWarnzahl(int anzahl)
    {
        _warnKnopf.Text = anzahl.ToString();
        _warnKnopf.AddThemeColorOverride("font_color", Warngelb);
        bool neu = anzahl > _warnzahl;
        _warnzahl = anzahl;
        _warnKnopf.Visible = _motel && anzahl > 0;
        if (neu && _warnKnopf.IsInsideTree())
        {
            // Kurz aufpoppen, wenn ein Problem dazukommt.
            _warnKnopf.PivotOffset = _warnKnopf.Size / 2;
            var t = _warnKnopf.CreateTween();
            t.TweenProperty(_warnKnopf, "scale", new Vector2(1.35f, 1.35f), 0.15);
            t.TweenProperty(_warnKnopf, "scale", Vector2.One, 0.25);
        }
    }

    internal Vector2 WarnKnopfMitte => _warnKnopf.GetGlobalRect().GetCenter();
    internal string WarnKnopfText => _warnKnopf.Text;

    /// <summary>
    /// „3.120 €“ und „▼ −48 €/Tag“ als zwei Teile mit eigener Farbe (T-184): Kasse rot im Minus, sonst grün; Tagesbilanz
    /// grün bei Gewinn, gelb bei Verlust. Vorschau = noch kein Tag vorbei, die Bilanz ist geschaetzt.
    /// </summary>
    public void ZeigeGeld(double kontostand, double bilanz, bool vorschau, double? hochrechnung = null)
    {
        string pfeil = bilanz < 0 ? "▼" : "▲";
        _geld.Text = Mass.Euro(kontostand);
        _zeile.QueueSort();
        // Hochrechnung für heute aus dem Stand von jetzt (T-95): „≈“ statt „(geschätzt)“, Erklärung am Mauszeiger.
        _bilanz.Text = T("{0} {1}{2}/Tag", pfeil, vorschau ? "≈ " : "", Mass.EuroVorzeichen(bilanz));
        string tipp = vorschau
            ? T("Kasse und Hochrechnung für heute: was die Gäste im Haus je Nacht zahlen, minus Löhne und Betriebskosten. Ohne Bau, Forschung und Kredit. Wird alle 5 Spielminuten neu gerechnet.")
            : T("Kasse und laufender Betrieb: Schnitt der letzten 3 Tage (Zimmer und Imbiss minus Löhne und Betriebskosten, ohne Bau, Forschung und Kredit).")
              + "\n" + T("Hochrechnung, wenn es so bleibt wie jetzt: {0}/Tag", Mass.EuroVorzeichen(hochrechnung ?? bilanz));
        _geld.TooltipText = _bilanz.TooltipText = tipp;
        _geld.AddThemeColorOverride("font_color", kontostand < 0 ? Fehlerrot : Okgruen);
        _bilanz.AddThemeColorOverride("font_color", bilanz < 0 ? Warngelb : Okgruen);
    }

    /// <summary>„★★½☆☆ · 3/6 belegt“ (UI-Konzept, Statusleiste A).</summary>
    /// <param name="gaeste">Gäste im Haus; <paramref name="an"/>/<paramref name="ab"/> = gekommen/gegangen in 24 Std. (T-72).</param>
    public void ZeigeGaeste(double halbeSterne, int belegt, int zimmer, int gaeste = 0, int an = 0, int ab = 0)
    {
        _letzte = (halbeSterne, belegt, zimmer, gaeste, an, ab);
        int voll = (int)Math.Floor(halbeSterne);
        bool halb = halbeSterne - voll >= 0.5;
        string sterne = new string('★', voll) + (halb ? "½" : "") + new string('☆', Math.Max(0, 5 - voll - (halb ? 1 : 0)));
        _gaeste.Text = sterne;
        _zeile.QueueSort();
        int saldo = an - ab;
        string pfeil = saldo > 0 ? $" ▲{saldo}" : saldo < 0 ? $" ▼{-saldo}" : "";
        string belegung = _prozent && zimmer > 0
            ? T("{0} belegt", Mass.Prozent((double)belegt / zimmer))
            : T("{0}/{1} belegt", belegt, zimmer);
        _belegung.Text = T("Gäste {0}{1} · {2}", gaeste, pfeil, belegung);
        _belegung.AddThemeColorOverride("font_color", saldo < 0 ? new Color("ffb0a0") : saldo > 0 ? Okgruen : Colors.White);
        _belegung.TooltipText = T("Gäste im Haus und belegte Zimmer. Letzte 24 Std.: {0} angekommen, {1} abgereist.", an, ab)
            + "\n" + T("Klick: zwischen Anzahl und Prozent umschalten.");
    }

    /// <summary>Tooltip der Sterne mit der Wirkung des Rufs (Stufe 0.6, Teil J).</summary>
    public void RufZeigen(double ruf, double gaesteFaktor, double bereitschaftFaktor)
    {
        string text = T("Bewertung der Gäste der letzten 3 Tage") + "\n" + T("Ruf: {0:0.0} Sterne – bringt {1} Gäste", ruf, Mass.ProzentVorzeichen(gaesteFaktor - 1));
        if (bereitschaftFaktor > 1.0001) text += T(" und {0} Zahlungsbereitschaft", Mass.ProzentVorzeichen(bereitschaftFaktor - 1));
        _gaeste.TooltipText = text;
    }

    /// <summary>Paket Spezialisierung: kleines Abzeichen neben den Sternen (L15), leer ohne Profil.</summary>
    public void ProfilZeigen(string? text, string tipp, Color farbe)
    {
        _profil.Text = text ?? "";
        _profil.Visible = _gaeste.Visible && text is not null;
        _profil.TooltipText = tipp;
        _profil.AddThemeColorOverride("font_color", farbe);
    }

    internal string ProfilText => _profil.Visible ? _profil.Text : "";

    internal string GaesteText => _gaeste.Text + " · " + _belegung.Text;

    internal Vector2 GeldMitte => _geld.GetGlobalRect().GetCenter();
    /// <summary>
    /// T-188: „⚡ 14/25 kW“ = alle Räume brauchen 14 kW, das Netz liefert bis 25 kW. Gelb, wenn ein Raum leer ausgeht;
    /// der Tipp sagt, warum (ohne Anschluss oder zu wenig).
    /// </summary>
    public void ZeigeVersorgung(Uprise.Core.Versorgung.Netzbilanz strom, Uprise.Core.Versorgung.Netzbilanz wasser)
    {
        Setze(_strom, "⚡", T("Strom"), "kW", strom);
        Setze(_wasser, "💧", T("Wasser"), "l", wasser);
    }

    private static void Setze(Button knopf, string symbol, string name, string einheit, Uprise.Core.Versorgung.Netzbilanz b)
    {
        knopf.Text = $"{symbol} {b.Bedarf:0}/{b.Leistung:0} {einheit}";
        knopf.AddThemeColorOverride("font_color", b.AllesGut ? Okgruen : Warngelb);
        string tipp = T("{0}: Die Räume brauchen {1:0} {3}, das Netz liefert bis {2:0} {3} (Hausanschluss {4:0}, Technikräume {5:0}). Es kommen {6:0} {3} an.",
            name, b.Bedarf, b.Leistung, einheit, b.Hausanschluss, b.Leistung - b.Hausanschluss, b.Ankommt);
        if (b.OhneAnschluss > 0) tipp += "\n" + T("{0} Räume haben keine Leitung zum Netz – siehe Versorgungsansicht.", b.OhneAnschluss);
        if (b.ZuWenig > 0) tipp += "\n" + T("{0} Räume bekommen zu wenig (Leitung zu dünn oder Netz zu klein).", b.ZuWenig);
        knopf.TooltipText = tipp + "\n" + T("Klick: Versorgungsansicht");
    }

    internal string VersorgungText => _strom.Text + " " + _wasser.Text;

    internal IReadOnlyList<float> Grundlinien => _zeile.Grundlinien;

    internal string GeldText => _geld.Text + "  " + _bilanz.Text;

    internal int GedrueckteTempoKnoepfe => _tempoKnoepfe.Values.Count(k => k.ButtonPressed);

    internal Vector2 TempoKnopfMitte(int tempo) => _tempoKnoepfe[tempo].GetGlobalRect().GetCenter();

    public void ZeigeUhr(string uhrzeit, int tempo)
    {
        _uhr.Text = uhrzeit;
        NurDiesen(_tempoKnoepfe, tempo); // sonst leuchten 1× und 4× zugleich (T-34)
    }

    public void SetzeBoden(bool an) => _bodenKnopf.SetPressedNoSignal(an);



}
