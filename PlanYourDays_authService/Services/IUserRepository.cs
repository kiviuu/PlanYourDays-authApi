namespace PlanYourDays_authService.Services
{
    public interface IUserRepository
    {
        Task<bool> CreateUserAsync(User user);
        Task<bool> DeleteUserAsync(string id, IClientSessionHandle? session = null);
        Task<User?> GetUserByEmailAsync(string email);
        Task<User?> GetUserByIdAsync(string id);
        Task InitIndexesAsync();
        Task<User?> UpdateUserDataAsync(string id, string? username = null, string? firstname = null, string? lastname = null, string? email = null, string? passwordHash = null, IClientSessionHandle? session = null);
        Task<bool> UpdateUserTierAsync(string id, UserTier newTier, IClientSessionHandle? session = null);
        Task<bool> UpdateUserRoleAsync(string id, UserType newType, IClientSessionHandle? session = null);
        Task<User?> InvalidPasswordAttempt(string email, DateTime loginAttempt);
        Task<bool> LockUserUntil(string userId, DateTime lockUntil);
        Task<User?> SuccessLoginAttempt(string userId, DateTime loginTime);
    }
}