namespace Uprise.Core.Belegschaft;

/// <summary>Eine Person im Motel oder im Bewerberpool (Personalakte, DR 9): Aufgabe, Name, Stufe 1–5, Eigenschaft, Lohn am Tag.</summary>
public sealed record Mitarbeiter(int Id, string Rolle, string Name, int Stufe, string? Eigenschaft, double LohnJeTag);
