using PlanYourDays_authService.Models;
using PlanYourDays_authService.Models.ModelCodes;
using PlanYourDays_authService.Models.Request;

namespace PlanYourDays_authService.Services
{
    public class UserService : IUserService
    {
        private IUserRepository _userRepository;
        private IJwtService _jwtService;
        private readonly ILogger<UserService> _logger;
        private readonly JwtOptions _jwtOptions;
        private IAuthTokenRepository _authTokenRepository;
        private readonly PasswordRequairments _passwordRequairments;
        private readonly IMongoClient _mongoClient;
        public UserService(IUserRepository userRepository, ILogger<UserService> logger, IJwtService jwtService,
            JwtOptions jwtOptions, IAuthTokenRepository authTokenRepository, PasswordRequairments passwordRequairments, IMongoClient mongoClient)
        {
            _userRepository = userRepository;
            _jwtService = jwtService;
            _logger = logger;
            _jwtOptions = jwtOptions;
            _authTokenRepository = authTokenRepository;
            _passwordRequairments = passwordRequairments;
            _mongoClient = mongoClient;
        }
        public async Task<RegisterResult> Register(string username, string firstname, string lastname,
            string email, string password)
        {
            // moved to EndpointFilter
            //if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(firstname)
            //    || string.IsNullOrEmpty(lastname) || string.IsNullOrEmpty(email)
            //    || string.IsNullOrEmpty(password))
            //{
            //    return new RegisterResult() { Status = RegisterResultCode.Faild};
            //}

            //validate password requairments and email format
            //RegisterResultCode validCode = this.ValidatePassword(password);
            //if (validCode is not RegisterResultCode.Success)
            //{
            //    return new RegisterResult() { Status = validCode };
            //}
            //validCode = this.ValidateEmailFormat(email);
            //if (validCode is not RegisterResultCode.Success)
            //{
            //    return new RegisterResult() { Status = validCode };
            //}


            try
            {
                User? exsisted = await _userRepository.GetUserByEmailAsync(email);
                if (exsisted is not null) return new RegisterResult() { Status = RegisterResultCode.EmailAlreadyExists };
                User newUser = new User
                {
                    Username = username,
                    Email = email,
                    Firstname = firstname,
                    Lastname = lastname,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    Tier = 0,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                var res = await _userRepository.CreateUserAsync(newUser);
                if (res is true)
                {
                    return new RegisterResult() { User = newUser, Status = RegisterResultCode.Success};
                }
                return new RegisterResult() { Status = RegisterResultCode.Faild };
            }
            catch (Exception)
            {
                _logger.LogError($"Error during new user creation.");
                return new RegisterResult() { Status = RegisterResultCode.Faild };
            }
        }
        public async Task<AuthResult> Login(string email, string password, DeviceInfo? deviceInfo)
        {
            //moved to EndpointFilter
            //if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password)) return new AuthResult() { Status = AuthResultCode.Failed };
            //RegisterResultCode validationCode = this.ValidateEmailFormat(email);
            //if (validationCode is not RegisterResultCode.Success) return new AuthResult() { Status = AuthResultCode.InvalidEmail };
            try
            {
                User? user = await _userRepository.GetUserByEmailAsync(email);
                if (user is not null)
                {
                    DateTime now = DateTime.UtcNow;
                    if (user.LockUserUntil is not null && user.LockUserUntil.Value > now)
                    {
                        return new AuthResult() { Status = AuthResultCode.UserLocked, LockedUntil = user.LockUserUntil };
                    }
                    if (BCrypt.Net.BCrypt.Verify(password, user.PasswordHash) is false)
                    {
                        user = await _userRepository.InvalidPasswordAttempt(email, now);
                        if (user is not null && user.IncorrectPasswordCount >= _passwordRequairments.MaxLoginAttempts)
                        {
                            DateTime lockUntil = now.AddMinutes(_passwordRequairments.LockTimeInMinutes);
                            var lockResult = await _userRepository.LockUserUntil(user.Id, lockUntil);
                            if (!lockResult)
                                return new AuthResult { Status = AuthResultCode.Failed };
                            return new AuthResult() { Status = AuthResultCode.UserLocked, LockedUntil = lockUntil };
                        }

                        return new AuthResult() { Status = AuthResultCode.InvalidCredentials };
                    }

                    user = await _userRepository.SuccessLoginAttempt(user.Id, now);
                    if (user is null)
                        return new AuthResult { Status = AuthResultCode.Failed };
                    List<Claim> extra = new() { new Claim(ClaimTypes.NameIdentifier, user.Id), new Claim(ClaimTypes.Role, user.Role.ToString()) };
                    AuthResult? result = _jwtService.GenerateTokens(user.Id, extra);
                    if (result is not null)
                    {
                        AuthToken token = new()
                        {
                            Device = (deviceInfo is null) ? new() : deviceInfo,
                            IsRevoked = false,
                            IssuedAt = now,
                            LastUsedAt = null,
                            RefreshTokenExpiresAt = now.AddMinutes(_jwtOptions.RefreshLiveInMinutes),
                            RevokedAt = null,
                            RotatedFromTokenId = null,
                            UserId = user.Id,
                            RefreshTokenHash = JwtTokenHelper.HashTokenSHA256(result.RefreshToken)
                        };
                        await _authTokenRepository.CreateAsync(token);
                        return result;
                    }
                }
                return new AuthResult() { Status=AuthResultCode.InvalidCredentials};
            }
            catch (Exception ex)
            {
                _logger.LogError($"Login failed: {ex.Message}");
                return new AuthResult() { Status = AuthResultCode.Failed}; ;
            }
        }
        public async Task<AuthResult> RenewAccess(string refreshToken)
        {
            // moved to EndpointFilter
            //if (string.IsNullOrEmpty(refreshToken)) return new AuthResult() { Status = AuthResultCode.Failed }; ;
            try
            {
                AuthToken? exsistingRefreshToken = await _authTokenRepository.GetByRefreshTokenHashAsync(JwtTokenHelper.HashTokenSHA256(refreshToken));
                if (exsistingRefreshToken is null || exsistingRefreshToken.RefreshTokenExpiresAt <= DateTime.UtcNow)
                    return new AuthResult() { Status = AuthResultCode.RefreshTimeout };

                if (exsistingRefreshToken.IsRevoked)
                {
                    _logger.LogWarning($"Reused refresh token detected for user with id={exsistingRefreshToken.UserId}!");
                    await _authTokenRepository.RevokeAllByUserIdAsync(exsistingRefreshToken.UserId);
                    return new AuthResult() { Status = AuthResultCode.RefreshRevoked };
                }

                AuthToken? authToken = await _authTokenRepository.RevokeAndReturnByHashAsync(exsistingRefreshToken.RefreshTokenHash);
                if (authToken is null)
                {
                    return new AuthResult() { Status = AuthResultCode.Failed };
                }
                var user = await _userRepository.GetUserByIdAsync(authToken.UserId);
                if (user is null) return new AuthResult() { Status = AuthResultCode.Failed };
                List<Claim> extra = new() { new Claim(ClaimTypes.NameIdentifier, exsistingRefreshToken.UserId), new Claim(ClaimTypes.Role, user.Role.ToString()) };
                AuthResult? newResult = _jwtService.GenerateTokens(exsistingRefreshToken.UserId, extra);
                if (newResult is null) return new AuthResult() { Status = AuthResultCode.Failed }; 

                AuthToken newAuthToken = new()
                {
                    Device = exsistingRefreshToken.Device,
                    UserId = exsistingRefreshToken.UserId,
                    IsRevoked = false,
                    IssuedAt = DateTime.UtcNow,
                    LastUsedAt = null,
                    RefreshTokenExpiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.RefreshLiveInMinutes),
                    RevokedAt = null,
                    RotatedFromTokenId = exsistingRefreshToken.Id,
                    RefreshTokenHash = JwtTokenHelper.HashTokenSHA256(newResult.RefreshToken)
                };
                await _authTokenRepository.CreateAsync(newAuthToken);

                return newResult;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Renew access token failed: {ex.Message}");
                return new AuthResult() { Status = AuthResultCode.Failed }; ;
            }
        }
        public async Task Logout(string userId, string refreshToken)
        {
            //moved to EndpointFilter
            //if (string.IsNullOrEmpty(refreshToken)) return;
            try
            {
                string hash = JwtTokenHelper.HashTokenSHA256(refreshToken);
                AuthToken? token = await _authTokenRepository.GetByRefreshTokenHashAsync(hash);
                if (token is not null && userId == token.UserId)
                {
                    await _authTokenRepository.RevokeByHashAndUserIdAsync(userId, hash);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Logout failed: {ex.Message}");
            }
        }


        // TODO
        // userId -> the entity that requested Update
        public async Task<AuthResult> UpdateUserDataAsync(string senderId, UpdateModel updateModel)
        {
            try
            {
                var senderUser = await _userRepository.GetUserByIdAsync(senderId);
                // action only for Admin/Moderator
                if (senderUser is null || (senderId != updateModel.TargetId && senderUser.Role is not (UserType.Admin or UserType.Moderator)))
                {
                    return new AuthResult { Status = AuthResultCode.AccessDenied };
                }

                if (senderUser.Role is not UserType.Admin)
                {
                    updateModel.UserType = null;
                    updateModel.IsActive = null;
                    updateModel.Tier = null;
                }

                using var session = await _mongoClient.StartSessionAsync();
                session.StartTransaction();
                try
                {
                    if (updateModel.Tier is not null)
                    {
                        // TODO: endpoint filter for TargetId
                        await _userRepository.UpdateUserTierAsync(updateModel.TargetId, updateModel.Tier.Value, session);
                    }
                    if (updateModel.IsActive is not null)
                    {
                        await _userRepository.DeleteUserAsync(updateModel.TargetId, session);
                    }
                    if(updateModel.UserType  is not null)
                    {
                        await _userRepository.UpdateUserRoleAsync(updateModel.TargetId, updateModel.UserType.Value, session);
                    }
                    await _userRepository.UpdateUserDataAsync(updateModel.TargetId, updateModel.Username, updateModel.Firstname, updateModel.Lastname, updateModel.Email, session: session);
                    await session.CommitTransactionAsync();
                    return new AuthResult { Status = AuthResultCode.Success };
                }
                catch
                {
                    await session.AbortTransactionAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Update action failed: {ex.Message}");
                return new AuthResult() { Status = AuthResultCode.Failed }; ;
            }
        }

        public async Task<AuthResult> UpdateUserTierAsync(string senderId, string targetId, UserTier userTier)
        {
            try
            {
                var senderUser = await _userRepository.GetUserByIdAsync(senderId);
                if (senderUser is null || (senderUser.Role is not (UserType.Admin or UserType.Moderator)) )
                {
                    return new AuthResult { Status = AuthResultCode.AccessDenied };
                }
                var targetUser = await _userRepository.GetUserByIdAsync(targetId);
                if (targetUser is null)
                {
                    return new AuthResult { Status = AuthResultCode.Failed };
                }
                if (senderUser.Role is UserType.Moderator && targetUser.Role is not UserType.Normal)
                {
                    return new AuthResult { Status = AuthResultCode.AccessDenied };
                }
                var updated = await _userRepository.UpdateUserTierAsync(targetId, userTier);
                if (!updated)
                    return new AuthResult { Status = AuthResultCode.Failed };
                return new AuthResult() { Status = AuthResultCode.Success };
            }
            catch (Exception ex)
            {
                _logger.LogError($"Update tier action failed: {ex.Message}");
                return new AuthResult() { Status = AuthResultCode.Failed };
            }
        }

        public async Task<AuthResult> UpdateUserRoleAsync(string senderId, string targetId, UserType userRole)
        {
            try
            {
                var senderUser = await _userRepository.GetUserByIdAsync(senderId);
                if (senderUser is null || (senderUser.Role is not UserType.Admin ))
                {
                    return new AuthResult { Status = AuthResultCode.AccessDenied };
                }
                var targetUser = await _userRepository.GetUserByIdAsync(targetId);
                if (targetUser is null)
                {
                    return new AuthResult { Status = AuthResultCode.Failed };
                }

                if (targetUser.Role is UserType.Admin)
                {
                    return new AuthResult { Status = AuthResultCode.AccessDenied };
                }
                await _userRepository.UpdateUserRoleAsync(targetId, userRole);
                return new AuthResult { Status = AuthResultCode.Success };
            }
            catch (Exception ex)
            {
                _logger.LogError($"Update role action failed: {ex.Message}");
                return new AuthResult() { Status = AuthResultCode.Failed };
            }
        }

        //private RegisterResultCode ValidatePassword(string password)
        //{
        //    RegisterResultCode registerResultCode = RegisterResultCode.Success;
        //    if (password.Length < _passwordRequairments.MinLength)
        //    {
        //        registerResultCode = RegisterResultCode.PasswordTooShort;
        //    }
        //    else if (_passwordRequairments.UpperCase && !password.Any(char.IsUpper))
        //    {
        //        registerResultCode = RegisterResultCode.PasswordNoUpperCase;
        //    }
        //    else if (_passwordRequairments.LowerCase && !password.Any(char.IsLower))
        //    {
        //        registerResultCode = RegisterResultCode.PasswordNoLowerCase;
        //    }
        //    else if (_passwordRequairments.Special && !password.Any(c => !char.IsLetterOrDigit(c)))
        //    {
        //        registerResultCode = RegisterResultCode.PasswordNoSpecial;
        //    }
        //    else if (_passwordRequairments.Digit && !password.Any(char.IsDigit))
        //    {
        //        registerResultCode = RegisterResultCode.PasswordNoDigit;
        //    }
        //    return registerResultCode;
        //}
        //private RegisterResultCode ValidateEmailFormat(string email)
        //{
        //    return new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)
        //        ? RegisterResultCode.Success : RegisterResultCode.InvalidEmailFormat;
        //}
    }
}
