namespace PlanYourDays_authService.Models
{
    public record JwtOptions(string Issuer, string Authority, string Audience,
        string SecretKey, int AccessLiveInMinutes, int RefreshLiveInMinutes, int ClockSkewInSeconds) { };
}
