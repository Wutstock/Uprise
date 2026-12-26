using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Umgebung;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Tafel neben der Umgebungskarte: was bekannt ist, der laufende Ausflug und der Knopf zum Losschicken.</summary>
public partial class Umgebungstafel : PanelContainer
{
    public const float Breite = 380;

    private readonly Label _stand = Absatz(), _auswahl = Absatz(), _orte = Absatz();
    private readonly Button _los;
    private (double XKm, double YKm)? _ziel;

    public event Action<double, double>? AusflugGewuenscht;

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
            if (_ziel is { } z) AusflugGewuenscht?.Invoke(z.XKm, z.YKm);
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

    public void Zeigen(Erkundung e, int heute, (double XKm, double YKm)? ziel)
    {
        _ziel = ziel;
        _stand.Text = T("Bekannt sind {0} km rund ums Haus. Mit jeder Übernachtung erzählen Gäste mehr, und der Nebel weicht zurück.",
            e.UmkreisKm.ToString("0.0", Mass.Deutsch));
        string? grund = ziel is { } z ? e.Grund(z.XKm, z.YKm) : null;
        _auswahl.Text = e.Unterwegs is { } a
            ? T("Ein Ausflug ist unterwegs. Er ist in {0} Tagen zurück.", Math.Max(0, a.RueckkehrTag - heute))
            : e.AllesBekannt ? T("Du kennst die ganze Gegend. Ein Ausflug bringt nichts Neues mehr.")
            : ziel is null ? T("Klick in den Nebel, um jemanden dorthin zu schicken.")
            : grund ?? T("Ausflug {0} km weit. Danach siehst du den Weg dorthin und alles daneben.",
                Math.Round(Math.Sqrt(ziel.Value.XKm * ziel.Value.XKm + ziel.Value.YKm * ziel.Value.YKm)));
        _los.Text = T("Ausflug losschicken ({0}, {1} Tage)", Mass.Euro(e.Ausflugsregeln.Preis), e.Ausflugsregeln.Tage);
        _los.Disabled = ziel is null || grund is not null || e.Unterwegs is not null;
        var orte = e.Bekannte.ToList();
        _orte.Text = T("Entdeckte Orte: {0} von {1}", orte.Count, e.Landschaft.Orte.Count) + "\n"
            + string.Join("\n", orte.Select(o => T("• {0} ({1}), {2} km", o.Name, Erkundung.Artname(o.Art), Math.Round(o.EntfernungKm))));
        ResetSize();
    }

    internal Vector2 LosMitte => _los.GetGlobalRect().GetCenter();
    internal bool LosMoeglich => !_los.Disabled;
    internal string Text => _stand.Text + "\n" + _auswahl.Text + "\n" + _orte.Text;
}
