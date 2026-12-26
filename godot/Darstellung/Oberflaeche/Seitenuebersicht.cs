using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Hilfe;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Klapp-Übersicht am rechten Rand neben der Turmübersicht (Norman 09.12.2026, R7-1, T-44): „Wird gebaut“, „Wird geforscht“,
/// „Personal“, jeder Bereich einzeln auf- und zuklappbar, zum Start zugeklappt. Inhalt aus <see cref="Laufendes"/>.
/// </summary>
public partial class Seitenuebersicht : PanelContainer
{
    private const double Takt = 0.5;
    /// <summary>Unter der Turmübersicht am rechten Rand.</summary>
    private const float LascheOben = Seitenleiste.Oben, LascheBreite = 28;
    private readonly List<Bereich> _bereiche = new();
    private double _bisNaechstes;

    /// <summary>Die laufende Spielwelt; ohne Welt oder im Sandkasten bleibt die Übersicht verborgen.</summary>
    public Spielwelt? Welt { get; set; }

    /// <summary>
    /// Lasche am rechten Bildschirmrand (Norman 10.12.2026, T-66): Die Übersicht ist versteckt und fährt per Klick heraus.
    /// Wird von der Oberfläche neben die Übersicht gehängt.
    /// </summary>
    public Button Lasche { get; }

    /// <summary>Ist die Übersicht ausgeklappt?</summary>
    public bool Ausgeklappt { get; private set; }

    public void Ausklappen(bool an)
    {
        Ausgeklappt = an;
        Auffrischen();
    }

    /// <summary>Icon einer Rubrik in der Seitenleiste (Norman 22.12.2026): genau diese Rubrik aufgeklappt zeigen; ist sie das
    /// schon, klappt die Übersicht wieder zu.</summary>
    public void Rubrik(int i)
    {
        if (Ausgeklappt && Offen(i))
        {
            Ausklappen(false);
            return;
        }
        for (int k = 0; k < _bereiche.Count; k++) _bereiche[k].Aufklappen(k == i);
        Ausklappen(true);
        RubrikGeoeffnet?.Invoke();
    }

    /// <summary>Eine Rubrik ist aufgeklappt (die Oberfläche schließt dann die Baumenü-Klappe am selben Platz).</summary>
    public event Action? RubrikGeoeffnet;

    /// <summary>Die echte Bauliste der Baufirma (✕, Ziehen) steht unter „Wird gebaut“ (T-68).</summary>
    public void BaulisteEinsetzen(Control liste) => _bereiche[0].Eigene(liste);

    /// <summary>T-147: Forschungs-Warteschlange zum Ziehen unter „Wird geforscht“.</summary>
    public void ForschungEinsetzen(Control liste) => _bereiche[1].Eigene(liste);

    /// <summary>Oberkante und zusätzlicher Abstand nach links (große Turmübersicht).</summary>
    public void Platz(float oben, float rand)
    {
        OffsetTop = OffsetBottom = oben;
        OffsetLeft = OffsetRight = -(Seitenleiste.Breite + 4) - rand;
    }

