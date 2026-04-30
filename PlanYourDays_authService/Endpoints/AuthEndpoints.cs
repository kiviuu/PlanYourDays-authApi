using Microsoft.AspNetCore.Http.HttpResults;
using PlanYourDays_authService.Models;
using PlanYourDays_authService.Models.ModelCodes;
using PlanYourDays_authService.Models.Request;
using PlanYourDays_authService.Models.Request.EndpointFilters;
using PlanYourDays_authService.Services;


namespace PlanYourDays_authService.Endpoints
{
    public static class AuthEndpoints
    {
        public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpointRouteBuilder)
        {
            var group = endpointRouteBuilder.MapGroup("/auth").WithTags("Auth").WithOpenApi();
            group.MapPost("/register", Register)
                .AddEndpointFilter<BaseEndpointFilter<RegisterModel>>()
                .WithName("Register");
            group.MapPost("/login", Login)
                .AddEndpointFilter<BaseEndpointFilter<LoginModel>>()
                .WithName("Login");
            group.MapPost("/refresh", Refresh)
                .AddEndpointFilter<BaseEndpointFilter<RefreshModel>>()
                .WithName("Refresh")
                .RequireAuthorization("Member");
            group.MapPost("/logout", Logout).WithName("Logout");
            group.MapPut("/update-user", UpdateUser)
                .AddEndpointFilter<BaseEndpointFilter<UpdateModel>>()
                .WithName("UpdateUser")
                .RequireAuthorization("Member");
            group.MapPut("/update-role", UpdateRole)
                .AddEndpointFilter<BaseEndpointFilter<UpdateRoleModel>>()
                .WithName("UpdateType")
                .RequireAuthorization("AdminOnly");
            group.MapPut("/update-tier", UpdateTier)
                .AddEndpointFilter<BaseEndpointFilter<UpdateTierModel>>()
                .WithName("UpdateTier")
                .RequireAuthorization("AdminOrModerator");
            return group;
        }

        private static async Task<Results<Created,BadRequest<string>,ProblemHttpResult>> Register(
                RegisterModel registerModel, IUserService userService
            )
        {
            try
            {
                RegisterResult result = await userService.Register(registerModel.Username, registerModel.Firstname,
                    registerModel.Lastname, registerModel.Email, registerModel.Password);
                if (result.Status is RegisterResultCode.Success) return TypedResults.Created();
                return TypedResults.BadRequest($"{result.Status.GetMessage()}");
            }
            catch (Exception ex)
            {
                return TypedResults.Problem(statusCode: 500, title: "Internal Server Error",
                    detail: ex.Message);
            }
        }

        private static async Task<Results<Ok<AuthResult>,BadRequest<string>, ProblemHttpResult, IResult>> Login(LoginModel loginModel,
            HttpContext context, IUserService userService)
        {
            try
            {
                DeviceInfo deviceInfo = new()
                {
                    UserAgent = context.Request.Headers["User-Agent"].ToString(),
                    IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknow"
                };

                AuthResult authResult = await userService.Login(loginModel.Email, loginModel.Password, deviceInfo);
                if (authResult.Status is AuthResultCode.UserLocked)
                {
                    return TypedResults.Json(new
                    {
                        message = authResult.Status.GetMessage(),
                        lockedUntil = authResult.LockedUntil,
                    }, statusCode: StatusCodes.Status423Locked);
                }
                if (authResult.Status is not AuthResultCode.Success) return TypedResults.BadRequest($"{authResult.Status.GetMessage()}");
                return TypedResults.Ok(authResult);
            }
            catch(Exception ex)
            {
                return TypedResults.Problem(statusCode: 500, title: "Internal Server Error",
                    detail: ex.Message);
            }
        }

        private static async Task<Results<Ok<AuthResult>, BadRequest<string>, UnauthorizedHttpResult, ProblemHttpResult>> Refresh(RefreshModel refreshModel,
            IUserService userService)
        {
            try
            {
                AuthResult authResult = await userService.RenewAccess(refreshModel.RefreshToken);
                if (authResult.Status is AuthResultCode.RefreshRevoked || authResult.Status is AuthResultCode.RefreshTimeout)
                {
                    return TypedResults.Unauthorized();
                }
                if (authResult.Status is not AuthResultCode.Success)
                {
                    return TypedResults.BadRequest($"{authResult.Status.GetMessage()}");
                }
                return TypedResults.Ok(authResult);
            }
            catch (Exception)
            {
                return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
            }
        }

        private static async Task<Results<NoContent, ProblemHttpResult>> Logout(RefreshModel refreshModel,
            IUserService userService, HttpContext httpContext)
        {
            try
            {
                string? userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                await userService.Logout(userId,refreshModel.RefreshToken);
                return TypedResults.NoContent();
            }
            catch (Exception)
            {
                return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
            }
        }

        // Change Password logic??
        private static async Task<Results<NoContent, ProblemHttpResult, IResult>> UpdateUser(UpdateModel updateModel,
            IUserService userService, HttpContext context)
        {
            try
            {
                string? senderId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var res = await userService.UpdateUserDataAsync(senderId, updateModel);
                if (res.Status is AuthResultCode.AccessDenied)
                {
                     return TypedResults.Json(new
                     {
                         message = res.Status.GetMessage()
                     }, statusCode: StatusCodes.Status403Forbidden);
                }
                if (res.Status is AuthResultCode.Failed)
                {
                    return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
                }
                return TypedResults.NoContent();
            }
            catch
            {
                return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
            }
        }

        private static async Task<IResult> UpdateTier(UpdateTierModel updateTierModel, 
            IUserService userService, HttpContext context)
        {
            try
            {
                string? senderId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var res = await userService.UpdateUserTierAsync(senderId, updateTierModel.TargetId, updateTierModel.UserTier.Value);
                if (res.Status is AuthResultCode.AccessDenied)
                {
                    return TypedResults.Json(new
                    {
                        message = res.Status.GetMessage()
                    }, statusCode: StatusCodes.Status403Forbidden);
                }
                if (res.Status is AuthResultCode.Failed)
                {
                    return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
                }
                return TypedResults.NoContent();
            }
            catch
            {
                return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
            }
        }

        private static async Task<IResult> UpdateRole(UpdateRoleModel updateRoleModel, 
            IUserService userService, HttpContext context)
        {
            try
            {
                string? senderId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var res = await userService.UpdateUserRoleAsync(senderId, updateRoleModel.TargetId, updateRoleModel.UserType.Value);
                if (res.Status is AuthResultCode.AccessDenied)
                {
                    return TypedResults.Json(new
                    {
                        message = res.Status.GetMessage()
                    }, statusCode: StatusCodes.Status403Forbidden);
                }
                if (res.Status is AuthResultCode.Failed)
                {
                    return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
                }
                return TypedResults.NoContent();
            }
            catch
            {
                return TypedResults.Problem(statusCode: 500, title: "Internal Server Error");
            }
        }
    }
}
