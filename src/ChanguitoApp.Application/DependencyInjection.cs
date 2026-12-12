using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces.Import;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.Category;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ChanguitoApp.Application
{
    /// <summary>
    /// Registro de dependencias de la capa Application.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddValidatorsFromAssemblyContaining<CreateCategoryDtoValidator>();

            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<ICustomCategoryService, CustomCategoryService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IProductAutoCategorizer, ProductAutoCategorizer>();
            services.AddScoped<IProductCustomCategoryService, ProductCustomCategoryService>();
            services.AddScoped<IPriceService, PriceService>();
            services.AddScoped<IRetailService, RetailService>();
            services.AddScoped<IAddressService, AddressService>();
            services.AddScoped<IScheduleService, ScheduleService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<IShoppingListService, ShoppingListService>();
            services.AddScoped<IShoppingListItemService, ShoppingListItemService>();
            services.AddScoped<IReportService, ReportService>();

            // Cargas automáticas de productos y precios
            services.AddScoped<IImportService, ImportService>();
            services.AddScoped<IComparisonService, ComparisonService>();
            services.AddSingleton<IImportQueue, ImportQueue>();

            return services;
        }
    }
}
