using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Ein Einbau in einem Raum: Art und Stufe (1 = Grundausstattung).</summary>
public sealed record Einbau(string ArtId, int Stufe = 1);

/// <summary>
/// Was in welchem Raum eingebaut ist (Bauplan 0.8 Teile A–C, Norman R19/R20): Technik im Technikraum (1 Platz je Meter)
/// und aufgerüstete Zimmerteile. Zimmerteile ohne Eintrag stehen auf Stufe 1. Kennt Preise und Wirkung, rechnet nicht selbst
/// Strom oder Gäste – das fragen Versorgung und Gäste hier ab.
/// </summary>
public sealed class Einbauplan
{
    public const string Technikraum = "technikraum";

    private readonly Dictionary<int, List<Einbau>> _je = new();
    private readonly Raumplan _plan;

    public Einbauplan(Einbauregeln regeln, Raumplan plan)
    {
        Regeln = regeln;
        _plan = plan;
        _plan.Geaendert += Aufraeumen;
    }

    public Einbauregeln Regeln { get; }

    /// <summary>Ist die Forschung da? Setzt die Spielwelt (im Sandkasten alles frei).</summary>
    public Func<string, bool> Erforscht { get; set; } = _ => true;

    /// <summary>Anzeigename einer Forschung für Gründe (setzt die Spielwelt).</summary>
    public Func<string, string> ForschungName { get; set; } = id => id;

    public event Action? Geaendert;

    public IReadOnlyList<Einbau> Von(int raumId) => _je.TryGetValue(raumId, out var l) ? l : Array.Empty<Einbau>();

    public IReadOnlyDictionary<int, List<Einbau>> Alle => _je;

    // ---------- Technikraum ----------

    public int Plaetze(Raum r) => r.ArtId == Technikraum ? (int)Math.Floor(r.BreiteM * Regeln.PlaetzeJeMeter(r.Stockwerk)) : 0;

    public int Belegt(int raumId) => Von(raumId).Where(e => !Regeln[e.ArtId].IstZimmerteil).Sum(e => Regeln[e.ArtId].Plaetze);

    /// <summary>Passen diese Einbauten in einen Technikraum dieser Breite? null = ja, sonst der Grund (Prüffall 92).</summary>
    /// <param name="stockwerk">Unter der Erde (Facility-Bereich) gibt es mehr Plätze je Meter (Teil F).</param>
    public string? PasstIn(int breiteM, IEnumerable<string> arten, int stockwerk = 0)
    {
        var liste = arten.ToList();
        double jeMeter = Regeln.PlaetzeJeMeter(stockwerk);
        int platz = (int)Math.Floor(breiteM * jeMeter), noetig = liste.Sum(a => Regeln[a].Plaetze);
        if (noetig > platz) return T("Passt nicht: braucht {0} Plätze, der Raum hat {1} ({2:0.#} Platz je Meter).", noetig, platz, jeMeter);
        foreach (var a in liste)
            if (Regeln[a].Braucht is { } b && !liste.Contains(b))
                return T("{0} geht nur zusammen mit {1}.", Regeln[a].Name, Regeln[b].Name);
        return null;
    }

    /// <summary>Preis der Einbauten beim Bau des Raums.</summary>
    public double Preis(IEnumerable<string> arten) => arten.Sum(a => Regeln[a].Euro);

    /// <summary>Neuer Raum mit diesen Einbauten (beim Bau; wirken, sobald der Raum benutzbar ist).</summary>
    public void Setzen(int raumId, IEnumerable<Einbau> einbauten)
    {
        var liste = einbauten.ToList();
        if (liste.Count == 0) _je.Remove(raumId);
        else _je[raumId] = liste;
        Geaendert?.Invoke();
    }

    /// <summary>Einen Technik-Einbau nachrüsten: Platz, Voraussetzung und Geld prüfen.</summary>
    public bool Einbauen(Raum r, string artId, Kasse kasse, out string? grund)
    {
        grund = r.ArtId != Technikraum ? T("Nur im Technikraum.") : null;
        grund ??= ForschungFehlt(artId);
        grund ??= PasstIn(r.BreiteM, Von(r.Id).Where(e => !Regeln[e.ArtId].IstZimmerteil).Select(e => e.ArtId).Append(artId), r.Stockwerk);
        if (grund is not null) return false;
        if (!kasse.Bezahlen(Buchungsgruppe.Bau, T("Einbau {0}", Regeln[artId].Name), Regeln[artId].Euro, out grund, r.Id)) return false;
        Setzen(r.Id, Von(r.Id).Append(new Einbau(artId)));
        return true;
    }

