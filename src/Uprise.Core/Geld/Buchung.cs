using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Geld;

/// <summary>Gruppen der Kasse (Bauplan 0.4, Abschnitt 10). <see cref="Finanzierung"/> = Kredit aufnehmen und tilgen, zaehlt nicht als Gewinn.</summary>
public enum Buchungsgruppe
{
    Zimmer,
    Imbiss,
    Personal,
    Dienstleister,
    Betrieb,
    Bau,
    Kredit,
    Finanzierung,
    Forschung,
}

/// <summary>Eine Buchung: positiv = Einnahme, negativ = Ausgabe. Tag = Spieltag, dem sie zugerechnet wird.</summary>
public sealed record Buchung(int Tag, Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId = null)
{
    public static string GruppenName(Buchungsgruppe g) => g switch
    {
        Buchungsgruppe.Zimmer => T("Zimmer"),
        Buchungsgruppe.Imbiss => T("Imbiss"),
        Buchungsgruppe.Personal => T("Personal"),
        Buchungsgruppe.Dienstleister => T("Dienstleister"),
        Buchungsgruppe.Betrieb => T("Betrieb"),
        Buchungsgruppe.Bau => T("Bau"),
        Buchungsgruppe.Kredit => T("Kreditzinsen"),
        Buchungsgruppe.Forschung => T("Forschung"),
        _ => T("Kredit aufnehmen und tilgen"),
    };
}
