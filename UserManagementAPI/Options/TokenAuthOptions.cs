namespace UserManagementAPI.Options;

public sealed class TokenAuthOptions
{
    public List<string> AllowedTokens { get; init; } = new();
}