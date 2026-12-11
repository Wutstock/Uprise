using Uprise.Core.Welt;

namespace Uprise.Core.Betrieb;

/// <summary>
/// Müll (Bauplan 0.6, Teil C): Beim Putzen fallen Säcke an, die Reinigung trägt sie in die Sammelstelle (Abstellraum, R11).
/// Platz 8 Säcke je Meter, im Herbst und Winter die Hälfte (Holz liegt dort). Die Müllabfuhr kommt von selbst im
/// eingestellten Rhythmus (Norman F2). Ist die Sammelstelle voll, stinkt es in der Nähe. Ohne Sammelstelle bleibt der
/// Müll im Raum liegen (Sauberkeit dort höchstens 70 %).
/// </summary>
public sealed class Muellsammelstelle
{
    private readonly Raumplan _plan;

    public Muellsammelstelle(Muellregeln regeln, Raumplan plan)
    {
        Regeln = regeln;
        _plan = plan;
        AlleTage = regeln.AbfuhrAlleTage;
        NaechsteAbfuhrTag = 1 + AlleTage;
    }

    public Muellregeln Regeln { get; }

    /// <summary>Säcke in der Sammelstelle (auch die, die nicht mehr hineinpassen).</summary>
    public double Saecke { get; private set; }

    /// <summary>Rhythmus der Müllabfuhr in Tagen (1, 2 oder 3).</summary>
    public int AlleTage { get; private set; }

    /// <summary>An diesem Morgen kommt die Müllabfuhr.</summary>
    public int NaechsteAbfuhrTag { get; private set; }

    /// <summary>An diesem Morgen war die Müllabfuhr zuletzt da (für den Müllwagen im Bild; nicht gespeichert).</summary>
    public int LetzteAbfuhrTag { get; private set; }

    /// <summary>Säcke je Sammelstelle fürs Bild: drin (bis zum Platz, nach Breite verteilt) und daneben (Überlauf, an der ersten).</summary>
    public IReadOnlyDictionary<int, (int Drin, int Daneben)> Verteilung(Jahreszeit j)
    {
        var stellen = Stellen.OrderBy(r => r.Id).ToList();
        var ergebnis = new Dictionary<int, (int, int)>();
        int rest = (int)Math.Ceiling(Saecke - 1e-9);
        double je = Regeln.SaeckeJeMeter * (Kalt(j) ? Regeln.KalteJahreszeitAnteil : 1);
        foreach (var s in stellen)
        {
            int drin = Math.Min(rest, (int)Math.Floor(s.BreiteM * je));
            rest -= drin;
            ergebnis[s.Id] = (drin, 0);
        }
        if (rest > 0 && stellen.Count > 0) ergebnis[stellen[0].Id] = (ergebnis[stellen[0].Id].Item1, rest);
        return ergebnis;
    }

    public IEnumerable<Raum> Stellen => _plan.Raeume.Where(r => r.ArtId == Regeln.Sammelstelle && r.Benutzbar);

    public bool Vorhanden => Stellen.Any();

    public static bool Kalt(Jahreszeit j) => j is Jahreszeit.Herbst or Jahreszeit.Winter;

    public double Platz(Jahreszeit j) => Stellen.Sum(r => r.BreiteM) * Regeln.SaeckeJeMeter * (Kalt(j) ? Regeln.KalteJahreszeitAnteil : 1);

    public double Ueberlauf(Jahreszeit j) => Math.Max(0, Saecke - Platz(j));

    /// <summary>Säcke aus einer Reinigung dieses Raums (Zimmer 1, Imbiss 2, Bad 0,5).</summary>
    public double SaeckeVon(Raum r) =>
        Regeln.JeReinigung.GetValueOrDefault(_plan.Katalog.Gibt(r.ArtId) && _plan.Katalog[r.ArtId].IstZimmer ? "zimmer" : r.ArtId);

    /// <summary>Müll aus den heute geputzten Räumen wegtragen; ohne Sammelstelle bleibt er liegen.</summary>
    /// <returns>Säcke, die angefallen sind.</returns>
    public double Tragen(IEnumerable<int> geputzt, Sauberkeit sauberkeit)
    {
        bool stelle = Vorhanden;
        double summe = 0;
        foreach (var r in geputzt.Select(_plan.Finde).OfType<Raum>())
        {
            double s = SaeckeVon(r);
            if (s <= 0) continue;
            summe += s;
            if (!stelle) sauberkeit.Setzen(r.Id, Math.Min(sauberkeit.Wert(r.Id), Regeln.OhneSammelstelleHoechstens));
        }
        if (stelle) Saecke = Math.Round(Saecke + summe, 3);
        return summe;
    }

    /// <summary>Müllabfuhr am Morgen: holt alles, wenn heute ihr Tag ist. Liefert die Kosten (ohne Schwierigkeitsfaktor) oder null.</summary>
    public double? Abfuhr(int tag)
    {
        if (tag < NaechsteAbfuhrTag) return null;
        NaechsteAbfuhrTag = tag + AlleTage;
        if (Saecke <= 0) return null;
        LetzteAbfuhrTag = tag;
        double kosten = Regeln.AbfuhrEuro + Regeln.JeSackEuro * Math.Ceiling(Saecke - 1e-9);
        Saecke = 0;
        return kosten;
    }

    /// <summary>Rhythmus ändern; die nächste Abfuhr kommt spätestens nach dem neuen Rhythmus.</summary>
    public void RhythmusSetzen(int tage, int heute)
    {
        if (!Regeln.Rhythmen.Contains(tage)) return;
        AlleTage = tage;
        NaechsteAbfuhrTag = Math.Min(NaechsteAbfuhrTag, heute + tage);
    }

    /// <summary>Nächster Rhythmus in der Reihe (1 → 2 → 3 → 1) für den Knopf.</summary>
    public int NaechsterRhythmus()
    {
        int i = Regeln.Rhythmen.ToList().IndexOf(AlleTage);
        return Regeln.Rhythmen[(i + 1) % Regeln.Rhythmen.Count];
    }

    /// <summary>Stinkt es in diesem Raum? Nur wenn die Sammelstelle überläuft: gleiches Stockwerk ±1, bis 6 m Abstand.</summary>
    public bool Stinkt(Raum r, Jahreszeit j) =>
        Ueberlauf(j) > 0 && Stellen.Any(s => s.Id != r.Id && Math.Abs(s.Stockwerk - r.Stockwerk) <= Regeln.GestankStockwerke
            && Abstand(s, r) <= Regeln.GestankMeter);

    private static double Abstand(Raum a, Raum b) => Math.Max(0, Math.Max(a.VonM - b.BisM, b.VonM - a.BisM));

    public double Gestankabzug(Raum r, Jahreszeit j) => Stinkt(r, j) ? Regeln.GestankAbzug : 0;

    public void Setzen(double saecke, int alleTage, int naechsteTag)
    {
        Saecke = Math.Max(0, saecke);
        AlleTage = Regeln.Rhythmen.Contains(alleTage) ? alleTage : Regeln.AbfuhrAlleTage;
        NaechsteAbfuhrTag = Math.Max(1, naechsteTag);
    }

    public void Leeren(int heute = 1) => Setzen(0, Regeln.AbfuhrAlleTage, heute + Regeln.AbfuhrAlleTage);
}
