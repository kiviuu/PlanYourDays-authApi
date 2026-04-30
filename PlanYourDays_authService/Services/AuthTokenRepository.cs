namespace PlanYourDays_authService.Services
{
    public class AuthTokenRepository : IAuthTokenRepository
    {
        private IMongoDatabase _database;
        private IMongoCollection<AuthToken> _authTokensCollection;
        private readonly ILogger<AuthTokenRepository> _logger;
        public AuthTokenRepository(IMongoDatabase mongoDatabase, ILogger<AuthTokenRepository> logger)
        {
            _database = mongoDatabase;
            _logger = logger;
            _authTokensCollection = _database.GetCollection<AuthToken>("auth_tokens");
        }
        public async Task<AuthToken?> GetByIdAsync(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            try
            {
                var authToken = await _authTokensCollection
                    .Find(Builders<AuthToken>.Filter.Eq(eq => eq.Id, id)).FirstOrDefaultAsync();
                if (authToken is not null)
                {
                    return authToken;
                }
                return null;
            }
            catch (Exception)
            {
                _logger.LogWarning($"Error during get token with id={id}.");
                return null;
            }
        }
        public async Task<string?> CreateAsync(AuthToken authToken)
        {
            if (authToken is null || string.IsNullOrEmpty(authToken.RefreshTokenHash)
                || string.IsNullOrEmpty(authToken.UserId)) return null;
            try
            {
                await _authTokensCollection.InsertOneAsync(authToken);
                if (!string.IsNullOrEmpty(authToken.Id)) return authToken.Id;
                return null;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during new refresh token creation for user with id={authToken.UserId}.");
                return null;
            }
        }
        public async Task<bool> RevokeAllByUserIdAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            try
            {
                var filter = Builders<AuthToken>.Filter.Eq(eq => eq.UserId, userId);
                var result = await _authTokensCollection.UpdateManyAsync(filter,
                        Builders<AuthToken>.Update.Combine(
                            Builders<AuthToken>.Update.Set(el => el.IsRevoked, true),
                            Builders<AuthToken>.Update.Set(el => el.RevokedAt, DateTime.UtcNow)
                        )
                    );
                return result.ModifiedCount > 0;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during revoke all tokens for user with id={userId}.");
                return false;
            }
        }
        public async Task<bool> DeleteAllUserTokensByIdAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            try
            {
                var filter = Builders<AuthToken>.Filter.Eq(eq => eq.UserId, userId);
                await _authTokensCollection.DeleteManyAsync(filter);
                return true;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during delete all tokens for user with id={userId}.");
                return false;
            }
        }
        public async Task<bool> DeleteByHashAsync(string tokenHash)
        {
            if (string.IsNullOrEmpty(tokenHash)) return false;
            try
            {
                var result = await _authTokensCollection.DeleteOneAsync(Builders<AuthToken>.Filter.Eq(eq => eq.RefreshTokenHash, tokenHash));
                return result.DeletedCount > 0;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during delete token with hash={tokenHash}");
                return false;
            }
        }
        public async Task<AuthToken?> GetByRefreshTokenHashAsync(string tokenHash)
        {
            if (string.IsNullOrEmpty(tokenHash)) return null;
            try
            {
                var authToken = await _authTokensCollection
                    .Find(Builders<AuthToken>.Filter.Eq(eq => eq.RefreshTokenHash, tokenHash)).FirstOrDefaultAsync();
                if (authToken is not null)
                {
                    return authToken;
                }
                return null;
            }
            catch (Exception)
            {
                _logger.LogWarning($"Error during get token by hash={tokenHash}");
                return null;
            }
        }
        public async Task<IReadOnlyList<AuthToken>> GetActiveByUserIdAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return new List<AuthToken>();
            try
            {
                var filter = Builders<AuthToken>.Filter.And(
                        Builders<AuthToken>.Filter.Eq(el => el.UserId, userId),
                        Builders<AuthToken>.Filter.Gt(el => el.RefreshTokenExpiresAt, DateTime.UtcNow),
                        Builders<AuthToken>.Filter.Eq(el => el.IsRevoked, false)
                    );
                IReadOnlyList<AuthToken> result = await _authTokensCollection.Find(filter).ToListAsync();
                return result;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during get active tokens for user with id={userId} at {DateTime.UtcNow}");
                return new List<AuthToken>();
            }
        }
        public async Task<AuthToken?> RevokeAndReturnByHashAsync(string tokenHash)
        {
            if (string.IsNullOrEmpty(tokenHash)) return null;
            try
            {
                DateTime current = DateTime.UtcNow;
                var filter = Builders<AuthToken>.Filter.And(
                        Builders<AuthToken>.Filter.Eq(eq => eq.RefreshTokenHash, tokenHash),
                        Builders<AuthToken>.Filter.Eq(eq => eq.IsRevoked, false),
                        Builders<AuthToken>.Filter.Gt(el => el.RefreshTokenExpiresAt, current)
                    );
                var tokenFromBase = await _authTokensCollection.FindOneAndUpdateAsync(
                        filter,
                        Builders<AuthToken>.Update.Combine(
                                Builders<AuthToken>.Update.Set(el => el.IsRevoked, true),
                                Builders<AuthToken>.Update.Set(el => el.RevokedAt, current)
                            ),
                        new FindOneAndUpdateOptions<AuthToken> { ReturnDocument = ReturnDocument.Before }
                    );
                return tokenFromBase;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during revoke token process with hash={tokenHash}");
                return null;
            }
        }
        public async Task<bool> UpdateAsync(string id, DateTime lastUsedAt)
        {
            if (string.IsNullOrEmpty(id)) return false;
            try
            {
                var result = await _authTokensCollection.UpdateOneAsync(Builders<AuthToken>.Filter.Eq(eq => eq.Id, id),
                        Builders<AuthToken>.Update.Set(el => el.LastUsedAt, lastUsedAt)
                    );
                return result.ModifiedCount > 0;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during update auth token info for token with id={id}.");
                return false;
            }
        }
        public async Task DeleteExpiredAsync(DateTime now)
        {
            var filter = Builders<AuthToken>.Filter.Lte(el => el.RefreshTokenExpiresAt, now);
            await _authTokensCollection.DeleteManyAsync(filter);
        }

        public async Task<bool> RevokeByHashAndUserIdAsync(string userId, string tokenHash)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(tokenHash))
                return false;

            try
            {
                var filter = Builders<AuthToken>.Filter.And(
                    Builders<AuthToken>.Filter.Eq(x => x.UserId, userId),
                    Builders<AuthToken>.Filter.Eq(x => x.RefreshTokenHash, tokenHash),
                    Builders<AuthToken>.Filter.Eq(x => x.IsRevoked, false),
                    Builders<AuthToken>.Filter.Gt(x => x.RefreshTokenExpiresAt, DateTime.UtcNow)
                );

                var update = Builders<AuthToken>.Update.Combine(
                    Builders<AuthToken>.Update.Set(x => x.IsRevoked, true),
                    Builders<AuthToken>.Update.Set(x => x.RevokedAt, DateTime.UtcNow)
                );

                var result = await _authTokensCollection.UpdateOneAsync(filter, update);

                return result.ModifiedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error during atomic revoke: {ex.Message}");
                return false;
            }
        }
        public async Task InitIndexesAsync()
        {
            CreateIndexModel<AuthToken>[] indexes = [
                    new CreateIndexModel<AuthToken>(
                            Builders<AuthToken>.IndexKeys.Ascending(el => el.RefreshTokenHash),
                            new CreateIndexOptions { Unique = true }
                        ),
                    new CreateIndexModel<AuthToken>(
                            Builders<AuthToken>.IndexKeys.Ascending(el => el.RefreshTokenExpiresAt),
                            new CreateIndexOptions { ExpireAfter = TimeSpan.Zero })
                ];
            await _authTokensCollection.Indexes.CreateManyAsync(indexes);
        }
    }
}
