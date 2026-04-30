using System.IdentityModel.Tokens.Jwt;

namespace PlanYourDays_authService.Services
{
    public class JwtService : IJwtService
    {
        private JwtOptions _jwtOptions;
        private SymmetricSecurityKey _key;
        private SigningCredentials _signingCredentials;
        private JwtSecurityTokenHandler _jwtSecurityTokenHandler = new();
        public JwtService(JwtOptions jwtOptions)
        {
            this._jwtOptions = jwtOptions;
            this._key = new SymmetricSecurityKey(Convert.FromBase64String(_jwtOptions.SecretKey));
            this._signingCredentials = new SigningCredentials(this._key, SecurityAlgorithms.HmacSha256);
        }

        public AuthResult? GenerateTokens(string userId, IEnumerable<Claim> extra)
        {
            string refresh = JwtTokenHelper.GenerateRandomToken(64);

            DateTime current = DateTime.UtcNow;

            string? access = GenerateAccessToken(userId, extra, current);
            if (access is null) return null;

            AuthResult result = new()
            {
                AccessToken = access,
                AccessTokenExpiresAt = current.AddMinutes(_jwtOptions.AccessLiveInMinutes),
                RefreshToken = refresh,
                UserId = userId,
                Status = AuthResultCode.Success,
            };
            return result;

        }
        private string? GenerateAccessToken(string userId, IEnumerable<Claim> extra, DateTime current)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Iss, _jwtOptions.Issuer),
                new Claim(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(current).ToString(), ClaimValueTypes.Date),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            };
            if (extra is not null) claims.AddRange(extra);

            var token = new JwtSecurityToken(
                    issuer: _jwtOptions.Issuer,
                    audience: _jwtOptions.Audience,
                    claims: claims,
                    expires: current.AddMinutes(_jwtOptions.AccessLiveInMinutes),
                    notBefore: current,
                    signingCredentials: this._signingCredentials
                    );
            return this._jwtSecurityTokenHandler.WriteToken(token);
        }
        public ClaimsPrincipal? ValidateAccessToken(string accessToken)
        {
            if (string.IsNullOrEmpty(accessToken)) return null;
            TokenValidationParameters tokenValidationParameters = new()
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _jwtOptions.Issuer,
                ValidAudience = _jwtOptions.Audience,
                IssuerSigningKey = _key,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(_jwtOptions.ClockSkewInSeconds)
            };

            try
            {
                var principal = _jwtSecurityTokenHandler.ValidateToken(accessToken, tokenValidationParameters,
                    out SecurityToken validatedToken);
                return principal;
            }
            catch (Exception)
            {
                return null;
            }

        }
    }
}
