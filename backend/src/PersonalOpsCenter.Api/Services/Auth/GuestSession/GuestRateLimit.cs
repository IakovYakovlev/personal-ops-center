namespace PersonalOpsCenter.Api.Services.Auth.GuestSession;

public static class GuestRateLimit
{
    public const string PolicyName = "guest-session-creation";
    public const int PermitLimit = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
}
