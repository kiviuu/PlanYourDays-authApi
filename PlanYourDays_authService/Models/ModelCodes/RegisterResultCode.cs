namespace PlanYourDays_authService.Models.ModelCodes
{
    public enum RegisterResultCode
    {
        Success,
        Faild,
        PasswordNoSpecial,
        PasswordNoLowerCase,
        PasswordNoUpperCase,
        PasswordNoDigit,
        PasswordTooShort,
        InvalidEmailFormat,
        EmailAlreadyExists
    }
}
