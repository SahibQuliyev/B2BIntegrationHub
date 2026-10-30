namespace B2BIntegrationHub.Utils;

public static class Helper
{
    public static DateTime TimeTillSeconds()
    {
        var dateTime = DateTime.UtcNow;
        var cleanTime = dateTime.AddTicks(-(dateTime.Ticks % TimeSpan.TicksPerSecond));
        return cleanTime;
    }
}
