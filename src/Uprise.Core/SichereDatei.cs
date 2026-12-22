namespace Uprise.Core;

/// <summary>
/// Schreibt Dateien so, dass ein Absturz oder Stromausfall mitten im Speichern den alten Stand nicht zerstört
/// (Code-Prüfung 0.9, D-01): erst eine Hilfsdatei „.neu“ ganz auf die Platte schreiben, dann austauschen; der vorige
/// Stand bleibt als „.bak“ liegen. Beim Lesen hilft <see cref="Lesen"/>, wenn die Hauptdatei fehlt oder kaputt ist.
/// </summary>
public static class SichereDatei
{
    public const string Neu = ".neu";
    public const string Sicherung = ".bak";

    public static void Schreiben(string pfad, string text)
    {
        string neu = pfad + Neu;
        using (var strom = new FileStream(neu, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var schreiber = new StreamWriter(strom))
        {
            schreiber.Write(text);
            schreiber.Flush();
            strom.Flush(flushToDisk: true);
        }
        if (File.Exists(pfad)) File.Replace(neu, pfad, pfad + Sicherung, ignoreMetadataErrors: true);
        else File.Move(neu, pfad);
    }

    /// <summary>Liest die Datei; geht das nicht oder lehnt <paramref name="pruefen"/> den Inhalt ab, die Sicherung.
    /// Ergebnis: Text und ob er aus der Sicherung stammt. Wirft den ersten Fehler, wenn beide nicht gehen.</summary>
    public static (string Text, bool AusSicherung) Lesen(string pfad, Action<string> pruefen)
    {
        try
        {
            string text = File.ReadAllText(pfad);
            pruefen(text);
            return (text, false);
        }
        catch (Exception erster) when (File.Exists(pfad + Sicherung) && erster is not OutOfMemoryException)
        {
            try
            {
                string alt = File.ReadAllText(pfad + Sicherung);
                pruefen(alt);
                return (alt, true);
            }
            catch
            {
                throw erster;
            }
        }
    }
}
