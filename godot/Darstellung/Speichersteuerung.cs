using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Einstellungen;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Alles ums Speichern und Laden (Norman 11.12.2026, Paket „Optionen und Speichern“): Spielstände mit Namen über das
/// Esc-Menü (T-116), Strg+S unter dem letzten Namen, F9 schnell, automatisch alle paar Spielstunden (T-117, in den
/// Optionen einstellbar, steht in der Einstellungsdatei) und der Fundament-Modus ohne eigenes Speichern und Laden (T-118).
/// </summary>
internal sealed class Speichersteuerung
{
    private const string Pfad = "user://einstellungen.cfg";
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;
    private readonly Autospeichern _auto = new();

    public Speichersteuerung(Spielwelt welt, Oberflaeche ui)
    {
        _welt = welt;
        _ui = ui;
        var datei = new ConfigFile();
        if (datei.Load(Pfad) == Error.Ok) _auto.Stunden = (int)datei.GetValue("spiel", "autospeichern", Autospeichern.Standard);
        _ui.Optionen.AutospeichernAnzeigen(_auto.Stunden);
        _ui.Optionen.AutospeichernGeaendert += StundenSetzen;
        _ui.Speicherfenster.SpeichernGewaehlt += SpeichernUnter;
        _ui.Speicherfenster.LadenGewaehlt += AusListeLaden;
    }

    public Spielstandablage Ablage { get; } = new();

    /// <summary>Gibt es einen Stand für „Weiterspielen“?</summary>
    public bool Vorhanden => Ablage.Vorhanden;

    /// <summary>Wird gerade gespeichert (für die Eingabeprobe: wie oft automatisch)?</summary>
    internal int AutomatischGespeichert { get; private set; }

    /// <summary>Nach Neues Spiel, Sandkasten oder Laden: Zähler neu, Menüknöpfe passend zum Fundament-Modus.</summary>
    public void NachNeuemSpiel(bool geladen)
    {
        if (!geladen) Ablage.NamenVergessen();
        _auto.Beginnen(_welt.Bauwerk.Spielminuten);
        _ui.Pausemenue.Fundament(_welt.FundamentModus);
        if (_welt.FundamentModus && !geladen) Automatisch(); // die eine Datei gibt es von Anfang an
    }

    /// <summary>Jedes Bild: Ist es Zeit, automatisch zu speichern? Nur im Motel (der Sandkasten läuft ohne Uhr-Ziel).</summary>
    public void Takt()
    {
        if (_welt.Art != Spielart.Motel || _welt.Pleite.Pleite && !_welt.FundamentModus) return;
        if (_auto.Faellig(_welt.Bauwerk.Spielminuten, _welt.FundamentModus)) Automatisch();
    }

    /// <summary>Strg+S: unter dem letzten Namen; beim ersten Mal unter dem Namen des Hauses bzw. „Sandkasten“.</summary>
    public void Schnell()
    {
        if (FundamentMelden()) return;
        string name = Ablage.AktuellerName ?? (_welt.Art == Spielart.Motel ? _welt.Hotelname : T("Sandkasten"));
        Melden(Ablage.Speichern(_welt, name));
    }

    /// <summary>F9 (T-117, Norman 22.12.2026: vorher F5).</summary>
    public void Schnellspeichern()
    {
        if (FundamentMelden()) return;
        Melden(Ablage.Schnellspeichern(_welt));
    }

    /// <summary>Beim Verlassen (Hauptmenü, Beenden): im Fundament-Modus noch einmal speichern.</summary>
    public void BeimVerlassen()
    {
        if (_welt.FundamentModus) Automatisch();
    }

    public void FensterSpeichern()
    {
        if (FundamentMelden()) return;
        _ui.SpeicherfensterVorbereiten();
        _ui.Speicherfenster.ZumSpeichern(Ablage.Liste(),
            Ablage.AktuellerName ?? (_welt.Art == Spielart.Motel ? _welt.Hotelname : T("Sandkasten")), Spielstandablage.Gruppe(_welt));
    }

    /// <summary>Liste zum Laden; aus einem laufenden Fundament-Spiel heraus nicht (T-118).</summary>
    public void FensterLaden()
    {
        if (!_ui.Hauptmenue.Visible && FundamentMelden()) return;
        _ui.SpeicherfensterVorbereiten();
        _ui.Speicherfenster.ZumLaden(Ablage.Liste(), Spielstandablage.Gruppe(_welt));
    }

    /// <summary>„Weiterspielen“: den neuesten Stand laden.</summary>
    public bool NeuestenLaden()
    {
        var neuester = Ablage.Liste().FirstOrDefault();
        if (neuester is null)
        {
            _ui.Meldung(T("Es gibt noch keinen gespeicherten Stand."), fehler: true);
            return false;
        }
        return Laden(neuester);
    }

    private void AusListeLaden(Spielstandeintrag eintrag)
    {
        if (!Laden(eintrag)) return;
        _ui.SpeicherfensterSchliessen(menueWiederZeigen: false);
        _ui.Hauptmenue.Visible = false;
        _ui.Pausemenue.Visible = false;
    }

    private bool Laden(Spielstandeintrag eintrag)
    {
        var e = Ablage.Laden(_welt, eintrag);
        Melden(e);
        if (e.Ok) NachNeuemSpiel(geladen: true);
        return e.Ok;
    }

    private void SpeichernUnter(string name)
    {
        var e = Ablage.Speichern(_welt, name);
        Melden(e);
        if (e.Ok) _ui.SpeicherfensterSchliessen(menueWiederZeigen: true);
    }

    private void Automatisch()
    {
        var e = Ablage.Automatisch(_welt);
        AutomatischGespeichert++;
        if (!e.Ok) Melden(e); // gelungenes automatisches Speichern stört nicht mit einer Meldung
    }

    private bool FundamentMelden()
    {
        if (!_welt.FundamentModus) return false;
        _ui.Meldung(T("Fundament-Modus: Das Spiel speichert selbst, Laden gibt es nicht."));
        return true;
    }

    private void Melden(Dateiergebnis e) => _ui.Meldung(e.Text, fehler: !e.Ok);

    private void StundenSetzen(int stunden)
    {
        _auto.Stunden = stunden;
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen behalten
        datei.SetValue("spiel", "autospeichern", _auto.Stunden);
        datei.Save(Pfad);
    }
}
