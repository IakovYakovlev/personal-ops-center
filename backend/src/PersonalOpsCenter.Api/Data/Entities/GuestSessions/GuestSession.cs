namespace PersonalOpsCenter.Api.Data.Entities.GuestSessions;

public sealed class GuestSession
{
    private GuestSession()
    {
    }

    private GuestSession(Guid id, DateTime createdAtUtc, DateTime expiresAtUtc)
    {
        Id = id;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime ExpiresAtUtc { get; private set; }

    public static GuestSession Create(DateTime createdAtUtc, DateTime expiresAtUtc)
    {
        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Session creation time must be UTC.", nameof(createdAtUtc));
        }

        if (expiresAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Session expiration time must be UTC.", nameof(expiresAtUtc));
        }

        if (expiresAtUtc <= createdAtUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(expiresAtUtc), "Session expiration must follow creation.");
        }

        return new GuestSession(Guid.NewGuid(), createdAtUtc, expiresAtUtc);
    }
}
