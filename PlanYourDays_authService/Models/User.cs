namespace PlanYourDays_authService.Models
{
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Firstname { get; set; } = string.Empty;
        public string Lastname { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash {  get; set; } = string.Empty;
        public UserTier Tier { get; set; } = UserTier.Free;
        public bool IsActive { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastLoginAttempt { get; set; } = DateTime.MinValue;
        public int IncorrectPasswordCount { get; set; } = 0;
        public DateTime? LockUserUntil { get; set; } = null;

        public UserType Role { get; set; } = UserType.Normal;

        [BsonExtraElements]
        public BsonDocument ExtraFields { get; set; } = new BsonDocument();
    }
}
