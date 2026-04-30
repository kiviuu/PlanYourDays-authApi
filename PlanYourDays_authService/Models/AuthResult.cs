namespace PlanYourDays_authService.Models
{
    public class AuthResult
    {
        public string UserId { get; set; } = null!;
        public string AccessToken { get; set; } = null!;
        public string RefreshToken { get; set; } = null!;
        public DateTime AccessTokenExpiresAt {  get; set; } = DateTime.UtcNow;
        public AuthResultCode? Status { get; set; } = null;
        public DateTime? LockedUntil { get; set; } = null;
    }
}
