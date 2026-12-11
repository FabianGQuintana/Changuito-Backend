using ChanguitoApp.Application.Common.Options;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Import;
using ChanguitoApp.Infrastructure.Import.Sepa;
using ChanguitoApp.Infrastructure.Persistence;
using ChanguitoApp.Infrastructure.Repositories;
using ChanguitoApp.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Infrastructure
{
    /// <summary>
    /// Registro de dependencias de la capa Infrastructure.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            #region Persistencia

            services.AddDbContext<ChanguitoDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IProductCustomCategoryRepository, ProductCustomCategoryRepository>();
            services.AddScoped<IShoppingListRepository, ShoppingListRepository>();
            services.AddScoped<IShoppingListItemRepository, ShoppingListItemRepository>();
            services.AddScoped<ICustomCategoryRepository, CustomCategoryRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();
            services.AddScoped<IReviewRepository, ReviewRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IRetailRepository, RetailRepository>();
            services.AddScoped<IScheduleRepository, ScheduleRepository>();
            services.AddScoped<IAddressRepository, AddressRepository>();
            services.AddScoped<IPriceRepository, PriceRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IRetailProductRepository, RetailProductRepository>();
            services.AddScoped<IImportRunRepository, ImportRunRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

            #endregion

            #region Cargas automáticas (SEPA)

            services.AddOptions<SepaOptions>()
                .Bind(configuration.GetSection(SepaOptions.SectionName))
                .Validate(o => o.Provinces.Count > 0,
                    "Import:Sepa:Provinces debe tener al menos una provincia (Corrientes = AR-W).")
                .ValidateOnStart();

            services.AddHttpClient<SepaPriceSource>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<SepaOptions>>().Value;
                client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
                // La descarga tiene su propio límite (DownloadTimeoutMinutes)
                client.Timeout = Timeout.InfiniteTimeSpan;
            });
            services.AddScoped<IPriceSource>(sp => sp.GetRequiredService<SepaPriceSource>());

            #endregion

            #region Seguridad

            services.AddHttpContextAccessor();
            services.AddSingleton(TimeProvider.System);

            services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<IRefreshTokenGenerator, RefreshTokenGenerator>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();

            services.AddOptions<JwtSettings>()
                .Bind(configuration.GetSection(JwtSettings.SectionName))
                .Validate(s => !string.IsNullOrWhiteSpace(s.Issuer),
                    "Jwt:Issuer es obligatorio.")
                .Validate(s => !string.IsNullOrWhiteSpace(s.Audience),
                    "Jwt:Audience es obligatorio.")
                .Validate(s => !string.IsNullOrWhiteSpace(s.SecretKey) && s.SecretKey.Length >= 32,
                    "Jwt:SecretKey es obligatorio y debe tener al menos 32 caracteres.")
                .Validate(s => s.AccessTokenMinutes > 0,
                    "Jwt:AccessTokenMinutes debe ser mayor a 0.")
                .ValidateOnStart();

            services.AddOptions<PasswordHasherSettings>()
                .Bind(configuration.GetSection(PasswordHasherSettings.SectionName))
                .Validate(s => s.WorkFactor is >= 4 and <= 31,
                    "Security:PasswordHasher:WorkFactor debe estar entre 4 y 31.")
                .ValidateOnStart();

            services.AddOptions<AuthSecurityOptions>()
                .Bind(configuration.GetSection(AuthSecurityOptions.SectionName))
                .Validate(s => s.RefreshTokenDays > 0,
                    "Security:Auth:RefreshTokenDays debe ser mayor a 0.")
                .Validate(s => s.MaxFailedLoginAttempts > 0,
                    "Security:Auth:MaxFailedLoginAttempts debe ser mayor a 0.")
                .Validate(s => s.LockoutMinutes > 0,
                    "Security:Auth:LockoutMinutes debe ser mayor a 0.")
                .ValidateOnStart();

            #endregion

            return services;
        }
    }
}
