namespace PlanYourDays_authService.Models.ModelCodes
{
    public static class AuthResultCodeExtension
    {
        public static string GetMessage(this AuthResultCode? code)
        {
            return code switch
            {
                AuthResultCode.Success => "Success",
                AuthResultCode.Failed => "Faild",
                AuthResultCode.AccessNotValid => "Access token is not valid",
                AuthResultCode.RefreshTimeout => "Refresh token is expired",
                AuthResultCode.RefreshRevoked => "This refresh token has already been revoked",
                AuthResultCode.InvalidCredentials => "Invalid Credentials",
                //AuthResultCode.InvalidEmail => "This email has invalid format",
                //AuthResultCode.InvalidPassword => "Incorrect password",
                AuthResultCode.UserLocked => "User is temporary locked",
                AuthResultCode.AccessDenied => "Sender has not authority for this operation",
                _ => "Unknow error"
            };
        }
    }
}
