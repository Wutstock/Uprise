using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;

namespace Uprise.Core.Welt;

/// <summary>Eine Schildart aus <c>Daten/reklame.json</c> (Paket Fassade, R38-1).</summary>
public sealed record Schildart(string Id, string Name, string? Forschung, double Preis, double Kw, double Gaeste, double Ruf,
    double BreiteM, string Ort, bool NurErdgeschoss, int AbStockwerk)
{
    public bool AufsDach => Ort == "dach";
}

/// <summary>Werte der Reklame (Norman 25.12.2026, R38).</summary>
public sealed record Reklameregeln(List<Schildart> Arten, int HoechstensSchilder, int HoechstensDach, double HoechstensGaeste,
    double OhneStromAnteil, double AlterungJeJahr, double FlackernUnter, double HausmeisterJeTag, double ReparaturAnteil,
    double AbrissErstattung, List<string> Farben)
{
    public static Reklameregeln Standard() => Datenquelle.Json<Reklameregeln>(Datenquelle.Text("reklame.json"));

    public Schildart? Art(string id) => Arten.FirstOrDefault(a => a.Id == id);
}

/// <summary>Wo ein Schild am Raum hängt: an der linken oder rechten Außenwand oder oben auf dem Dach.</summary>
public enum Schildseite { Links, Rechts, Dach }

/// <summary>Ein gebautes Schild. Es hängt an einem Raum (Träger); Strom bekommt es über diesen Raum.</summary>
public sealed record Schild(int Id, string ArtId, int RaumId, Schildseite Seite, string Farbe, double Zustand = 1);

/// <summary>Lage eines Schilds in Metern (für Zeichnen und Anklicken).</summary>
public readonly record struct Schildlage(double VonM, double BisM, double UntenM, double ObenM)
{
    public bool Enthaelt(double x, double y) => x >= VonM && x <= BisM && y >= UntenM && y <= ObenM;
}

/// <summary>
/// Reklame- und Neonschilder am Haus (DR 3.11 und 8.5; Paket Fassade, Norman 25.12.2026 R38): Holzschild ab Start, Leuchtkasten
/// und Neon-Dachschrift nach Forschung. Schilder locken Zufallsgäste an (gedeckelt), die Dachschrift hebt den Ruf. Leuchtende
/// Schilder brauchen Strom über ihren Raum; ohne Strom wirken sie nur halb. Sie altern; der Hausmeister bessert sie aus.
/// Auf den Schildern steht der Hausname (R38-2), das zeichnet die Darstellung.
/// </summary>
public sealed class Reklame
{
    private readonly Raumplan _plan;
    private readonly Kasse _kasse;
    private readonly List<Schild> _schilder = new();
    private int _naechsteId = 1;

    public Reklame(Reklameregeln regeln, Raumplan plan, Kasse kasse)
    {
        Regeln = regeln;
        _plan = plan;
        _kasse = kasse;
    }

    public Reklameregeln Regeln { get; }

    public IReadOnlyList<Schild> Schilder => _schilder;

    /// <summary>Ist eine Forschung fertig? Setzt die Spielwelt.</summary>
    public Func<string, bool> Erforscht { get; set; } = _ => true;

    /// <summary>Hat der Raum Strom? Setzt die Spielwelt (Versorgung).</summary>
    public Func<Raum, bool> HatStrom { get; set; } = _ => true;

    /// <summary>Breite des Grundstücks in Metern; Schilder dürfen nicht darüber hinausragen. Setzt die Spielwelt.</summary>
    public Func<int> GrundstueckBreiteM { get; set; } = () => int.MaxValue;

    public event Action? Geaendert;

    /// <summary>
    /// Schilder an Räumen, die es noch gibt. Abgerissene Räume behalten ihr Schild in der Liste, damit „Rückgängig“ es
    /// zurückbringt; es zählt aber nicht mehr mit.
    /// </summary>
    private IEnumerable<Schild> Vorhandene => _schilder.Where(s => _plan.Finde(s.RaumId) is not null);

    private int Hoehe => _plan.Katalog.RaumhoeheM;

