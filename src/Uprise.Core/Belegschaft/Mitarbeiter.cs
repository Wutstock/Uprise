namespace Uprise.Core.Belegschaft;

/// <summary>
/// Eine Person im Motel oder im Bewerberpool (Personalakte, DR 9): Aufgabe, Name, Stufe 1–5, Eigenschaft, Lohn am Tag.
/// Für die Personalakte (Norman 10.12.2026, T-77): Alter, Spieltag der Einstellung und eine Zahl für das Aussehen des Bilds.
/// </summary>
public sealed record Mitarbeiter(int Id, string Rolle, string Name, int Stufe, string? Eigenschaft, double LohnJeTag,
    int Alter = 40, int SeitTag = 1, int Aussehen = 0);
