using FluentValidation;

namespace PlanYourDays_authService.Models.Request.Validators
{
    public class UpdateModelRequestValidator : AbstractValidator<UpdateModel>
    {
        public UpdateModelRequestValidator()
        {
            RuleSet("UpdateUser", () =>
            {
                RuleFor(el => el.Email).EmailAddress().WithMessage("Incorrect email format.");
                RuleFor(el => el.TargetId).NotEmpty().WithMessage("TargetId is required.");
            });
        }
    }
}
