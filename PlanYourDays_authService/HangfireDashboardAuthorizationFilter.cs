using Hangfire.Annotations;
using Hangfire.Dashboard;

namespace PlanYourDays_authService
{
    public class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize([NotNull] DashboardContext context)
        {
            // there could be for example Admin role check
            return true;
        }
    }
}
