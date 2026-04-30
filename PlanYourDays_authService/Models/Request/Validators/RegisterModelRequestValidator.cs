using FluentValidation;

namespace PlanYourDays_authService.Models.Request.Validators
{
    public class RegisterModelRequestValidator : AbstractValidator<RegisterModel>
    {
        public RegisterModelRequestValidator(PasswordRequairments po)
        {
            RuleSet("Register", () => {
                RuleFor(x => x.Password).NotEmpty().MinimumLength(po.MinLength).WithMessage($"Minimum password length: {po.MinLength}");
                if (po.Digit)
                {
                    RuleFor(x => x.Password).Must(x => x.Any(char.IsDigit)).WithMessage("Password has to contain Digit.");
                }
                if (po.Special)
                {
                    RuleFor(x => x.Password).Must(x => x.Any(c => !char.IsLetterOrDigit(c))).WithMessage("Password has to contain Special Character.");
                }
                if (po.LowerCase)
                {
                    RuleFor(x => x.Password).Must(x => x.Any(char.IsLower)).WithMessage("Password has to contain Lowercase Character.");
                }
                if (po.UpperCase)
                {
                    RuleFor(x => x.Password).Must(x => x.Any(char.IsUpper)).WithMessage("Password has to contain Uppercase Character.");
                }

                RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("Email format is incorrect.");

                RuleFor(x => x.Username).NotEmpty().WithMessage("Username is required.");

                RuleFor(x => x.Firstname).NotEmpty().WithMessage("Firstname is required.");

                RuleFor(x => x.Lastname).NotEmpty().WithMessage("Lastname is required.");
                
            });
        }
    }
}
