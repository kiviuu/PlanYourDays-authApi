using FluentValidation;

namespace PlanYourDays_authService.Models.Request.EndpointFilters
{
    public class BaseEndpointFilter<T> : IEndpointFilter where T : class
    {
        private readonly IValidator<T> _validator;
        public BaseEndpointFilter(IValidator<T> validator)
        {
            this._validator = validator;
        }
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var model = context.Arguments.FirstOrDefault(x => x is T) as T;
            if (model is null)
            {
                var errors = new List<string>() { "Model is Empty." };
                return Results.BadRequest(errors);
            }
            var result = await _validator.ValidateAsync(model, opt => opt.IncludeAllRuleSets());
            if (!result.IsValid)
            {
                return Results.ValidationProblem(result.ToDictionary());
            }
            return await next(context);
        }
    }
}
