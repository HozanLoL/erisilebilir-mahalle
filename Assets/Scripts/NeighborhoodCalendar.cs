internal enum NeighborhoodSeason { Spring, Summer, Autumn, Winter }

internal static class NeighborhoodCalendar
{
    internal const double DayMinutes = 1440d;
    internal const double StartMinutes = 480d;
    internal const int DayRealSeconds = 10 * 60;
    private const double MinutesPerSecond = DayMinutes / DayRealSeconds;
    internal const int DaysPerSeason = 3;
    internal const int DaysPerYear = DaysPerSeason * 4;
    internal const double MaximumMinutes = DayMinutes * DaysPerYear * 100;

    private static readonly string[] Seasons = { "İlkbahar", "Yaz", "Sonbahar", "Kış" };

    internal static double Advance(double minutes, double elapsedSeconds) =>
        (minutes + elapsedSeconds * MinutesPerSecond) % MaximumMinutes;

    internal static NeighborhoodSeason Season(double minutes) =>
        (NeighborhoodSeason)((int)(minutes / DayMinutes) / DaysPerSeason % Seasons.Length);

    internal static string Date(double minutes, bool detailed = false)
    {
        int days = (int)(minutes / DayMinutes);
        int minute = (int)(minutes % DayMinutes);
        string stamp = $"{Seasons[(int)Season(minutes)]} {days % DaysPerSeason + 1} · {minute / 60:00}:{minute % 60:00}";
        return detailed ? $"Yıl {days / DaysPerYear + 1} · {stamp}" : stamp;
    }
}
