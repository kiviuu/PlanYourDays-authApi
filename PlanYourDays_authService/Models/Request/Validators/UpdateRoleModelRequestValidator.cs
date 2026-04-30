using FluentValidation;

namespace PlanYourDays_authService.Models.Request.Validators
{
    public class UpdateRoleModelRequestValidator : AbstractValidator<UpdateRoleModel>
    {
        public UpdateRoleModelRequestValidator()
        {
            RuleSet("UpdateRole", () =>
            {
                RuleFor(el => el.UserType).NotNull().IsInEnum().WithMessage("Use correct UserRole.");
                RuleFor(el => el.TargetId).NotEmpty().WithMessage("TargetId is required.");
            });
        }
    }
}
