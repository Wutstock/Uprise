using Uprise.Core.Umgebung;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Womit der Langzeitspieler heizt.</summary>
internal enum Heizweg { Holz, Oel, Gas, Strom }

/// <summary>Was der Langzeitspieler nach dem kleinen Turm (0.9) tut.</summary>
/// <param name="Land">So viele Nachbargrundstücke kauft und bebaut der Spieler.</param>
/// <param name="Orte">Entdeckte Orte anbinden, sobald Geld übrig ist.</param>
/// <param name="AbTag">Ab diesem Tag gilt der Plan; vorher spielen alle Pläne gleich (so vergleicht man nur die eine Entscheidung).</param>
/// <param name="BisStock">So hoch baut der Spieler auf dem eigenen Grundstück.</param>
/// <param name="Starkstrom">Paket Stromnetz: Elektrik 2, Sanitär 3 und Stahl erforschen, Leitungen aufwerten, das Haus auf Stahl umbauen.</param>
internal sealed record Spielplan(Heizweg Heizung = Heizweg.Holz, int Land = 0, bool Orte = false, int AbTag = 1, int BisStock = 7, bool Starkstrom = false);

/// <summary>
/// Der ordentliche Spieler über viele Spieljahre (Norman 26.12.2026 „Balance messen und nachstellen“). Baut auf Spieler09 auf und
/// kann zusätzlich, was ein Haus ab dem 3. Jahr braucht: auf die Statik-Warnung reagieren, Personal nachstellen, Generatoren und
/// einen zweiten Stromstrang legen, Heizung umstellen, Orte anbinden und Nachbarland kaufen.
/// </summary>
internal sealed class Langzeitspieler
{
    private const double Polster = 400;
    private const int Q = Punkt.ViertelJeMeter, H = Raster.StockwerkMeter;

    private readonly Spielwelt _w;
    private readonly Balance09Tests.Spieler09 _s;
    private readonly Spielplan _plan;
    private readonly HashSet<string> _gehtNicht = new();

    public Langzeitspieler(Spielwelt w, Spielplan plan)
    {
        _w = w;
        _s = new Balance09Tests.Spieler09(w);
        _plan = plan;
        if (plan.Starkstrom) _s.Steigwaende = 14;
    }

    /// <summary>Was wann passiert ist, für den Bericht.</summary>
    public List<string> Protokoll { get; } = new();

    /// <summary>Bezahlt für Grundstücke samt Abriss.</summary>
    public double LandEuro { get; private set; }

    public bool BauenErlaubt(string art) => _s.BauenErlaubt(art);

    private bool Aktiv => _w.Kalender.Tag >= _plan.AbTag;

    private double Geld => _w.Kasse.Kontostand;

    private void Notiz(string text) => Protokoll.Add($"T{_w.Kalender.Tag} {text}");

    public void Tag(int tag)
    {
        _s.Tag(tag);
        if (tag == 0) return;
        Statik();
        Personal();
        Strom();
        Wasser();
        if (_plan.Starkstrom) Aufwerten();
        Leitungen();
        Forschen();
        if (Aktiv && _plan.Orte) Anbinden();
        if (Aktiv && _plan.Heizung != Heizweg.Holz) Heizen();
        Bauen();
    }

    // --- Bauen -----------------------------------------------------------------------------------------------------------

    private static IEnumerable<(string Art, int Von, int Bis, int Stock)> Turm(int k) => new[]
    {
        ("aufzug", 29, 30, k), ("zimmer_einfach", 26, 29, k), ("zimmer_einfach", 23, 26, k), ("gemeinschaftsbad", 20, 23, k),
        ("zimmer_einfach", 17, 20, k), ("zimmer_einfach", 14, 17, k),
    };

    private static IEnumerable<(string Art, int Von, int Bis, int Stock)> Links(int k) => (k == 1
        ? Array.Empty<(string, int, int, int)>() : new[] { ("zimmer_einfach", 11, 14, k) })
        .Concat(new[] { ("zimmer_einfach", 8, 11, k), ("gemeinschaftsbad", 5, 8, k), ("zimmer_einfach", 1, 5, k) });

    /// <summary>Ein Nachbargrundstück (10 m): je zwei Stockwerke 5 Zimmer und ein Bad. Überall dieselben Raumgrenzen, damit die Wände
    /// übereinander stehen, und bis an die Grenze gebaut, damit die Leitungen in den Decken durchgehen.</summary>
    private static IEnumerable<(string Art, int Von, int Bis, int Stock)> Rechts(int von, int k) => new[]
    {
        ("zimmer_einfach", von, von + 3, k), ("zimmer_einfach", von + 3, von + 6, k), (k % 2 == 0 ? "zimmer_einfach" : "gemeinschaftsbad", von + 6, von + 10, k),
    };

