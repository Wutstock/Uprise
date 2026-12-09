using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Pleite (Bauplan 0.4, Abschnitt 10): Das Spiel endet. „Weiter mit letztem Spielstand“ oder „Hauptmenü“; der Jahresbericht
/// steht in der Verwaltung, die dahinter offen bleibt.
/// </summary>
public partial class Pleitefenster : Menue
{
    private readonly Button _laden;

    public event Action? LadenGedrueckt;
    public event Action? HauptmenueGedrueckt;

    public Pleitefenster() : base(T("Pleite"), 0.5f)
    {
        _laden = Eintrag(T("Weiter mit letztem Spielstand"), T("Den zuletzt gespeicherten Stand laden"), () => LadenGedrueckt?.Invoke());
        Hauptmenue = Eintrag(T("Hauptmenü"), T("Zurück ins Hauptmenü"), () => HauptmenueGedrueckt?.Invoke());
    }

    internal Button Hauptmenue { get; }

    public void Zeigen(string text, bool spielstandDa)
    {
        Untertitel = text;
        _laden.Disabled = !spielstandDa;
        Visible = true;
    }
}
