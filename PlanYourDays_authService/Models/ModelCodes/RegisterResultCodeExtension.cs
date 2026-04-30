namespace PlanYourDays_authService.Models.ModelCodes
{
    public static class RegisterResultCodeExtension
    {
        public static string GetMessage(this RegisterResultCode? code)
        {
            return code switch
            {
                RegisterResultCode.Success => "Success",
                RegisterResultCode.Faild => "Failed",
                RegisterResultCode.PasswordNoSpecial => "Password does not contain special character",
                RegisterResultCode.PasswordNoUpperCase => "Password does not contain uppercase character",
                RegisterResultCode.PasswordNoLowerCase => "Password does not contain lowercase character",
                RegisterResultCode.PasswordTooShort => "Password is too short",
                RegisterResultCode.PasswordNoDigit => "Password does not contain digit",
                RegisterResultCode.EmailAlreadyExists => "This email already has been taken",
                RegisterResultCode.InvalidEmailFormat => "Invalid email format",
                _ => "Unknown error"
            };
        }
    }
}
