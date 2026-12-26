using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Umgebung;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Tafel neben der Umgebungskarte: was bekannt ist, der gewählte Ort mit Preis und Wirkung
/// oder der Ausflug, und der passende Knopf dazu.</summary>
public partial class Umgebungstafel : PanelContainer
{
    public const float Breite = 380;

    private readonly Label _stand = Absatz(), _auswahl = Absatz(), _orte = Absatz();
    private readonly Button _los;
    private (double XKm, double YKm)? _ziel;
    private Ort? _ort;

    public event Action<double, double>? AusflugGewuenscht;
    public event Action<Ort>? AnbindungGewuenscht;

    public Umgebungstafel()
    {
        Gestalten(this);
        CustomMinimumSize = new Vector2(Breite, 0);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 10);
        AddChild(spalte);
        var kopf = new Label { Text = T("Umgebung") };
        SchriftSetzen(kopf, 18);
        spalte.AddChild(kopf);
        spalte.AddChild(_stand);
        spalte.AddChild(new HSeparator());
        spalte.AddChild(_auswahl);
        _los = Knopf("", "", () =>
        {
            if (_ort is { } o) AnbindungGewuenscht?.Invoke(o);
            else if (_ziel is { } z) AusflugGewuenscht?.Invoke(z.XKm, z.YKm);
        });
        spalte.AddChild(_los);
        spalte.AddChild(new HSeparator());
        spalte.AddChild(_orte);
    }

    private static Label Absatz()
    {
        var l = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Breite - 40, 0) };
        SchriftSetzen(l, 14);
        return l;
    }

    /// <summary>Tafel füllen: für einen gewählten Ort, sonst für das Ausflugsziel.</summary>
    public void Zeigen(Spielwelt w, (double XKm, double YKm)? ziel, Ort? ort)
    {
        var e = w.Umgebung;
        _ziel = ziel;
        _ort = ort;
        _stand.Text = T("Bekannt sind {0} km rund ums Haus. Mit jeder Übernachtung erzählen Gäste mehr, und der Nebel weicht zurück.",
            e.UmkreisKm.ToString("0.0", Mass.Deutsch));
        _stand.Visible = ort is null; // ein Ort braucht den Platz, sonst reicht die Tafel unter die Leiste
        if (ort is not null) OrtZeigen(w, ort);
        else AusflugZeigen(e, w.Kalender.Tag, ziel);
        var orte = e.Bekannte.ToList();
        _orte.Text = T("Entdeckte Orte: {0} von {1}", orte.Count, e.Landschaft.Orte.Count) + "\n"
            + string.Join("\n", orte.Select(o => (w.Ortsanbindung.IstAngebunden(o) ? "✓ " : "• ") + T("{0} ({1}), {2} km", o.Name, Erkundung.Artname(o.Art), Math.Round(o.EntfernungKm))));
        ResetSize();
    }

    /// <summary>Preis und Wirkung eines Orts; sagt ehrlich, wer noch nicht kommt und wann es sich nicht lohnt.</summary>
    private void OrtZeigen(Spielwelt w, Ort o)
    {
        var angebot = w.Ortsanbindung.Angebot(o);
        bool da = w.Ortsanbindung.IstAngebunden(o);
        var zeilen = new List<string> { T("{0} ({1})", o.Name, Erkundung.Artname(o.Art)) + (da ? " ✓ " + T("angebunden") : "") };
        foreach (var (klasseId, jeTag) in angebot.JeTag)
        {
            var klasse = w.Gaeste.Regeln.Klasse(klasseId);
            string zeile = T("+{0} {1} am Tag", jeTag.ToString("0.0#", Mass.Deutsch), klasse.Mehrzahl);
            if (!w.KlasseKommt(klasseId))
                zeile += T(" – kommen erst mit: {0}", string.Join(", ", w.Klassen.Bedingungen(klasse, w.Bewertung.RufWirksam).Where(b => !b.Erfuellt).Select(b => b.Text)));
            zeilen.Add(zeile);
        }
        if (o.Art == Ortsart.Ausflug) zeilen.Add(T("Im Sommer mehr, im Winter weniger."));
        if (w.Gaeste.ZimmerAnzahl > 0 && w.Gaeste.BelegteZimmer.Count >= w.Gaeste.ZimmerAnzahl)
            zeilen.Add(T("⚠ Dein Haus ist gerade voll. Mehr Gäste bringen erst etwas, wenn Zimmer frei sind."));
        _auswahl.Text = string.Join("\n", zeilen);
        _los.Text = da ? T("Schon angebunden") : T("Anbinden (einmalig {0})", Mass.Euro(angebot.Preis));
        _los.Disabled = da;
    }

    private void AusflugZeigen(Erkundung e, int heute, (double XKm, double YKm)? ziel)
    {
        string? grund = ziel is { } z ? e.Grund(z.XKm, z.YKm) : null;
        _auswahl.Text = e.Unterwegs is { } a
            ? T("Ein Ausflug ist unterwegs. Er ist in {0} Tagen zurück.", Math.Max(0, a.RueckkehrTag - heute))
            : e.AllesBekannt ? T("Du kennst die ganze Gegend. Ein Ausflug bringt nichts Neues mehr.")
            : ziel is null ? T("Klick auf einen Ort, um ihn anzubinden, oder in den Nebel, um jemanden dorthin zu schicken.")
            : grund ?? T("Ausflug {0} km weit. Danach siehst du den Weg dorthin und alles daneben.",
                Math.Round(Math.Sqrt(ziel.Value.XKm * ziel.Value.XKm + ziel.Value.YKm * ziel.Value.YKm)));
        _los.Text = T("Ausflug losschicken ({0}, {1} Tage)", Mass.Euro(e.Ausflugsregeln.Preis), e.Ausflugsregeln.Tage);
        _los.Disabled = ziel is null || grund is not null || e.Unterwegs is not null;
    }

    internal Vector2 LosMitte => _los.GetGlobalRect().GetCenter();
    internal bool LosMoeglich => !_los.Disabled;
    internal string Text => _stand.Text + "\n" + _auswahl.Text + "\n" + _orte.Text;
}
