namespace PlanYourDays_authService.Models.Request
{
    public class UpdateTierModel
    {
        public string TargetId{ get; set; }
        public UserTier? UserTier { get; set; }
    }
}
