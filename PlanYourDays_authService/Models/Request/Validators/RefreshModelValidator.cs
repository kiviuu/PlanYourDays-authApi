using FluentValidation;

namespace PlanYourDays_authService.Models.Request.Validators
{
    public class RefreshModelValidator : AbstractValidator<RefreshModel>
    {
        public RefreshModelValidator() 
        {
            RuleSet("RefreshAndLogout", () =>
            {
                RuleFor(x => x.RefreshToken).NotEmpty().WithMessage("Refresh token is required.");
            });  
        }
    }
}
