namespace PlanYourDays_authService.Services
{
    public interface IAuthTokenRepository
    {
        Task<string?> CreateAsync(AuthToken authToken);
        Task<bool> DeleteAllUserTokensByIdAsync(string userId);
        Task<bool> DeleteByHashAsync(string tokenHash);
        Task DeleteExpiredAsync(DateTime now);
        Task<IReadOnlyList<AuthToken>> GetActiveByUserIdAsync(string userId);
        Task<AuthToken?> GetByIdAsync(string id);
        Task<AuthToken?> GetByRefreshTokenHashAsync(string tokenHash);
        Task InitIndexesAsync();
        Task<bool> RevokeAllByUserIdAsync(string userId);
        Task<AuthToken?> RevokeAndReturnByHashAsync(string tokenHash);
        Task<bool> UpdateAsync(string id, DateTime lastUsedAt);
        Task<bool> RevokeByHashAndUserIdAsync(string userId, string tokenHash);
    }
}