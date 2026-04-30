using PlanYourDays_authService.Models.ModelCodes;

namespace PlanYourDays_authService.Models
{
    public class RegisterResult
    {
        public User? User { get; set; } = null;
        public RegisterResultCode? Status { get; set; } = null;
    }
}
