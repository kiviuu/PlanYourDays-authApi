namespace PlanYourDays_authService.Models.ModelErrors
{
    public enum AuthResultCode
    {
        Success,
        Failed,
        AccessNotValid,
        RefreshTimeout,
        RefreshRevoked,
        InvalidCredentials,
        AccessDenied,
        //InvalidEmail,
        //InvalidPassword,
        UserLocked
    }
}
