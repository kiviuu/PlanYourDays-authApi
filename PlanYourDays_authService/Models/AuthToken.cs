namespace PlanYourDays_authService.Models
{
    public class AuthToken
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = null!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = null!;

        public string RefreshTokenHash { get; set; } = null!;
        public DateTime RefreshTokenExpiresAt { get; set; } = DateTime.UtcNow;
        public DateTime IssuedAt {  get; set; } = DateTime.UtcNow;
        public DateTime? RevokedAt {  get; set; } 
        public bool IsRevoked { get; set; } = false;
        public DateTime? LastUsedAt { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string? RotatedFromTokenId { get; set; }
        public DeviceInfo Device { get; set; } = new();
    }
}
