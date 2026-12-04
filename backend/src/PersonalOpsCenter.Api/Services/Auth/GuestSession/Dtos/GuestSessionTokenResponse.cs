namespace PersonalOpsCenter.Api.Services.Auth.GuestSession.Dtos;

public sealed record GuestSessionTokenResponse(string AccessToken, string TokenType, DateTime ExpiresAt);