    /// <summary>Warum diese Schildart hier nicht geht, oder null. Prüft Forschung, Ort, Obergrenzen und freien Platz.</summary>
    public string? Grund(string artId, Raum raum, Schildseite seite)
    {
        if (Regeln.Art(artId) is not { } art) return T("Unbekanntes Schild.");
        if (art.Forschung is { } f && !Erforscht(f)) return T("Braucht erst die Forschung „{0}“.", f == "werbung1" ? T("Werbung 1") : T("Werbung 2"));
        if (raum.ImBau) return T("Nur an fertige Räume.");
        if (_plan.Katalog[raum.ArtId].IstTerrasse) return T("Eine Terrasse hat keine Hauswand.");
        if (raum.Stockwerk < 0) return T("Nicht im Keller: Schilder hängen außen.");
        if (art.AufsDach != (seite == Schildseite.Dach)) return art.AufsDach ? T("Die Neonschrift kommt aufs Dach.") : T("Dieses Schild hängt an einer Außenwand.");
        if (art.NurErdgeschoss && raum.Stockwerk != 0) return T("Das Holzschild hängt im Erdgeschoss.");
        if (raum.Stockwerk < art.AbStockwerk) return T("Die Neonschrift braucht ein Haus mit mindestens {0} Stockwerken.", art.AbStockwerk + 1);
        if (seite == Schildseite.Dach)
        {
            if (raum.BreiteM < art.BreiteM) return T("Das Dach ist zu schmal: mindestens {0} m.", art.BreiteM);
            if (_plan.Raeume.Any(r => r.Stockwerk == raum.Stockwerk + 1 && r.VonM < raum.BisM && r.BisM > raum.VonM))
                return T("Hier ist kein Dach: darüber steht noch ein Raum.");
            if (Vorhandene.Count(s => Regeln.Art(s.ArtId)?.AufsDach == true) >= Regeln.HoechstensDach) return T("Es gibt schon eine Dachschrift.");
        }
        else
        {
            bool links = seite == Schildseite.Links;
            if (_plan.Raeume.Any(r => r.Id != raum.Id && r.Stockwerk == raum.Stockwerk && (links ? r.BisM == raum.VonM : r.VonM == raum.BisM)))
                return T("Hier ist keine Außenwand: daneben steht ein Raum.");
            if (links ? raum.VonM - art.BreiteM < 0 : raum.BisM + art.BreiteM > GrundstueckBreiteM()) return T("Zu nah am Rand des Grundstücks.");
            if (Vorhandene.Count(s => Regeln.Art(s.ArtId)?.AufsDach == false) >= Regeln.HoechstensSchilder)
                return T("Höchstens {0} Schilder an den Wänden.", Regeln.HoechstensSchilder);
        }
        if (_schilder.Any(s => s.RaumId == raum.Id && s.Seite == seite)) return T("Hier hängt schon ein Schild.");
        return null;
    }

    /// <summary>Welche Seite ein Klick an einem Raum meint: nahe der Decke eines Dachraums = Dach, sonst die nähere Wand.</summary>
    public Schildseite SeiteFuer(Schildart art, Raum raum, double xM) =>
        art.AufsDach ? Schildseite.Dach : xM - raum.VonM <= raum.BisM - xM ? Schildseite.Links : Schildseite.Rechts;