    /// <summary>Alles, was der Spieler nach der Bauliste 0.8 bauen will, das Nächste zuerst.</summary>
    private IEnumerable<(string Art, int Von, int Bis, int Stock)> Wunschliste()
    {
        for (int k = 0; k <= 2; k++) yield return ("aufzug", 29, 30, k);
        foreach (var r in Turm(2).Concat(Links(1)).Concat(Links(2))) yield return r; // danach liegt der zweite Stromstrang
        for (int k = 3; k <= Math.Min(4, _plan.BisStock); k++) foreach (var r in Turm(k).Concat(Links(k))) yield return r;
        if (Aktiv)
            for (int g = 0; g < _w.Nachbarland.Gekauft; g++)
                for (int k = 0; k <= Math.Min(4, _plan.BisStock); k++) foreach (var r in Rechts(30 + 10 * g, k)) yield return r;
        for (int k = 5; k <= _plan.BisStock; k++) foreach (var r in Turm(k).Concat(Links(k))) yield return r;
    }

    private void Bauen()
    {
        if (!Balance08Tests.Bauliste08(false).All(b => Steht(b))) return; // zuerst die Bauliste 0.8
        foreach (var b in Wunschliste())
        {
            if (Steht(b) || _gehtNicht.Contains(b.ToString())) continue;
            if (b.Stock >= 2 && (!StuetzenUnterObergeschoss() || !Tragfaehig())) return;
            if (b.Stock >= 3 && !_plan.Starkstrom && !_gehtNicht.Contains("Strang2")) return;
            // Hoch hinaus Raum für Raum: Die Statik sieht erst, was steht.
            if (_plan.Starkstrom && b.Stock >= 4 && !Stahlskelett()) return;
            if (_plan.Starkstrom && b.Stock >= 3 && _w.Raumplan.Raeume.Count(r => r.ImBau) >= 2) return;
            if (!BauenErlaubt(b.Art) || !WasserReicht(b.Art, b.Stock)) return;
            if (!StrangReicht(b.Art, b.Stock, b.Von)) { if (_gehtNicht.Add($"voll{b.Stock >= 2}")) Notiz($"Kabel voll: {b}"); continue; }
            var a = _w.Raumbau.Anbieten(b.Art, b.Von, b.Bis, b.Stock, Stahl ? "stahl" : "holz");
            if (a.Moeglich && Ueberlastet(a)) return; // erst verstärken (Statik)
            if (!a.Moeglich)
            {
                if (_w.Bauwerk.Grundstueck.BreiteMeter < b.Bis) return; // Abriss läuft noch
                _gehtNicht.Add(b.ToString());
                Notiz($"geht nicht: {b} {a.Grund}");
                continue;
            }
            if (Geld - a.GesamtEuro < Polster) return;
            if (_w.Raumbau.Bauen(a, out var grund) is null) { Notiz($"nicht gebaut: {b} {grund}"); return; }
        }
        if (Aktiv && _w.Nachbarland.Gekauft < _plan.Land) LandKaufen();
    }

    private bool Steht((string Art, int Von, int Bis, int Stock) b) =>
        _w.Raumplan.Raeume.Any(r => r.Stockwerk == b.Stock && r.VonM < b.Bis && r.BisM > b.Von && (r.ArtId == b.Art || r.VonM == b.Von));

    private static bool Ueberlastet(Raumangebot a) => a.Stellen.Any(s => s.Auslastung > 1);

    private void LandKaufen()
    {
        if (_w.Nachbarland.Angebot is not { } a || _w.Nachbarland.FreiAbTag is not null || Geld - a.Gesamt < Polster) return;
        if (!_w.Nachbarland.Kaufen(_w.Kalender.Tag, out var grund)) return;
        LandEuro += a.Gesamt;
        Notiz($"Land {a.Nummer} ({a.Art}) für {a.Gesamt:0} €{grund}");
    }

    // --- Statik ----------------------------------------------------------------------------------------------------------

    /// <summary>Über dieser Auslastung wird verstärkt und nicht weiter in die Höhe gebaut (Reserve für Setzung, Alterung und Schnee).</summary>
    private const double Reserve = 0.6;

    /// <summary>Decken bekommen eine Stütze darunter (im Erdgeschoss samt Fundament), Holzstützen werden zu Mauerwerk.</summary>
    private void Statik()
    {
        if (Verstaerkt() || !_w.Raumplan.Raeume.Any(r => r.Stockwerk >= 2)) return;
        int auftraege = 0;
        foreach (var t in _w.Bauwerk.Statik.Teile.Values.Where(t => t.Auslastung > Reserve).OrderByDescending(t => t.Auslastung).ToList())
        {
            if (auftraege >= 6 || Geld < 200) return;
            if (_w.Bauwerk.Finde(t.Id) is not { } b) continue;
            if (b.Art == BauteilArt.Decke ? Mittelstuetze(b) || Stahl && b.MaterialId != "stahl" && _w.Aufwerten(b.Id, "stahl", out _) : (b.Art == BauteilArt.Stuetze || _plan.Starkstrom && b.Art == BauteilArt.Installationswand)
                    && Staerker(b) is { } material && (_w.Aufwerten(b.Id, material, out _) || material == "stahl" && b.MaterialId == "holz" && _w.Aufwerten(b.Id, "mauerwerk", out _)))
                auftraege++;
        }
    }