    /// <summary>Grund, falls das Gerät erst nach einer Forschung geht (Router, R39-2); sonst null.</summary>
    public string? ForschungFehlt(string artId) =>
        Regeln[artId].Forschung is { } f && !Erforscht(f) ? T("Erst erforschen: {0}.", ForschungName(f)) : null;

    /// <summary>Stufe eines Einbaus oder Zimmerteils im Raum (Zimmerteile ohne Eintrag = 1, fehlende Technik = 0).</summary>
    public int Stufe(int raumId, string artId) =>
        Von(raumId).FirstOrDefault(e => e.ArtId == artId)?.Stufe ?? (Regeln.Finde(artId)?.IstZimmerteil == true ? 1 : 0);

    /// <summary>Warum der Teil nicht aufgerüstet werden kann (null = es geht), Prüffall 95.</summary>
    public string? AufruestenGrund(Raum r, string artId, bool belegt)
    {
        var art = Regeln.Finde(artId);
        if (art is null) return T("Unbekannt.");
        if (art.IstZimmerteil && !_plan.Katalog[r.ArtId].IstZimmer) return T("Nur in Gästezimmern.");
        int jetzt = Stufe(r.Id, artId);
        if (jetzt == 0) return T("{0} ist hier nicht eingebaut.", art.Name);
        if (art.Stufe(jetzt + 1) is not { } neu) return T("{0} ist schon auf der höchsten Stufe.", art.NameIn(jetzt));
        if (neu.Forschung is { } f && !Erforscht(f)) return T("Braucht zuerst die Forschung „{0}“.", ForschungName(f));
        if (belegt) return T("Das Zimmer ist belegt: Aufrüsten geht, sobald es frei ist.");
        return null;
    }

    /// <summary>Einen Teil eine Stufe höher bringen (Bauplan 0.8 Teile B, C).</summary>
    public bool Aufruesten(Raum r, string artId, Kasse kasse, bool belegt, out string? grund)
    {
        grund = AufruestenGrund(r, artId, belegt);
        if (grund is not null) return false;
        var art = Regeln[artId];
        int neu = Stufe(r.Id, artId) + 1;
        if (!kasse.Bezahlen(Buchungsgruppe.Bau, T("Aufrüsten: {0}", art.NameIn(neu)), art.Stufe(neu)!.Euro, out grund, r.Id)) return false;
        var liste = Von(r.Id).Where(e => e.ArtId != artId).Append(new Einbau(artId, neu)).ToList();
        Setzen(r.Id, liste);
        return true;
    }

    // ---------- Wirkung ----------

    /// <summary>Leistung, die ein benutzbarer Technikraum in dieses Netz einspeist.</summary>
    public double Leistung(Raum r, Medium m) => !r.Benutzbar ? 0
        : Von(r.Id).Select(e => Regeln[e.ArtId]).Where(a => a.Medium == m && !a.IstZimmerteil && Laeuft(a.Id)).Sum(a => a.Leistung);

    /// <summary>Hat der Einbau alles, was er zum Laufen braucht (Ölkessel: Öltank)? Setzt die Spielwelt.</summary>
    public Func<string, bool> Laeuft { get; set; } = _ => true;

    /// <summary>Betriebskosten des Raums am Tag für dieses Medium (Diesel, Pumpe).</summary>
    public double Kosten(Raum r, Medium m) => !r.Benutzbar ? 0
        : Von(r.Id).Where(e => Regeln[e.ArtId].Medium == m && !Regeln[e.ArtId].IstZimmerteil).Sum(e => Regeln[e.ArtId].KostenIn(e.Stufe));

    /// <summary>Komfort und Preisaufschlag der aufgerüsteten Zimmerteile (Bauplan 0.8 Teil C).</summary>
    public (double Komfort, double Preis) Zimmerplus(int raumId)
    {
        double k = 0, p = 0;
        foreach (var e in Von(raumId).Where(e => Regeln.Finde(e.ArtId)?.IstZimmerteil == true))
            for (int s = 2; s <= e.Stufe; s++)
                if (Regeln[e.ArtId].Stufe(s) is { } st)
                {
                    k += st.Komfort;
                    p += st.Preis;
                }
        return (k, p);
    }

    /// <summary>Abgerissene Räume verlieren ihre Einbauten.</summary>
    private void Aufraeumen()
    {
        var weg = _je.Keys.Where(id => _plan.Finde(id) is null).ToList();
        foreach (var id in weg) _je.Remove(id);
    }

    public void Leeren() => _je.Clear();
}
