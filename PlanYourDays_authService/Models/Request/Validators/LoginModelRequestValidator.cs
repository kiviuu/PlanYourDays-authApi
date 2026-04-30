using FluentValidation;

namespace PlanYourDays_authService.Models.Request.Validators
{
    public class LoginModelRequestValidator : AbstractValidator<LoginModel>
    {
        public LoginModelRequestValidator()
        {
            RuleSet("Login", () =>
            {
                RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required.");
                RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("Incorrect email format.");
            });
        }
    }
}
