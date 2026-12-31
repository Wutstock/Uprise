namespace Uprise.Core.Statik;

/// <summary>Seitlicher Wind für die Statik (Paket Hochbau mit Stahl, Norman R45-1, 31.12.2026).</summary>
/// <param name="KNjeM2">Winddruck auf die Seitenwand.</param>
/// <param name="AbHoeheM">Darunter wirkt kein Wind.</param>
public readonly record struct Windlast(double KNjeM2, double AbHoeheM);
