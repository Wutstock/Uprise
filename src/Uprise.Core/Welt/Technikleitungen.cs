using Uprise.Core.Versorgung;

namespace Uprise.Core.Welt;

/// <summary>
/// Normans Test 0.8 (T-190, 16.12.2026): Bekommt ein fertiger Technikraum einen Generator, liegt das Stromkabel gleich rundherum
/// (Decke, Boden, beide Wände); bekommt er Wassertank oder Pumpe, ebenso das Wasserrohr. Wo eine Leitung den Ring berührt,
/// hängt der Raum damit am Netz. Genommen wird das stärkste erforschte Material; die Ringleitung kostet nichts extra
/// (Vorschlag Team, im Einbaupreis enthalten). Wo schon eine Leitung derselben Art liegt oder nichts trägt, bleibt die Seite frei.
/// </summary>
public sealed class Technikleitungen
{
    private readonly Raumplan _plan;
    private readonly Leitungsplan _leitungen;
    private readonly Func<Raum, Medium, double> _erzeugung;
    /// <summary>Schon gelegte Ringe (Raum, Art) – jeder Ring nur einmal je Sitzung, damit Gelöschtes nicht gleich wiederkommt.</summary>
    private readonly HashSet<(int RaumId, Medium Art)> _gelegt = new();

    public Technikleitungen(Raumplan plan, Leitungsplan leitungen, Func<Raum, Medium, double> erzeugung)
    {
        _plan = plan;
        _leitungen = leitungen;
        _erzeugung = erzeugung;
    }

    /// <summary>Beim Laden aus: erst wenn alles da ist, wird geprüft (sonst kämen Ringe vor den gespeicherten Leitungen).</summary>
    public bool Aktiv { get; set; } = true;

    /// <summary>Nach dem Laden: Merkliste leeren und einmal prüfen.</summary>
    public void Neu()
    {
        _gelegt.Clear();
        Aktiv = true;
        Legen();
    }

    /// <summary>Legt fehlende Ringe für Technikräume, die Strom/Wasser erzeugen. Gibt die Zahl neuer Leitungsstücke zurück.</summary>
    public int Legen()
    {
        if (!Aktiv) return 0;
        int neu = 0;
        foreach (var r in _plan.Raeume.Where(r => r.ArtId == Einbauplan.Technikraum && r.Benutzbar).ToList())
            foreach (var m in new[] { Medium.Strom, Medium.Wasser, Medium.Waerme })
                if (_erzeugung(r, m) > 0 && _gelegt.Add((r.Id, m)))
                    neu += Ring(r, m);
        return neu;
    }

    private int Ring(Raum r, Medium m)
    {
        var material = _leitungen.Regeln.Materialien
            .Where(x => x.Medium == m && x.Kaufbar && (x.Forschung is null || _leitungen.Erforscht(x.Forschung)))
            .OrderByDescending(x => x.Kapazitaet).FirstOrDefault();
        if (material is null) return 0;
        int q = Punkt.ViertelJeMeter, h = _plan.Katalog.RaumhoeheM;
        int x0 = r.VonM * q, x1 = r.BisM * q, y0 = r.BodenM(h) * q, y1 = r.DeckeM(h) * q;
        var seiten = new[]
        {
            (new Punkt(x0, y1), new Punkt(x1, y1)), // Decke
            (new Punkt(x0, y0), new Punkt(x0, y1)), // linke Wand
            (new Punkt(x1, y0), new Punkt(x1, y1)), // rechte Wand
            (new Punkt(x0, y0), new Punkt(x1, y0)), // Boden
        };
        int neu = 0;
        foreach (var (a, b) in seiten)
            if (_leitungen.Pruefen(material.Id, a, b, out _) is { } l)
            {
                _leitungen.Fertigstellen(_leitungen.Hinzufuegen(l).Id);
                neu++;
            }
        return neu;
    }
}
