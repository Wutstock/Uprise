namespace Uprise.Darstellung;

/// <summary>Knoepfe der Werkzeugleiste; zu jedem gehoert ein <see cref="Werkzeuge.IWerkzeug"/>.</summary>
public enum Werkzeug
{
    Auswahl,
    Raum,
    Stuetze,
    Traeger,
    Decke,
    Wand,
    Fundament,
    Testlast,
    Bohrung,
    Abriss,
    Treppe,
    Flur,
    Installationswand,
    Stromkabel,
    Wasserrohr,
    Zwischendecke,
    Holzofen,
    Aufzug,
    Aufwerten,
    Gutachten,
    Holzschild,
    Leuchtkasten,
    Neonschrift,
    Heizungsrohr,
    /// <summary>Gekreuzte Stahlstreben gegen den Wind (Paket Hochbau, R45-1).</summary>
    Windverband,
}

/// <summary>Gruppen des Baumenues (UI-Konzept 2 B und 3): oben die Gruppe, darunter ihre Eintraege.</summary>
public enum Baugruppe
{
    Raeume,
    Tragwerk,
    Wege,
    Versorgung,
    Werkzeuge,
    /// <summary>Schilder am Haus (Paket Fassade, Norman R38).</summary>
    Deko,
}