    /// <summary>Schild bauen und bezahlen; null mit Grund, wenn es nicht geht.</summary>
    public Schild? Bauen(string artId, int raumId, Schildseite seite, string farbe, out string? grund)
    {
        grund = _plan.Finde(raumId) is not { } raum ? T("Raum nicht gefunden.") : Grund(artId, raum, seite);
        if (grund is not null) return null;
        var art = Regeln.Art(artId)!;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, art.Name, art.Preis, out grund)) return null;
        var s = new Schild(_naechsteId++, artId, raumId, seite, Regeln.Farben.Contains(farbe) ? farbe : Regeln.Farben[0]);
        _schilder.Add(s);
        Geaendert?.Invoke();
        return s;
    }

    /// <summary>Schild abnehmen; ein Viertel des Preises kommt zurück.</summary>
    public bool Abreissen(int id)
    {
        if (_schilder.FirstOrDefault(s => s.Id == id) is not { } s) return false;
        _schilder.Remove(s);
        if (Regeln.Art(s.ArtId) is { } art && art.Preis * Regeln.AbrissErstattung > 0)
            _kasse.Buchen(Buchungsgruppe.Bau, T("Schild abgenommen: {0}", art.Name), art.Preis * Regeln.AbrissErstattung, null);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Hängt an der Hauswand ein Schild, wo ein neuer Raum hin soll (Paket Bauformen)? Dann der Grund, sonst null.</summary>
    public string? ImWeg(int vonM, int bisM, int stockwerk)
    {
        double unten = stockwerk * Hoehe, oben = unten + Hoehe;
        var schild = Vorhandene.FirstOrDefault(s => s.Seite != Schildseite.Dach && Lage(s) is { } l
            && l.VonM < bisM && l.BisM > vonM && l.UntenM < oben && l.ObenM > unten);
        return schild is null ? null : T("Hier hängt ein Schild an der Hauswand ({0}). Erst das Schild abnehmen.", Regeln.Art(schild.ArtId)!.Name);
    }

    /// <summary>Lage eines Schilds; null, wenn sein Raum fehlt.</summary>
    public Schildlage? Lage(Schild s) => _plan.Finde(s.RaumId) is { } r ? Lage(s.ArtId, r, s.Seite) : null;

    /// <summary>Wo ein Schild dieser Art an diesem Raum hinge (auch für die Vorschau beim Bauen).</summary>
    public Schildlage? Lage(string artId, Raum r, Schildseite seite)
    {
        if (Regeln.Art(artId) is not { } art) return null;
        double boden = r.BodenM(Hoehe);
        return seite switch
        {
            Schildseite.Links => new Schildlage(r.VonM - art.BreiteM, r.VonM, boden + Hoehe * 0.4, boden + Hoehe * 0.4 + 1.25),
            Schildseite.Rechts => new Schildlage(r.BisM, r.BisM + art.BreiteM, boden + Hoehe * 0.4, boden + Hoehe * 0.4 + 1.25),
            _ => new Schildlage((r.VonM + r.BisM - art.BreiteM) / 2.0, (r.VonM + r.BisM + art.BreiteM) / 2.0, r.DeckeM(Hoehe) + 0.3, r.DeckeM(Hoehe) + 1.8),
        };
    }

    /// <summary>Schild an einer Stelle (für Abriss und Info).</summary>
    public Schild? Am(double xM, double yM) => _schilder.FirstOrDefault(s => Lage(s) is { } l && l.Enthaelt(xM, yM));

    /// <summary>Wirkt das Schild (Raum steht noch)?</summary>
    private bool Steht(Schild s) => _plan.Finde(s.RaumId) is { } r && !_plan.Eingestuerzt(r);

    /// <summary>Leuchtet ein Schild gerade (braucht Strom und hat ihn)? Holzschilder leuchten nie.</summary>
    public bool Leuchtet(Schild s) => Regeln.Art(s.ArtId) is { Kw: > 0 } && Steht(s) && _plan.Finde(s.RaumId) is { } r && HatStrom(r);

    /// <summary>Flackert die Leuchtschrift (alt, ungewartet)?</summary>
    public bool Flackert(Schild s) => Leuchtet(s) && s.Zustand < Regeln.FlackernUnter;

    /// <summary>Wirkungsanteil eines Schilds: voll, oder halb, wenn ein Leuchtschild keinen Strom hat.</summary>
    public double Anteil(Schild s) => !Steht(s) ? 0 : Regeln.Art(s.ArtId) is { Kw: > 0 } && !Leuchtet(s) ? Regeln.OhneStromAnteil : 1;

    /// <summary>Wirkung eines einzelnen Schilds in Zufallsgästen je Tag.</summary>
    public double GaesteVon(Schild s) => (Regeln.Art(s.ArtId)?.Gaeste ?? 0) * Anteil(s);

    /// <summary>Zusätzliche Zufallsgäste je Tag aus allen Schildern, gedeckelt.</summary>
    public double Gaeste => Math.Min(Regeln.HoechstensGaeste, _schilder.Sum(GaesteVon));

    /// <summary>Ruf-Zuschlag (Neon-Dachschrift).</summary>
    public double Ruf => _schilder.Sum(s => (Regeln.Art(s.ArtId)?.Ruf ?? 0) * Anteil(s));

    /// <summary>Zusätzlicher Strom eines Raums für die Schilder daran (kW).</summary>
    public double Strom(Raum r) => _schilder.Where(s => s.RaumId == r.Id).Sum(s => Regeln.Art(s.ArtId)?.Kw ?? 0);

    /// <summary>Alle Schilder altern (Tagesabschluss ruft mit 1 auf).</summary>
    public void Altern(double tage)
    {
        double minus = Regeln.AlterungJeJahr * tage / Instandhaltung.TageJeJahr;
        for (int i = 0; i < _schilder.Count; i++) _schilder[i] = _schilder[i] with { Zustand = Math.Max(0, _schilder[i].Zustand - minus) };
    }

    /// <summary>Hausmeister bessern Schilder aus: je Hausmeister das schlechteste um 5 % am Tag.</summary>
    public void Hausmeistern(int hausmeister)
    {
        for (int h = 0; h < hausmeister && Vorhandene.Any(); h++)
        {
            int i = _schilder.IndexOf(Vorhandene.MinBy(s => s.Zustand)!);
            if (_schilder[i].Zustand >= 1) return;
            _schilder[i] = _schilder[i] with { Zustand = Math.Min(1, _schilder[i].Zustand + Regeln.HausmeisterJeTag) };
        }
    }

    /// <summary>Reparatur auf 100 %: 0,5 % des Preises je fehlendem Prozent.</summary>
    public double ReparaturEuro(Schild s) => Math.Round((1 - s.Zustand) * 100 * Regeln.ReparaturAnteil * (Regeln.Art(s.ArtId)?.Preis ?? 0), 2);

    public bool Reparieren(int id, out string? grund)
    {
        grund = null;
        int i = _schilder.FindIndex(s => s.Id == id);
        if (i < 0) { grund = T("Schild nicht gefunden."); return false; }
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Reparatur {0}", Regeln.Art(_schilder[i].ArtId)?.Name ?? ""), ReparaturEuro(_schilder[i]), out grund)) return false;
        _schilder[i] = _schilder[i] with { Zustand = 1 };
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Farbe einer Neonschrift ändern (kostenlos).</summary>
    public void FarbeSetzen(int id, string farbe)
    {
        int i = _schilder.FindIndex(s => s.Id == id);
        if (i < 0 || !Regeln.Farben.Contains(farbe)) return;
        _schilder[i] = _schilder[i] with { Farbe = farbe };
        Geaendert?.Invoke();
    }

    /// <summary>Spielstand laden.</summary>
    public void Setzen(IEnumerable<Schild> schilder)
    {
        _schilder.Clear();
        _schilder.AddRange(schilder);
        _naechsteId = _schilder.Select(s => s.Id).DefaultIfEmpty(0).Max() + 1;
        Geaendert?.Invoke();
    }
}
