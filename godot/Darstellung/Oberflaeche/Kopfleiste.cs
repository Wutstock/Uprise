using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Obere Leiste: Titel, Summen des Baus, Zoom, Ansichten, Beispiele, Speichern und Laden (Bauplan 0.1/0.2).</summary>
public partial class Kopfleiste : PanelContainer
{
    private readonly Label _summe = new();
    private readonly Label _zoom = new();
    private readonly Button _statikKnopf;
    private readonly Button _verformungKnopf;

    public event Action<bool>? StatikUmgeschaltet;
    public event Action<bool>? VerformungUmgeschaltet;
    public event Action<int>? BeispielGewaehlt;
    public event Action? SpeichernGedrueckt;
    public event Action? LadenGedrueckt;

    public Kopfleiste()
    {
        Gestalten(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        var zeile = Zeile(24);
        AddChild(zeile);
        zeile.AddChild(new Label { Text = "Uprise – Bau-Sandkasten (Stufe 0.3)" });
        zeile.AddChild(_summe);
        zeile.AddChild(_zoom);
        zeile.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _statikKnopf = Knopf("Statik (T)",
            "Färbt jedes Teil danach, wie viel Prozent seiner Kraft es gerade braucht:\n" +
            "grün unter 70 %, gelb bis 85 %, orange bis 100 %, rot = überlastet.\nÜberlastete Teile knarzen und brechen nach einer Weile, über 150 % sofort.",
            () => StatikUmgeschaltet?.Invoke(_statikKnopf!.ButtonPressed));
        _statikKnopf.ToggleMode = true;
        zeile.AddChild(_statikKnopf);
        _verformungKnopf = Knopf("Verformung (V)",
            "Zeichnet den Bau verbogen, so wie er unter der Last nachgibt – stark übertrieben, damit man es sieht.",
            () => VerformungUmgeschaltet?.Invoke(_verformungKnopf!.ButtonPressed));
        _verformungKnopf.ToggleMode = true;
        zeile.AddChild(_verformungKnopf);
        zeile.AddChild(Beispielauswahl());
        zeile.AddChild(Knopf("Speichern", "Bau speichern (Strg+S)", () => SpeichernGedrueckt?.Invoke()));
        zeile.AddChild(Knopf("Laden", "Gespeicherten Bau laden", () => LadenGedrueckt?.Invoke()));
    }

    internal Vector2 StatikKnopfMitte => _statikKnopf.GetGlobalRect().GetCenter();

    public void SetzeStatik(bool an) => _statikKnopf.SetPressedNoSignal(an);

    public void SetzeVerformung(bool an) => _verformungKnopf.SetPressedNoSignal(an);

    public void ZeigeZoom(float faktor) => _zoom.Text = $"Zoom {faktor * 100:0} %";

    public void ZeigeSumme(int anzahl, Kennzahlen summe, int haengend, Statikergebnis statik, int truemmer)
    {
        var teile = statik.Teile.Values.Where(t => !t.AufDemBoden).ToList();
        int ueberlastet = teile.Count(t => t.Auslastung > 1.0);
        string statikText = !statik.Berechnet ? " · Statik: nicht berechenbar"
            : teile.Count == 0 ? ""
            : $" · höchste Auslastung {Mass.Prozent(teile.Max(t => t.Auslastung))}" + (ueberlastet > 0 ? $" · {ueberlastet} überlastet ⚠" : "");
        double neigung = statik.GroessteNeigungGrad;
        string schief = neigung >= 0.1 ? $" · Schräglage {neigung.ToString("0.0", Mass.Deutsch)}°" + (neigung >= 0.5 ? " ⚠" : "") : "";
        _summe.Text = $"{anzahl} Bauteile · {Mass.Euro(summe.PreisEuro)} · {Mass.Gewicht(summe.GewichtKg)}"
            + (haengend > 0 ? $" · {haengend} hängen in der Luft" : "") + statikText + schief
            + (truemmer > 0 ? $" · {truemmer} Trümmerhaufen" : "");
        bool warnung = haengend > 0 || ueberlastet > 0 || !statik.Berechnet || neigung >= 0.5;
        _summe.AddThemeColorOverride("font_color", warnung ? Fehlerrot : Colors.White);
    }

    private OptionButton Beispielauswahl()
    {
        var auswahl = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            TooltipText = "Fertigen Bau zu einem Prüffall laden (ersetzt den jetzigen Bau)",
            FitToLongestItem = false,
            ClipText = true,
            CustomMinimumSize = new Vector2(190, 0),
        };
        auswahl.AddItem("Beispiel laden …");
        foreach (var b in Beispielbauten.Alle) auswahl.AddItem(b.Name);
        auswahl.ItemSelected += i =>
        {
            if (i > 0) BeispielGewaehlt?.Invoke((int)i - 1);
            auswahl.Select(0);
        };
        return auswahl;
    }
}