    /// <summary>Holz wird Mauerwerk; mit Starkstrom-Plan wird es ab der Forschung gleich Stahl.</summary>
    private string? Staerker(Bauteil b) => b.MaterialId == "stahl" ? null
        : Stahl ? "stahl" : b.MaterialId == "holz" ? "mauerwerk" : null;

    /// <summary>Bevor es über den 3. Stock hinausgeht, tauscht der Spieler alles tragende Holz gegen Stahl, höchstens 8 Teile auf einmal.</summary>
    private bool Stahlskelett()
    {
        if (!Stahl) return false;
        int offen = _w.Baufirma.Auftraege.Count(a => a.Schritte.Skip(a.Index).Any(s => s.AufwertenTeilId is not null));
        var schwach = _w.Bauwerk.Bauteile.Where(b => b.Art is BauteilArt.Stuetze or BauteilArt.Decke or BauteilArt.Installationswand
            && b.MaterialId is "holz" or "mauerwerk" && !_gehtNicht.Contains($"Stahl{b.Id}")).OrderBy(b => b.Start.Y).ToList();
        foreach (var b in schwach)
        {
            if (offen >= 8 || Geld < Polster + 200) break;
            var a = _w.Aufwertung(b.Id, "stahl");
            if (a.Erlaubt && _w.Baufirma.Aufwerten(a, out _)) { offen++; StahlEuro += a.PreisEuro; }
            else if (a.Grund?.Contains("Auftrag") != true && _gehtNicht.Add($"Stahl{b.Id}")) Notiz($"Stahl {b.Art}: {a.Grund}");
        }
        return schwach.Count == 0;
    }

    /// <summary>Bezahlt für den Umbau von Holz auf Stahl.</summary>
    public double StahlEuro { get; private set; }

    private bool Stahl => _plan.Starkstrom && _w.Forschung.Erforscht("stahl");

