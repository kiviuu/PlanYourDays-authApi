namespace PlanYourDays_authService.Models.Request
{
    public class UpdateRoleModel
    {
        public string TargetId { get; set; }
        public UserType? UserType { get; set; }
    }
}