    public Seitenuebersicht()
    {
        Gestalten(this);
        ObenRechts(this, LascheOben);
        OffsetRight = -(Seitenleiste.Breite + 4); // links neben der Seitenleiste (Norman 22.12.2026)
        Visible = false;
        Lasche = UiBaukasten.Knopf("◂", T("Übersicht: was gebaut und geforscht wird, Personal. Klick klappt sie heraus oder weg."),
            () => Ausklappen(!Ausgeklappt));
        Lasche.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        Lasche.GrowHorizontal = GrowDirection.Begin;
        Lasche.OffsetTop = LascheOben;
        Lasche.OffsetRight = 0;
        Lasche.CustomMinimumSize = new Vector2(LascheBreite, 96);
        Lasche.Visible = false;
        // T-84: Beim Überfahren fährt der Griff ein Stück heraus, beim Verlassen wieder zurück.
        Lasche.MouseEntered += () => LascheGleiten(LascheHeraus);
        Lasche.MouseExited += () => LascheGleiten(0);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 2);
        AddChild(spalte);
        foreach (var (titel, inhalt) in new (string, Func<Spielwelt, IReadOnlyList<Laufzeile>>)[]
        {
            (T("Wird gebaut"), Laufendes.Bau),
            (T("Wird geforscht"), Laufendes.Forschung),
            (T("Personal"), Laufendes.Personal),
        })
        {
            var b = new Bereich(titel, inhalt, id => AkteGewuenscht?.Invoke(id));
            _bereiche.Add(b);
            spalte.AddChild(b.Kopf);
            spalte.AddChild(b.Inhalt);
        }
    }

    /// <summary>Wie weit der Griff beim Überfahren herausfährt (T-84).</summary>
    private const float LascheHeraus = 10;

    private void LascheGleiten(float heraus)
    {
        var t = Lasche.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        t.TweenProperty(Lasche, "offset_left", -(LascheBreite + heraus), 0.15);
    }

    /// <summary>Fuer die Eingabeprobe: wie weit der Griff gerade heraussteht.</summary>
    internal float LascheBreiteJetzt => Lasche.Size.X;

    /// <summary>Klick auf eine Person unter „Personal“: Personalakte öffnen (T-77).</summary>
    public event Action<int>? AkteGewuenscht;

    public override void _Process(double delta)
    {
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0) return;
        _bisNaechstes = Takt;
        Auffrischen();
    }

    public void Auffrischen()
    {
        bool motel = Welt is { Art: Spielart.Motel };
        Lasche.Visible = motel && IsProcessing();
        Lasche.Text = Ausgeklappt ? "▸" : "◂";
        Visible = motel && Ausgeklappt && IsProcessing();
        if (!Visible) return;
        foreach (var b in _bereiche) b.Zeigen(Welt!);
    }

    /// <summary>Fuer die Eingabeprobe.</summary>
    internal Vector2 KopfMitte(int i) => _bereiche[i].Kopf.GetGlobalRect().GetCenter();
    internal bool Offen(int i) => _bereiche[i].Inhalt.Visible;
    internal string KopfText(int i) => _bereiche[i].Kopf.Text;
    internal int Zeilen(int i) => _bereiche[i].Inhalt.GetChildCount();
    internal Vector2 LascheMitte => Lasche.GetGlobalRect().GetCenter();

    /// <summary>Ein aufklappbarer Bereich: Kopf „▸ Wird gebaut (2)“ und darunter die Zeilen mit Fortschrittsbalken.</summary>
    private sealed class Bereich
    {
        private readonly string _titel;
        private readonly Func<Spielwelt, IReadOnlyList<Laufzeile>> _inhalt;
        private IReadOnlyList<Laufzeile> _zuletzt = Array.Empty<Laufzeile>();

        private readonly Action<int> _akte;

        public Bereich(string titel, Func<Spielwelt, IReadOnlyList<Laufzeile>> inhalt, Action<int> akte)
        {
            _titel = titel;
            _inhalt = inhalt;
            _akte = akte;
            Kopf = UiBaukasten.Knopf("", T("Klick: auf- oder zuklappen"), Umschalten);
            UiBaukasten.Zeilenstil(Kopf); // T-86
            Inhalt.Visible = false;
        }

        public Button Kopf { get; }
        public VBoxContainer Inhalt { get; } = new();
        private Control? _eigene;
        private readonly Label _nichts = new() { Text = T("– nichts –") };

        /// <summary>Statt einfacher Zeilen ein eigenes Element zeigen (Bauliste mit ✕ und Ziehen).</summary>
        public void Eigene(Control c)
        {
            foreach (var k in Inhalt.GetChildren()) k.QueueFree();
            _eigene = c;
            SchriftSetzen(_nichts, 13);
            Inhalt.AddChild(_nichts);
            c.GetParent()?.RemoveChild(c);
            Inhalt.AddChild(c);
        }

        public void Aufklappen(bool an)
        {
            Inhalt.Visible = an;
            KopfSetzen();
        }

        private void Umschalten()
        {
            Inhalt.Visible = !Inhalt.Visible;
            KopfSetzen();
        }

        private void KopfSetzen() => Kopf.Text = $"{(Inhalt.Visible ? "▾" : "▸")} {_titel} ({_zuletzt.Count})";

        public void Zeigen(Spielwelt w)
        {
            var neu = _inhalt(w);
            bool gleich = neu.Select(z => z.Text).SequenceEqual(_zuletzt.Select(z => z.Text));
            _zuletzt = neu;
            KopfSetzen();
            if (_eigene is not null)
            {
                _nichts.Visible = neu.Count == 0;
                return;
            }
            if (gleich && Inhalt.GetChildCount() > 0) return;
            foreach (var k in Inhalt.GetChildren()) k.QueueFree();
            if (neu.Count == 0) Inhalt.AddChild(Zeile(T("– nichts –"), null));
            foreach (var z in neu) Inhalt.AddChild(Zeile(z, _akte));
        }

        private static Control Zeile(string text, double? anteil) => Zeile(new Laufzeile(text, anteil), null);

        private static Control Zeile(Laufzeile z, Action<int>? akte)
        {
            var (text, anteil) = (z.Text, z.Anteil);
            var spalte = new VBoxContainer();
            if (z.PersonId is { } id && akte is not null)
            {
                var k = UiBaukasten.Knopf("👤 " + text, T("Personalakte öffnen"), () => akte(id));
                UiBaukasten.Zeilenstil(k); // T-86
                SchriftSetzen(k, 13);
                spalte.AddChild(k);
                return spalte;
            }
            var l = new Label { Text = text };
            SchriftSetzen(l, 13);
            spalte.AddChild(l);
            if (anteil is { } a)
                spalte.AddChild(new ProgressBar { MinValue = 0, MaxValue = 1, Step = 0.01, Value = a, ShowPercentage = false, CustomMinimumSize = new Vector2(180, 6) });
            return spalte;
        }
    }
}
