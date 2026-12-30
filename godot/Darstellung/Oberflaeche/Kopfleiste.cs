using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Obere Leiste: Titel, Summen des Baus, Zoom, Ansichten, Beispiele (Bauplan 0.1/0.2; Speichern und Laden seit T-116 im Esc-Menü).</summary>
public partial class Kopfleiste : PanelContainer
{
    private readonly Label _summe = new();
    /// <summary>Platz in der Mitte der Leiste (Statusleiste).</summary>
    public HBoxContainer Mitte { get; } = new();
    private bool _motel;
    private readonly Label _titel = new();
    private readonly OptionButton _beispiele;
    private readonly Button _statikKnopf;
    private readonly Button _verformungKnopf;

    /// <summary>Knopf „Ansicht ▾“: Auswahlliste der Ansichten (UI-Konzept 6).</summary>
    public event Action? AnsichtenGedrueckt;
    public event Action<bool>? VerformungUmgeschaltet;
    public event Action<int>? BeispielGewaehlt;

    public Kopfleiste()
    {
        Gestalten(this, Rahmenart.Planke);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        var zeile = Zeile(6); // eng, damit bei 1600 Pixeln auch „Trümmer räumen“ noch passt
        AddChild(zeile);
        zeile.AddChild(_titel);
        // Die Zusammenfassung darf schrumpfen (mit „…“), damit die Knöpfe rechts nie aus dem Bild rutschen (T-69).
        _summe.ClipText = true;
        _summe.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _summe.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _summe.MouseFilter = MouseFilterEnum.Pass;
        _summe.Resized += () => _summe.SelfModulate = _summe.Size.X < 60 ? Colors.Transparent : Colors.White; // kein einzelner abgeschnittener Buchstabe
        zeile.AddChild(_summe);
        // Mitte: die Statusleiste (Geld, Sterne, Belegung, Uhr, Tempo) sitzt im Motel hier oben (Norman 10.12.2026, T-69).
        Mitte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Mitte.Alignment = BoxContainer.AlignmentMode.Center;
        zeile.AddChild(Mitte);
        _statikKnopf = Knopf(T("Ansicht: Normal ▾"),
            T("Ansichten wählen: Normal, Statik und im Motel Geld.\n{0} kurz antippen = zwischen Normal und der letzten Ansicht wechseln, {0} halten = Liste.\n", Tastenbelegung.Name(Tastenbelegung.StatikAnsicht)) +
            T("Statik färbt jedes Teil danach, wie viel Prozent seiner Kraft es braucht:\ngrün unter 70 %, gelb bis 85 %, orange bis 100 %, rot = überlastet."),
            () => AnsichtenGedrueckt?.Invoke());
        _statikKnopf.CustomMinimumSize = new Vector2(180, 0); // Normans Test 0.9 Teil 2: Leiste springt nicht beim Ansichtswechsel
        zeile.AddChild(_statikKnopf);
        _verformungKnopf = Knopf(T("Verformung (V)"),
            T("Zeichnet den Bau verbogen, so wie er unter der Last nachgibt – stark übertrieben, damit man es sieht."),
            () => VerformungUmgeschaltet?.Invoke(_verformungKnopf!.ButtonPressed));
        _verformungKnopf.ToggleMode = true;
        zeile.AddChild(_verformungKnopf);
        _beispiele = Beispielauswahl();
        zeile.AddChild(_beispiele);
    }

    /// <param name="hotelname">Name des eigenen Hauses, steht im Motel vorne (Norman 09.12.2026, T-40).</param>
    public void ZeigeSpielart(Spielart art, string hotelname = "")
    {
        _titel.Text = art == Spielart.Motel ? hotelname : T("Bau-Sandkasten");
        if (art == Spielart.Motel) SchriftSetzen(_titel, 20);
        else SchriftSetzen(_titel, 16);
        _beispiele.Visible = art == Spielart.Sandkasten;
        _verformungKnopf.Visible = art == Spielart.Sandkasten; // im Motel steht er in der Legende der Statik-Ansicht, sonst ragt die Leiste rechts hinaus
        _motel = art == Spielart.Motel;
    }

    internal string Titel => _titel.Text;

    internal Vector2 StatikKnopfMitte => _statikKnopf.GetGlobalRect().GetCenter();

    public void SetzeAnsicht(string name) => _statikKnopf.Text = T("Ansicht: {0} ▾", name);

    internal Vector2 AnsichtKnopfUnten => _statikKnopf.GetGlobalRect().Position + new Vector2(0, _statikKnopf.Size.Y);

    public void SetzeVerformung(bool an) => _verformungKnopf.SetPressedNoSignal(an);

    public void ZeigeSumme(int anzahl, Kennzahlen summe, int haengend, Statikergebnis statik, int truemmer)
    {
        var teile = statik.Teile.Values.Where(t => !t.AufDemBoden).ToList();
        int ueberlastet = teile.Count(t => t.Auslastung > 1.0);
        string statikText = !statik.Berechnet ? T(" · Statik: nicht berechenbar")
            : teile.Count == 0 ? ""
            : T(" · höchste Auslastung {0}", Mass.Prozent(teile.Max(t => t.Auslastung))) + (ueberlastet > 0 ? T(" · {0} überlastet ⚠", ueberlastet) : "");
        double neigung = statik.GroessteNeigungGrad;
        string schief = neigung >= 0.1 ? T(" · Schräglage {0}°", neigung.ToString("0.0", Mass.Deutsch)) + (neigung >= 0.5 ? " ⚠" : "") : "";
        _summe.Text = T("{0} Bauteile · {1} · {2}", anzahl, Mass.Euro(summe.PreisEuro), Mass.Gewicht(summe.GewichtKg))
            + (haengend > 0 ? T(" · {0} hängen in der Luft", haengend) : "") + statikText + schief
            + (truemmer > 0 ? T(" · {0} Trümmerhaufen", truemmer) : "");
        bool warnung = haengend > 0 || ueberlastet > 0 || !statik.Berechnet || neigung >= 0.5;
        _summe.AddThemeColorOverride("font_color", warnung ? Fehlerrot : Colors.White);
        // Im Motel stehen Bauteile, Preis und Gewicht nicht mehr oben (T-71), nur noch Warnungen.
        if (_motel)
        {
            _summe.Text = string.Join(" · ", new[]
            {
                haengend > 0 ? T("{0} hängen in der Luft", haengend) : null,
                ueberlastet > 0 ? T("{0} überlastet ⚠", ueberlastet) : null,
                !statik.Berechnet ? T("Statik: nicht berechenbar") : null,
                neigung >= 0.5 ? T("Schräglage {0}° ⚠", neigung.ToString("0.0", Mass.Deutsch)) : null,
            }.Where(t => t is not null));
        }
        _summe.TooltipText = _summe.Text; // gekürzter Text: ganz beim Drüberfahren
    }

    private OptionButton Beispielauswahl()
    {
        var auswahl = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            TooltipText = T("Fertigen Bau zu einem Prüffall laden (ersetzt den jetzigen Bau)"),
            FitToLongestItem = false,
            ClipText = true,
            CustomMinimumSize = new Vector2(120, 0), // schmal, damit Speichern/Laden in die Leiste passen (T-69)
        };
        auswahl.AddItem(T("Beispiele"));
        foreach (var b in Beispielbauten.Alle) auswahl.AddItem(b.Name);
        auswahl.ItemSelected += i =>
        {
            if (i > 0) BeispielGewaehlt?.Invoke((int)i - 1);
            auswahl.Select(0);
        };
        return auswahl;
    }
}
