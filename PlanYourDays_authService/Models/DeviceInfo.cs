namespace PlanYourDays_authService.Models
{
    public class DeviceInfo
    {
        public string? UserAgent { get; set; }
        public string? IpAddress { get; set; }
        public override bool Equals(object? obj)
        {
            if (obj is DeviceInfo other)
            {
                return (UserAgent == other.UserAgent && IpAddress == other.IpAddress);
            }
            return false;
        }
        public override int GetHashCode()
        {
            return HashCode.Combine(UserAgent, IpAddress);
        }
    }
}
