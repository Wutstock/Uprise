using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Dienstleister“ der Verwaltung (UI-Konzept 8): Baufirma mit ihren Bauauftraegen und dem zweiten Bautrupp zum
/// Dazumieten, dazu Reinigung und Wartung mit ihren Kosten. Die Bauauftraege stehen hier mit drin (Annahme H-A4).
/// </summary>
public partial class Dienstleisterseite : VBoxContainer
{
    private readonly RichTextLabel _text = new() { BbcodeEnabled = true, FitContent = true, CustomMinimumSize = new Vector2(600, 0) };
    private readonly Button _trupp;
    private readonly Button _reinigung;

    /// <summary>Gewuenschte Zahl der Bautrupps.</summary>
    public event Action<int>? TruppsGewuenscht;

    /// <summary>Reinigungsfirma buchen (true) oder abbestellen (false), Stufe 0.6 Teil A.</summary>
    public event Action<bool>? ReinigungsfirmaGewuenscht;

    public Dienstleisterseite()
    {
        Name = T("Dienstleister");
        AddThemeConstantOverride("separation", 8);
        AddChild(_text);
        _trupp = Knopf("", T("Ein zweiter Bautrupp baut gleichzeitig an einer anderen Stelle."), () => TruppsGewuenscht?.Invoke(_zweiter ? 1 : 2));
        AddChild(_trupp);
        _reinigung = Knopf("", T("Die Reinigungsfirma putzt jeden Morgen alle Zimmer und Gemeinschaftsräume. Ohne sie putzt nur eigenes Personal, sonst wird es schmutzig."),
            () => ReinigungsfirmaGewuenscht?.Invoke(!_firma));
        AddChild(_reinigung);
    }

    private bool _zweiter;
    private bool _firma;

    private const char Zeilenende = (char)10;

    public void Fuellen(Spielwelt w)
    {
        var f = w.Baufirma;
        _zweiter = f.Trupps > 1;
        var s = w.Betriebskosten.Saetze;
        double k = w.Schwierigkeit.Kosten;
        _firma = w.Sauberkeit.FirmaGebucht;
        _reinigung.Text = _firma ? T("Reinigungsfirma abbestellen") : T("Reinigungsfirma wieder buchen");
        _trupp.Text = _zweiter ? T("Zweiten Bautrupp abbestellen") : T("Zweiten Bautrupp mieten ({0} am Tag)", Mass.Euro(s.ZweiterBautruppJeTag * k));
        var t = new System.Text.StringBuilder();
        t.Append(T("[b]Baufirma[/b] · {0} Bautrupp(s)", f.Trupps)).Append('\n');
        if (f.Auftraege.Count == 0) t.Append(T("Keine Bauaufträge.")).Append('\n');
        var inArbeit = f.InArbeit.Select(a => a.Id).ToHashSet();
        foreach (var a in f.Auftraege)
            t.Append(T("· {0} – {1}, noch {2}{3}", a.Titel, Mass.Prozent(a.Fortschritt), Mass.Bauzeit(a.RestStunden, 0),
                inArbeit.Contains(a.Id) ? "" : T(" (wartet)"))).Append(Zeilenende);
        t.Append('\n');
        t.Append(T("[b]Wartung[/b] · {0} je Raum am Tag{1}", Mass.Euro(s.WartungJeRaumUndTag * k * (1 - w.Betriebskosten.Wartungsrabatt())),
            w.Betriebskosten.Wartungsrabatt() > 0 ? T(" (30 % günstiger dank Hausmeister)") : "")).Append(Zeilenende);
        t.Append(_firma
            ? T("[b]Reinigungsfirma[/b] · {0} je belegter Nacht, {1} je Gemeinschaftsraum am Tag; putzt jeden Morgen alles",
                Mass.Euro(s.ReinigungJeBelegterNacht * k), Mass.Euro(s.ReinigungJeGemeinschaftsraumUndTag * k))
            : T("[b]Reinigungsfirma[/b] · abbestellt – die Räume werden schmutzig, bis jemand putzt")).Append(Zeilenende);
        int kraefte = w.Personal.Anzahl(Uprise.Core.Betrieb.Reinigungsplan.Rolle);
        if (kraefte > 0)
            t.Append(T("[b]Eigene Reinigung[/b] · {0} Kraft/Kräfte, schaffen {1:0} Räume am Tag{2}; gestern {3} geputzt, die Firma macht den Rest",
                kraefte, w.Reinigung.Leistung(w.Personal.Team), w.Reinigung.HatAbstellraum ? "" : T(" (ohne Abstellraum nur halb so viel)"),
                w.Reinigung.HeuteGeputzt.Count)).Append(Zeilenende);
        else if (!w.Forschung.Erforscht("hauswirtschaft1"))
            t.Append(T("[color=#9aa]Eigenes Reinigungspersonal gibt es nach der Forschung „Hauswirtschaft 1“.[/color]")).Append(Zeilenende);
        _text.Text = t.ToString();
    }

    internal Vector2 ReinigungKnopfMitte => _reinigung.GetGlobalRect().GetCenter();
    internal Vector2 TruppKnopfMitte => _trupp.GetGlobalRect().GetCenter();
}
