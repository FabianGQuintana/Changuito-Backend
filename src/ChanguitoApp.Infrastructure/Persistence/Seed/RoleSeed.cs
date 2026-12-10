namespace ChanguitoApp.Infrastructure.Persistence.Seed
{
    /// <summary>
    /// Ids fijos de los roles de sistema para poder sembrarlos con HasData
    /// de forma determinista en las migraciones.
    /// </summary>
    public static class RoleSeed
    {
        public static readonly Guid AdminId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        public static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        public static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    }
}
