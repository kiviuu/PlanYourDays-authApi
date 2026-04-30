using FluentValidation;

namespace PlanYourDays_authService.Models.Request.Validators
{
    public class UpdateTierModelRequestValidator : AbstractValidator<UpdateTierModel>
    {
        public UpdateTierModelRequestValidator()
        {
            RuleSet("UpdateTier", () =>
            {
                RuleFor(el => el.UserTier).NotNull().IsInEnum().WithMessage("Use correct UserType");
                RuleFor(el => el.TargetId).NotEmpty().WithMessage("TargetId is required.");
            });
        }
    }
}
