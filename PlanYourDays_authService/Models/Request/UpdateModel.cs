namespace PlanYourDays_authService.Models.Request
{
    public class UpdateModel
    {
        public string? TargetId { get; set; }
        public string? Username { get; set; }
        public string? Firstname { get; set; }
        public string? Lastname { get; set; }
        public string? Email { get; set; }
        public UserType? UserType { get; set; }
        public bool? IsActive {get; set;}
        public UserTier? Tier { get; set; }
    }
}
