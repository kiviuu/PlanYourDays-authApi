using System.Security.Cryptography;
namespace PlanYourDays_authService.Models.ModelHelpers
{
    public class JwtTokenHelper
    {
        public static string GenerateRandomToken(int length)
        {
            byte[] bytes = new byte[length];
            RandomNumberGenerator.Fill(bytes);
            return Base64UrlEncoder.Encode(bytes);
        }
        public static string HashTokenSHA256(string token)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = Convert.FromBase64String(token);
                var hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
    }
}
