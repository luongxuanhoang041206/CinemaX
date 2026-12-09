namespace BookingTicket.Domain.Enums;

public static class MovieStatus
{
    public const string NowShowing = "NowShowing";
    public const string ComingSoon = "ComingSoon";
    public const string Ended = "Ended";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        NowShowing,
        ComingSoon,
        Ended
    };

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return All.FirstOrDefault(s => string.Equals(s, value.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
