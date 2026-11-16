using System;
using System.IO;
using System.Windows.Forms;
public static class AppLogger
{
    private static readonly string logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "activity.txt");

    public static void Log(string activityType, bool success, string details, string senderReceiver)
    {
        string statusText = success ? "USPEH" : "NEUSPEH";
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        // Format zapisivanja u fajl (bez ključeva i čistog teksta poruka!)
        string logLine = $"[{timestamp}] | [{activityType}] | Status: {statusText} | Učesник: {senderReceiver} | Detalji: {details}";

        try
        {
            // Upis u .txt fajl u bin/Debug
            File.AppendAllText(logFilePath, logLine + Environment.NewLine);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri upisu u log fajl: {ex.Message}");
        }

        // Ispis u konzolu sa jasnim naznakom uspeha/neuspеха
        string consoleOutput = $"[{timestamp}] ({statusText}) {activityType} -> {senderReceiver}: {details}";
        Console.WriteLine(consoleOutput);
    }
}