    private bool Verstaerkt() => _w.Baufirma.Auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.AufwertenTeilId is not null))
        || _w.Baufirma.GeplanteTeile.Any(b => b.Art == BauteilArt.Stuetze && b.MaterialId is "mauerwerk" or "stahl");

    /// <summary>Hält das Haus noch ein Stockwerk mehr aus?</summary>
    private bool Tragfaehig() => !Verstaerkt() && _w.Bauwerk.Statik.Teile.Values.All(t => t.Auslastung <= Reserve + 0.1);

    /// <summary>Bevor es über den 1. Stock hinausgeht, bekommt jede Stütze im 1. Stock eine darunter: Sie stehen bei der Bauliste 0.8
    /// mitten auf der Decke. Ohne das bricht die Decke, sobald drei Stockwerke darauf lasten (Befund 26.12.2026).</summary>
    private bool StuetzenUnterObergeschoss()
    {
        if (_gehtNicht.Contains("Unterstuetzt")) return true;
        int y = H * Q;
        var teile = _w.Bauwerk.Bauteile.Concat(_w.Baufirma.GeplanteTeile).Where(b => b.Art == BauteilArt.Stuetze).ToList();
        foreach (int x in teile.Where(b => b.Start.Y == y && !teile.Any(u => u.Start.Y == 0 && u.Start.X == b.Start.X)).Select(b => b.Start.X).Distinct().ToList())
        {
            if (Geld < Polster) return false;
            Unterstuetzen(x, 0, y);
        }
        if (_w.Baufirma.GeplanteTeile.Any(b => b.Art is BauteilArt.Stuetze && b.MaterialId == "mauerwerk")) return false;
        _gehtNicht.Add("Unterstuetzt");
        return true;
    }

    private bool Unterstuetzen(int x, int unten, int oben)
    {
        if (unten == 0 && (x < 30 * Q || !Fundament(x, Q))) Fundament(x, Q / 2); // auf dem Nachbarland (oft weicher Boden) breiter
        var s = _w.Baufirma.Teil(BauteilArt.Stuetze, Stahl ? "stahl" : "mauerwerk", new Punkt(x, unten), new Punkt(x, oben), out var grund);
        if (_gehtNicht.Add($"Mitte{x}/{unten}")) Notiz($"Stütze bei {x / (double)Q:0.0} m unter {oben / Q} m: {grund ?? "ok"}");
        return s is not null;
    }

    private bool Fundament(int x, int halb) =>
        _w.Baufirma.Teil(BauteilArt.Fundament, "mauerwerk", new Punkt(x - halb, 0), new Punkt(x + halb, 0), out _, 1) is not null;

    /// <summary>Stützen oben stehen oft mitten auf der Decke darunter. Der Spieler stellt darunter eine Stütze, sonst in die Feldmitte.</summary>
    private bool Mittelstuetze(Bauteil decke)
    {
        int oben = decke.Start.Y, unten = oben - H * Q;
        var stuetzen = _w.Bauwerk.Bauteile.Concat(_w.Baufirma.GeplanteTeile).Where(b => b.Art == BauteilArt.Stuetze).ToList();
        bool Darunter(int x) => stuetzen.Any(b => b.Start.X == x && b.Start.Y == unten);
        var stellen = stuetzen.Where(b => b.Start.Y == oben && b.Start.X > decke.Start.X && b.Start.X < decke.Ende.X).Select(b => b.Start.X)
            .Append((decke.Start.X + decke.Ende.X) / 2);
        // Eine Stütze mitten auf einer Decke hilft nur, wenn unter ihr wieder etwas steht; sonst bricht das nächste Geschoss darunter.
        bool Steht(int x) => unten == 0 || stuetzen.Any(b => b.Start.X == x && b.Ende.Y == unten);
        return stellen.Where(x => !Darunter(x) && Steht(x)).ToList().Any(x => Unterstuetzen(x, unten, oben));
    }

    // --- Personal --------------------------------------------------------------------------------------------------------

    /// <summary>Wer überlastet ist, bekommt Hilfe; wer kündigt, wird ersetzt. Bewerber gibt es nur, wenn das Spiel welche schickt.</summary>
    private void Personal()
    {
        var p = _w.Personal;
        foreach (var (rolle, mindestens) in new[] { ("rezeption", 1), ("hausmeister", 1) })
        {
            // Ab 90 % Arbeit je Kraft einstellen: Wer 7 Tage überlastet ist, kündigt, und Bewerber gibt es nur einmal je Jahreszeit.
            double arbeit = rolle == "hausmeister" ? _w.Raumplan.Raeume.Count(r => !r.Kaputt) : _w.Gaeste.Gaeste.Count;
            if (p.Anzahl(rolle) >= mindestens && arbeit <= 0.9 * p.Regeln.StimmungArbeit[rolle] * p.Anzahl(rolle)) continue;
            if (p.Bewerber.FirstOrDefault(b => b.Rolle == rolle) is not { } neu) continue;
            if (p.Einstellen(neu.Id, out _, _w.Kalender.Tag)) Notiz($"{rolle} Nr. {p.Anzahl(rolle)} eingestellt");
        }
    }

    // --- Versorgung ------------------------------------------------------------------------------------------------------

    /// <summary>Reicht der Strom nicht für das nächste Zimmer: Technikraum mit Generator im Keller, einer neben dem anderen. Je Kabel gehen
    /// nur 25 kW, darum legt der Spieler einen zweiten Strang für den 2. Stock und höher und einen dritten für den Anbau.</summary>
    private void Strom()
    {
        if (!_w.Forschung.Erforscht("elektrik1") || _w.Versorgung.Haus.StufeStrom < 1 || _plan.Starkstrom) return;
        ZweiterStrang();
        double bedarf = _w.Raumplan.Raeume.Where(r => !r.Kaputt).Sum(r => _w.Versorgung.Bedarf(r, Medium.Strom));
        if (bedarf + 4 <= _w.Versorgung.Gesamtleistung(Medium.Strom) || _w.Raumplan.Raeume.Any(r => r.ArtId == "technikraum" && r.ImBau)) return;
        if (!_w.Forschung.Erforscht("mehrfachstecker"))
        {
            if (!_w.Forschung.Schlange.Contains("mehrfachstecker")) _w.Forschung.Einreihen("mehrfachstecker", out _);
            return;
        }
        if (_w.Raumplan.Raeume.FirstOrDefault(r => r.ArtId == "technikraum") is { } erster && !_w.Versorgung.Angeschlossen(erster, Medium.Strom))
        {
            if (!Installationswand(AussenX, 0)) return;
            if (_gehtNicht.Add("Kellerkabel") && _w.Baufirma.LeitungsWeg("kupfer_dick", Haus, new Punkt(erster.VonM * Q, 0), out var g) is null) Notiz($"Kellerkabel: {g}");
            return;
        }
        for (int von = 1; von <= 25; von += 3)
        {
            var a = _w.Raumbau.Anbieten("technikraum", von, von + 3, Raumplan.KellerStockwerk, einbauten: new[] { "generator" });
            if (!a.Moeglich) continue;
            if (Geld - a.GesamtEuro < Polster) return;
            if (_w.Raumbau.Bauen(a, out _) is not null) Notiz($"Generator bei {von} m für {a.GesamtEuro:0} € (Bedarf {bedarf:0.0} kW)");
            return;
        }
    }

    /// <summary>Installationswand 0,5 m links vor dem Haus: Neben den Stützen der Außenkante ist kein Platz (Durchbruch, T-156).</summary>
    private const int AussenX = Q / 2;

    /// <summary>Leitungen, die zu mehr als 60 % ausgelastet sind, tauscht der Spieler gegen die stärksten erforschten.</summary>
    private void Aufwerten()
    {
        foreach (var (m, material) in new[] { (Medium.Strom, "starkstrom"), (Medium.Wasser, "hauptrohr") })
        {
            if (_w.Leitungen.Regeln[material].Forschung is { } f && !_w.Forschung.Erforscht(f)) continue;
            var e = _w.Versorgung.Ergebnis(m);
            var voll = _w.Leitungen.Fertige(m).Where(l => l.MaterialId != material && e.Auslastung.GetValueOrDefault(l.Id) > 0.6).Select(l => l.Id).ToList();
            foreach (int id in voll)
            {
                var a = _w.Baufirma.LeitungenAufwertung(new[] { id }, material);
                if (Geld - a.PreisEuro < Polster || !_w.Baufirma.LeitungenAufwerten(a, out _)) continue;
                AufwertenEuro += a.PreisEuro;
                Notiz($"{material} für {a.PreisEuro:0} €");
            }
        }
    }

    /// <summary>Bezahlt für stärkere Leitungen.</summary>
    public double AufwertenEuro { get; private set; }

    /// <summary>Was ein dickes Kabel trägt. Am Hausanschluss gehen genau zwei Kabel ab: nach rechts in die Decke, nach links in die Außenwand.</summary>
    private double KabelKw => _w.Leitungen.Fertige(Medium.Strom).Where(l => l.Start == Haus || l.Ende == Haus)
        .Select(l => _w.Leitungen.Regeln.Kapazitaet(l)).Where(kw => kw > 12).DefaultIfEmpty(25).Min();

    /// <summary>Was die Steigleitung für Wasser trägt.</summary>
    private double RohrLiter => !_gehtNicht.Contains("WasserDick") ? 60
        : _w.Leitungen.Fertige(Medium.Wasser).Where(l => l.IstSenkrecht && l.Start.Y == H * Q).Select(_w.Leitungen.Regeln.Kapazitaet).DefaultIfEmpty(150).Max();

    private double Oben(Medium m) => _w.Raumplan.Raeume.Where(r => !r.Kaputt && r.Stockwerk >= 1).Sum(r => _w.Versorgung.Bedarf(r, m));

    /// <summary>Dünne Wasserrohre im Turm gegen dicke tauschen, sobald oben mehr gebraucht wird, als sie tragen. Neu verlegt sie Spieler09.</summary>
    private void Wasser()
    {
        if (Oben(Medium.Wasser) < 60 || _gehtNicht.Contains("WasserDick")) return;
        if (!_w.Forschung.Erforscht("sanitaer1"))
        {
            if (!_w.Forschung.Schlange.Contains("sanitaer1") && Geld > Polster + 200) _w.Forschung.Einreihen("sanitaer1", out _);
            return;
        }
        if (Geld < 1800) return;
        foreach (var l in _w.Leitungen.Alle.Where(l => l.Medium == Medium.Wasser && l.MaterialId == "verzinkt" && l.Ende.Y > H * Q).ToList()) _w.LeitungAbreissen(l.Id);
        _gehtNicht.Add("WasserDick");
        Notiz("dicke Wasserrohre im Turm");
    }

    private bool WasserReicht(string art, int stock) => stock < 1
        || Oben(Medium.Wasser) + _w.Versorgung.Regeln.Bedarf(art, Medium.Wasser) <= RohrLiter * 1.8;

    /// <summary>Trägt der Strang am Hausanschluss noch einen Raum mehr? Gerechnet mit der Last, die das Spiel an den beiden Abgängen anzeigt,
    /// plus allem, was gerade gebaut wird. Räume holen sich den Strom auf dem kürzesten Weg: bis zum 2. Stock und im Anbau rechts herum.</summary>
    private bool StrangReicht(string art, int stock, int vonM = 0, double dazu = 0)
    {
        bool Oben(int s, int von) => s >= 2 && von < 30;
        bool Links(int s, int von) => s >= 3 && von < 30 && !_plan.Starkstrom; // ein starkes Kabel statt zwei dicker
        bool links = Links(stock, vonM);
        double imBau = _w.Raumplan.Raeume.Where(r => r.ImBau && r.Stockwerk >= 0 && Links(r.Stockwerk, r.VonM) == links).Sum(r => _w.Versorgung.Bedarf(r, Medium.Strom));
        double last = Abgang(links) + imBau + _w.Versorgung.Regeln.Bedarf(art, Medium.Strom) + dazu;
        double jeStrang = _w.Raumplan.Raeume.Where(r => !r.Kaputt && r.Stockwerk >= 0 && Oben(r.Stockwerk, r.VonM) == Oben(stock, vonM)).Sum(r => _w.Versorgung.Bedarf(r, Medium.Strom))
            + _w.Versorgung.Regeln.Bedarf(art, Medium.Strom) + dazu;
        if (_gehtNicht.Contains("Strang2") && jeStrang > KabelKw) return false;
        return last <= KabelKw + (_gehtNicht.Contains("Strang2") || _plan.Starkstrom ? 0 : 6); // kurz überziehen, bis der zweite Strang liegen kann
    }

    private double Abgang(bool links)
    {
        var last = _w.Versorgung.Ergebnis(Medium.Strom).Last;
        return _w.Leitungen.Fertige(Medium.Strom).Where(l => links ? l.Ende == Haus : l.Start == Haus).Select(l => last.GetValueOrDefault(l.Id)).DefaultIfEmpty(0).Max();
    }

    private Punkt Haus => _w.Versorgung.Haus.Ort;

    private bool Fertig(int stock, int vonM) => _w.Raumplan.Raeume.Any(r => r.Stockwerk == stock && r.VonM == vonM && !r.ImBau);

    /// <summary>Installationswand an der linken Außenkante vom Hausanschluss bis in die Decke des 2. Stocks, darin ein eigenes dickes Kabel.
    /// Der alte Aufstieg vom 1. in den 2. Stock kommt weg, damit sich die Last teilt.</summary>
    private void ZweiterStrang()
    {
        if (_gehtNicht.Contains("Strang2") || !Fertig(1, 1) || !Fertig(2, 1)) return;
        int x = AussenX, oben = 3 * H * Q;
        if (!Installationswand(x, 0) || !Vorbau()) return;
        for (int k = 1; k <= 2; k++) if (!Installationswand(x, k)) return;
        if (!Waagrecht(Medium.Strom, oben, 1 * Q)) return;
        if (_w.Baufirma.LeitungsWeg("kupfer_dick", Haus, new Punkt(1 * Q, oben), out var grund) is null) { Notiz($"Strang 2: {grund}"); _gehtNicht.Add("Strang2"); return; }
        foreach (var l in _w.Leitungen.Alle.Where(l => l.Medium == Medium.Strom && l.IstSenkrecht && l.Start.X == Balance09Tests.Spieler09.SteigM * Q && l.Start.Y == 2 * H * Q).ToList())
            _w.LeitungAbreissen(l.Id);
        _s.OhneSteigleitungStrom = 2;
        _gehtNicht.Add("Strang2");
        Notiz("zweiter Stromstrang");
    }

    /// <summary>1 m Decke mit Stütze links vor dem Haus je Stockwerk: Darauf steht die Installationswand für den zweiten Strang.</summary>
    private bool Vorbau()
    {
        var teile = _w.Bauwerk.Bauteile.ToList();
        bool alles = true;
        for (int k = 0; k <= 2; k++)
        {
            int unten = k * H * Q, oben = (k + 1) * H * Q;
            if (teile.Any(b => b.Art == BauteilArt.Decke && b.Start.X == 0 && b.Start.Y == oben)) continue;
            alles = false;
            if (_w.Baufirma.GeplanteTeile.Any(b => b.Start.X == 0 && b.Start.Y == oben) || Geld < Polster) return false;
            var s = _w.Baufirma.Teil(BauteilArt.Stuetze, "holz", new Punkt(0, unten), new Punkt(0, oben), out var grund);
            var d = _w.Baufirma.Teil(BauteilArt.Decke, "holz", new Punkt(0, oben), new Punkt(Q, oben), out var grund2);
            if ((s is null || d is null) && _gehtNicht.Add($"Vorbau{k}")) Notiz($"Vorbau S{k}: {grund} {grund2}");
            return false;
        }
        return alles;
    }

    private bool Installationswand(int x, int stock)
    {
        int unten = stock * H * Q;
        if (_w.Bauwerk.Bauteile.Any(b => b.Art == BauteilArt.Installationswand && b.Start.X == x && b.Start.Y == unten)) return true;
        if (Geld > Polster && !_w.Baufirma.GeplanteTeile.Any(b => b.Art == BauteilArt.Installationswand && b.Start.X == x && b.Start.Y == unten)
            && _w.Baufirma.Teil(BauteilArt.Installationswand, "holz", new Punkt(x, unten), new Punkt(x, unten + H * Q), out var grund) is null
            && _gehtNicht.Add($"iw{x}/{stock}")) Notiz($"Installationswand {x / Q} m S{stock}: {grund}");
        return false;
    }

    private bool Waagrecht(Medium m, int y, int x) => _w.Leitungen.Fertige(m).Any(l => !l.IstSenkrecht && l.Start.Y == y && l.Start.X <= x && l.Ende.X >= x);

    /// <summary>Jeder Strang in einer Decke reicht bis zum äußersten fertigen Raum darunter (für den Anbau rechts und links).</summary>
    private void Leitungen()
    {
        int hoechstes = _w.Raumplan.Raeume.Max(r => r.Stockwerk);
        for (int k = 0; k <= hoechstes; k++)
        {
            var raeume = _w.Raumplan.Raeume.Where(r => r.Stockwerk == k && !r.ImBau && !r.Kaputt).ToList();
            if (raeume.Count == 0) continue;
            foreach (var m in new[] { Medium.Strom, Medium.Wasser })
                Strang(m, (k + 1) * H * Q, raeume.Min(r => r.VonM) * Q, raeume.Max(r => r.BisM) * Q);
        }
    }

    private void Strang(Medium m, int y, int links, int rechts)
    {
        var da = _w.Leitungen.Alle.Where(l => l.Medium == m && !l.IstSenkrecht && l.Start.Y == y).ToList();
        if (da.Count == 0) return;
        string material = da[0].MaterialId;
        int a = da.Min(l => l.Start.X), b = da.Max(l => l.Ende.X);
        if (a > links && Geld > Polster) _w.Baufirma.Leitung(material, new Punkt(links, y), new Punkt(a, y), out _);
        if (b < rechts && Geld > Polster) _w.Baufirma.Leitung(material, new Punkt(b, y), new Punkt(rechts, y), out _);
    }

    // --- Forschung, Heizung, Orte ----------------------------------------------------------------------------------------

    private void Forschen()
    {
        if (!_w.Forschung.Erforscht("aufzug1") || _w.Forschung.Schlange.Count > 0 || Geld < 1000) return;
        var liste = new List<string> { "sanitaer1", "wohnkomfort1", "internet1", "haltestelle2" };
        if (_plan.Starkstrom) liste.AddRange(new[] { "statik", "stahl", "elektrik2", "sanitaer2", "sanitaer3" });
        if (Aktiv && _plan.Heizung != Heizweg.Holz) liste.Add("heizung_oel");
        if (Aktiv && _plan.Heizung is Heizweg.Gas or Heizweg.Strom) liste.Add("heizung_gas");
        if (Aktiv && _plan.Heizung == Heizweg.Strom) liste.Add("heizung_strom");
        if (liste.FirstOrDefault(f => !_w.Forschung.Erforscht(f)) is { } naechste) _w.Forschung.Einreihen(naechste, out _);
    }

    /// <summary>So viele Zimmer hängen am Rohr: Öl ein Kessel und Eisenrohr (12), Gas zwei Kessel und Kupferrohr (30).</summary>
    private int HeizkoerperZiel => _plan.Heizung switch { Heizweg.Oel => 12, Heizweg.Gas => 30, _ => int.MaxValue };

    /// <summary>Stellt auf die geplante Heizung um: Kessel in den Technikraum, Tank, Rohre in jede zweite Decke, dann Zimmer für Zimmer.</summary>
    private void Heizen()
    {
        string kessel = _plan.Heizung == Heizweg.Oel ? "oelkessel" : "gaskessel";
        if (!_w.Forschung.Erforscht(_plan.Heizung switch { Heizweg.Oel => "heizung_oel", Heizweg.Gas => "heizung_gas", _ => "heizung_strom" })) return;
        if (_plan.Heizung != Heizweg.Strom)
        {
            if (!KesselSteht(kessel, _plan.Heizung == Heizweg.Oel ? 1 : 2) || !Rohre(_plan.Heizung == Heizweg.Oel ? "heizrohr_eisen" : "heizrohr_kupfer")) return;
        }
        var art = _plan.Heizung == Heizweg.Strom ? Heizkoerper.Strom : Heizkoerper.Rohr;
        var fertig = _w.Raumplan.Raeume.Count(r => r.Heizkoerper == art) + _w.Baufirma.Auftraege.Count(a => a.Schritte.Any(s => s.Heizkoerper == art));
        foreach (var r in _w.Raumplan.Raeume.Where(r => r.ArtId.StartsWith("zimmer") && !r.ImBau && r.Heizkoerper != art)
            .OrderBy(r => r.Stockwerk).ThenBy(r => r.Id).Take(Math.Max(0, HeizkoerperZiel - fertig)).ToList())
        {
            if (art == Heizkoerper.Rohr && !RohrAm(r)) continue; // erst das Rohr, sonst wird das Zimmer kalt
            double euro = _w.Heizung.Regeln.Koerper(art).Euro;
            if (Geld - euro < Polster) return;
            // Strom: nur so viele Zimmer, wie das Kabel im Winter noch trägt.
            if (art == Heizkoerper.Strom && !StrangReicht("zimmer_einfach", r.Stockwerk, r.VonM, (r.Stockwerk >= 2 ? _elektrischOben : _elektrischUnten) + 0.5)) continue;
            if (!_w.Baufirma.HeizkoerperEinbauen(r.Id, art, _w.Heizung.Regeln, out _)) continue;
            HeizungEuro += euro;
            if (r.Stockwerk >= 2) _elektrischOben++; else _elektrischUnten++;
        }
    }

    private bool RohrAm(Raum r) => Waagrecht(Medium.Waerme, r.Stockwerk * H * Q, r.VonM * Q) || Waagrecht(Medium.Waerme, (r.Stockwerk + 1) * H * Q, r.VonM * Q);

    private int _elektrischOben, _elektrischUnten;

    /// <summary>Was die Umstellung gekostet hat: Kessel, Tank, Rohre, Heizkörper (ohne Forschung).</summary>
    public double HeizungEuro { get; private set; }

    private bool KesselSteht(string kessel, int anzahl)
    {
        if (kessel == "oelkessel" && !_w.Raumplan.Raeume.Any(r => r.ArtId == "oeltank"))
        {
            var a = _w.Raumbau.Anbieten("oeltank", 10, 12, Raumplan.KellerStockwerk); // unter dem Bad, nicht unter einem Gästezimmer
            if (Geld - a.GesamtEuro < Polster || _w.Raumbau.Bauen(a, out _) is null) { if (_gehtNicht.Add("Tank")) Notiz($"Tank: {a.Grund}"); return false; }
            HeizungEuro += a.GesamtEuro;
        }
        var technik = _w.Raumplan.Raeume.Where(r => r.ArtId == "technikraum" && !r.ImBau).ToList();
        for (int da = technik.Sum(r => _w.Einbauten.Von(r.Id).Count(e => e.ArtId == kessel)); da < anzahl; da++)
        {
            double euro = _w.Einbauten.Regeln[kessel].Euro;
            if (Geld - euro < Polster || !technik.Any(r => _w.Einbauen(r.Id, kessel, out _))) return false;
            HeizungEuro += euro;
            Notiz($"{kessel} eingebaut");
        }
        return true;
    }

    /// <summary>Vom Kessel an der Außenwand hoch in die Decke des Erdgeschosses, in der Installationswand bei 15 m weiter nach oben. Ein Rohr
    /// in der Decke versorgt das Stockwerk darunter und das darüber, darum reicht jede zweite Decke.</summary>
    private bool Rohre(string material)
    {
        int steig = Balance09Tests.Spieler09.SteigM * Q;
        int hoechstes = _plan.Heizung == Heizweg.Oel ? 1 : _w.Raumplan.Raeume.Where(r => r.ArtId.StartsWith("zimmer") && !r.ImBau).Max(r => r.Stockwerk);
        if (!Rohr(material, new Punkt(_w.Raumplan.Raeume.First(r => r.ArtId == "technikraum").VonM * Q, 0), Haus)) return false;
        for (int k = 1; k <= hoechstes + 1; k += 2)
        {
            int y = k * H * Q;
            var raeume = _w.Raumplan.Raeume.Where(r => (r.Stockwerk == k - 1 || r.Stockwerk == k) && !r.ImBau).ToList();
            if (k > 1 && !Rohr(material, new Punkt(steig, y - 2 * H * Q), new Punkt(steig, y))) return true;
            if (!Rohr(material, new Punkt(raeume.Min(r => r.VonM) * Q, y), new Punkt(raeume.Max(r => r.BisM) * Q, y))) return true;
        }
        return true;
    }

    /// <summary>Ein Rohrstück einmal beauftragen; klappt es nicht (Wand fehlt noch), versucht es der Spieler am nächsten Tag wieder.</summary>
    private bool Rohr(string material, Punkt a, Punkt b)
    {
        if (_gehtNicht.Contains($"Rohr{a.X > b.X}{a.Y}/{b.Y}")) return true;
        if (Geld < Polster + 600) return false;
        double vorher = Geld;
        if (_w.Baufirma.LeitungsWeg(material, a, b, out var grund) is null)
        {
            if (_gehtNicht.Add($"Rohrgrund{a}{b}")) Notiz($"Rohr {a} bis {b}: {grund}");
            return false;
        }
        _gehtNicht.Add($"Rohr{a.X > b.X}{a.Y}/{b.Y}");
        HeizungEuro += vorher - Geld;
        Notiz($"Heizungsrohr {a} bis {b} für {vorher - Geld:0} €");
        return true;
    }

    private void Anbinden()
    {
        foreach (var o in _w.Umgebung.Bekannte.Where(o => !_w.Ortsanbindung.IstAngebunden(o) && o.Art != Ortsart.Flughafen).ToList())
        {
            double preis = _w.Ortsanbindung.Angebot(o).Preis;
            if (Geld - preis < Polster) return;
            if (_w.Ortsanbindung.Anbinden(o, out _)) Notiz($"{o.Art} angebunden für {preis:0} €");
        }
    }
}
