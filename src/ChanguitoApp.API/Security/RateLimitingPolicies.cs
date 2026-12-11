namespace ChanguitoApp.API.Security
{
    public static class RateLimitingPolicies
    {
        public const string Auth = "auth";
    }

    public class AuthRateLimitSettings
    {
        public const string SectionName = "Security:RateLimiting:Auth";

        public int PermitLimit { get; set; } = 10;
        public int WindowSeconds { get; set; } = 60;
        public int QueueLimit { get; set; } = 0;
    }
}
