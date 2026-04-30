using PlanYourDays_authService.Models.Request;

namespace PlanYourDays_authService.Services
{
    public interface IUserService
    {
        Task<AuthResult> Login(string email, string password, DeviceInfo? deviceInfo);
        Task Logout(string userId, string refreshToken);
        Task<RegisterResult> Register(string username, string firstname, string lastname, string email, string password);
        Task<AuthResult> RenewAccess(string refreshToken);
        Task<AuthResult> UpdateUserDataAsync(string senderId, UpdateModel updateModel);
        Task<AuthResult> UpdateUserTierAsync(string senderId, string targetId, UserTier userTier);
        Task<AuthResult> UpdateUserRoleAsync(string senderId, string targetId, UserType userRole);
    }
}