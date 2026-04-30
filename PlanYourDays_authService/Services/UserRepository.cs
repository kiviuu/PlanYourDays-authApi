namespace PlanYourDays_authService.Services
{
    public class UserRepository : IUserRepository
    {
        private IMongoDatabase _database;
        private readonly ILogger<UserRepository> _logger;
        private IMongoCollection<User> _users;
        public UserRepository(IMongoDatabase mongoDatabase, ILogger<UserRepository> logger)
        {
            this._database = mongoDatabase;
            this._logger = logger;
            this._users = _database.GetCollection<User>("users");
        }

        public async Task<User?> GetUserByIdAsync(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            try
            {
                var user = await _users
                    .Find(Builders<User>.Filter.Eq(eq => eq.Id, id)).FirstOrDefaultAsync();
                if (user is not null)
                {
                    return user;
                }
            }
            catch (Exception)
            {
                _logger.LogWarning($"User with id={id} not found.");
            }
            return null;
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            //if (string.IsNullOrEmpty(email)) return null;
            try
            {
                var user = await _users
                    .Find(Builders<User>.Filter.Eq(eq => eq.Email, email)).FirstOrDefaultAsync();
                if (user is not null)
                {
                    return user;
                }
                return null;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during find user by email for user with email={email}");
                return null;
            }
        }

        public async Task<bool> CreateUserAsync(User user)
        {
            // moved to EndpointFilter
            //if (user is null || string.IsNullOrEmpty(user.Username) || string.IsNullOrEmpty(user.Firstname)
            //    || string.IsNullOrEmpty(user.Lastname) || string.IsNullOrEmpty(user.Email)
            //    || string.IsNullOrEmpty(user.PasswordHash))
            //{
            //    return false;
            //}
            try
            {
                user.CreatedAt = DateTime.UtcNow;
                user.UpdatedAt = DateTime.UtcNow;

                await _users.InsertOneAsync(user);
                return !string.IsNullOrEmpty(user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return false;
            }
        }

        public async Task<User?> UpdateUserDataAsync(string id, string? username = null,
            string? firstname = null, string? lastname = null, string? email = null,
            string? passwordHash = null, IClientSessionHandle? session = null)
        {
            if (string.IsNullOrEmpty(id)) return null;
            try
            {
                var updates = new List<UpdateDefinition<User>>();
                if (!string.IsNullOrEmpty(username))
                    updates.Add(Builders<User>.Update.Set(el => el.Username, username));
                if (!string.IsNullOrEmpty(firstname))
                    updates.Add(Builders<User>.Update.Set(el => el.Firstname, firstname));
                if (!string.IsNullOrEmpty(lastname))
                    updates.Add(Builders<User>.Update.Set(el => el.Lastname, lastname));
                if (!string.IsNullOrEmpty(email))
                    updates.Add(Builders<User>.Update.Set(el => el.Email, email));
                if (!string.IsNullOrEmpty(passwordHash))
                    updates.Add(Builders<User>.Update.Set(el => el.PasswordHash, passwordHash));

                User? user = null;
                if (updates.Count != 0)
                {
                    updates.Add(Builders<User>.Update.Set(el => el.UpdatedAt, DateTime.UtcNow));

                    user = (session is null) ? await _users.FindOneAndUpdateAsync(Builders<User>.Filter.Eq(eq => eq.Id, id),
                        Builders<User>.Update.Combine(updates))
                    : await _users.FindOneAndUpdateAsync(session, Builders<User>.Filter.Eq(eq => eq.Id, id),
                        Builders<User>.Update.Combine(updates));
                }
                return user;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during user update for user with id={id}");
                return null;
            }
        }

        public async Task<bool> UpdateUserTierAsync(string id, UserTier newTier, IClientSessionHandle? session = null)
        {
            if (string.IsNullOrEmpty(id)) return false;
            try
            {
                var res = (session is null) ? await _users.UpdateOneAsync(Builders<User>.Filter.Eq(eq => eq.Id, id),
                    Builders<User>.Update.Set(el => el.Tier, newTier))
                : await _users.UpdateOneAsync(session, Builders<User>.Filter.Eq(eq => eq.Id, id),
                    Builders<User>.Update.Set(el => el.Tier, newTier));
                return res.MatchedCount > 0;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during Tier update for user with id={id}");
                return false;
            }
        }

        public async Task<bool> UpdateUserRoleAsync(string id, UserType newType, IClientSessionHandle? session = null)
        {
            if (string.IsNullOrEmpty(id)) { return false; }
            try
            {
                var res = (session is null) ? await _users.UpdateOneAsync(Builders<User>.Filter.Eq(eq => eq.Id, id),
                        Builders<User>.Update.Set(el => el.Role, newType))
                    : await _users.UpdateOneAsync(session,Builders<User>.Filter.Eq(eq => eq.Id, id),
                        Builders<User>.Update.Set(el => el.Role, newType));
                return res.MatchedCount > 0;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during Role update for user with id={id}");
                return false;
            }
        }

        public async Task<bool> DeleteUserAsync(string id, IClientSessionHandle? session = null)
        {
            if (string.IsNullOrEmpty(id)) return false;
            try
            {
                var res = (session is null) ? await _users.UpdateOneAsync(Builders<User>.Filter.Eq(eq => eq.Id, id),
                    Builders<User>.Update.Set(el => el.IsActive, false))
                    : await _users.UpdateOneAsync(session, Builders<User>.Filter.Eq(eq => eq.Id, id),
                    Builders<User>.Update.Set(el => el.IsActive, false));
                return res.MatchedCount > 0;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during user delete for user with id={id}");
                return false;
            }
        }

        public async Task<User?> InvalidPasswordAttempt(string email, DateTime loginAttempt)
        {
            try
            {
                var user = await _users.FindOneAndUpdateAsync(Builders<User>.Filter.Eq(eq => eq.Email, email),
                        Builders<User>.Update.Combine(
                                Builders<User>.Update.Inc(u => u.IncorrectPasswordCount, 1),
                                Builders<User>.Update.Set(l => l.LastLoginAttempt, loginAttempt),
                                Builders<User>.Update.Set(a => a.LockUserUntil, null)
                            )
                        ,
                        new FindOneAndUpdateOptions<User>
                        {
                            ReturnDocument = ReturnDocument.After
                        });
                return user;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during IncorrectPasswordCount update for user with email={email}");
                return null;
            }
        }
        public async Task<bool> LockUserUntil(string userId, DateTime lockUntil)
        {
            try
            {
                var result = await _users.UpdateOneAsync(Builders<User>.Filter.Eq(eq => eq.Id, userId),
                        Builders<User>.Update.Set(el => el.LockUserUntil, lockUntil));
                return result.ModifiedCount > 0;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during user lock until for user with id={userId}");
                return false;
            }
        }
        public async Task<User?> SuccessLoginAttempt(string userId, DateTime loginTime)
        {
            try
            {
                var user = await _users.FindOneAndUpdateAsync(Builders<User>.Filter.Eq(eq => eq.Id, userId),
                    Builders<User>.Update.Combine(
                            Builders<User>.Update.Set(l => l.LastLoginAttempt, loginTime),
                            Builders<User>.Update.Set(a => a.IncorrectPasswordCount, 0)
                        ),
                        new FindOneAndUpdateOptions<User>
                        {
                            ReturnDocument = ReturnDocument.After
                        });
                return user;
            }
            catch (Exception)
            {
                _logger.LogError($"Error during SuccessLoginAttempt update for user with email={userId}");
                return null;
            }
        }
        public async Task InitIndexesAsync()
        {
            CreateIndexModel<User>[] indexes = [
                    new CreateIndexModel<User>(
                            Builders<User>.IndexKeys.Ascending(el => el.Email),
                            new CreateIndexOptions { Unique = true, Name = "Uniqie_Email" }
                        ),
                    new CreateIndexModel<User>(
                            Builders<User>.IndexKeys.Ascending(el => el.Username),
                            new CreateIndexOptions { Unique = true, Name = "Uniqie_Username" }
                        )
                ];
            await _users.Indexes.CreateManyAsync( indexes );
        }
    }
}
