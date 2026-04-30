namespace PlanYourDays_authService.Services
{
    public interface IJwtService
    {
        AuthResult? GenerateTokens(string userId, IEnumerable<Claim> extra);
        ClaimsPrincipal? ValidateAccessToken(string accessToken);
    }
}