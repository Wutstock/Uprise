namespace Uprise.Core.Wetter;

/// <summary>Zahlen für den Wind am Hochhaus (Daten/hochbau.json „wind“; Paket Hochbau, Norman R45-1).</summary>
/// <param name="AbHoeheM">Ab dieser Höhe drückt der Wind (24 m = über dem 8. Stockwerk).</param>
/// <param name="SturmKNjeM2">Winddruck bei Sturm.</param>
/// <param name="SonstAnteil">Anteil davon bei jedem anderen Wetter.</param>
/// <param name="WarnStundenVorher">So früh warnt der Wetterbericht, wenn der Turm dem Sturm nicht standhielte.</param>
public sealed record Windregeln(double AbHoeheM, double SturmKNjeM2, double SonstAnteil, double WarnStundenVorher)
{
    public static Windregeln Standard() => Datenquelle.Json<Huelle>(Datenquelle.Text("hochbau.json")).Wind;

    private sealed record Huelle(Windregeln Wind);
}
