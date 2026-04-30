namespace PlanYourDays_authService.Models
{
    public record PasswordRequairments(bool LowerCase, bool UpperCase, bool Digit, bool Special,
        int MinLength, int MaxLoginAttempts, int LockTimeInMinutes)
    {
    };
}
