using System.Reflection;
using ChanguitoApp.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ChanguitoApp.UnitTests.Controllers
{
    /// <summary>
    /// Reglas de acceso del MVP: consultar comercios, productos, precios, el mapa y comparar
    /// una lista armada en el momento es libre. Guardar y comparar listas propias pide sesión.
    /// Escribir el catálogo y las importaciones son solo Admin.
    /// </summary>
    public class PublicAccessTests
    {
        public static TheoryData<Type, string> PublicActions => new()
        {
            { typeof(RetailsController), nameof(RetailsController.GetAll) },
            { typeof(RetailsController), nameof(RetailsController.GetById) },
            { typeof(RetailsController), nameof(RetailsController.GetMap) },
            { typeof(ProductsController), nameof(ProductsController.GetAll) },
            { typeof(ProductsController), nameof(ProductsController.GetById) },
            { typeof(PricesController), nameof(PricesController.GetAll) },
            { typeof(PricesController), nameof(PricesController.GetById) },
            { typeof(CategoriesController), nameof(CategoriesController.GetAll) },
            { typeof(CategoriesController), nameof(CategoriesController.GetById) },
            { typeof(AddressesController), nameof(AddressesController.GetAll) },
            { typeof(AddressesController), nameof(AddressesController.GetById) },
            { typeof(SchedulesController), nameof(SchedulesController.GetAll) },
            { typeof(SchedulesController), nameof(SchedulesController.GetById) },
            { typeof(ComparisonsController), nameof(ComparisonsController.Compare) },
        };

        public static TheoryData<Type, string> AuthenticatedActions => new()
        {
            { typeof(ComparisonsController), nameof(ComparisonsController.CompareShoppingList) },
            { typeof(ShoppingListsController), nameof(ShoppingListsController.GetAll) },
            { typeof(ShoppingListsController), nameof(ShoppingListsController.Create) },
        };

        public static TheoryData<Type, string> AdminActions => new()
        {
            { typeof(RetailsController), nameof(RetailsController.Create) },
            { typeof(ProductsController), nameof(ProductsController.Create) },
            { typeof(ProductsController), nameof(ProductsController.BulkCategorize) },
            { typeof(ProductsController), nameof(ProductsController.AutoCategorize) },
            { typeof(PricesController), nameof(PricesController.Create) },
            { typeof(ImportsController), nameof(ImportsController.Run) },
            { typeof(ImportsController), nameof(ImportsController.GetRuns) },
            { typeof(ImportsController), nameof(ImportsController.GetUnmatched) },
            { typeof(ImportsController), nameof(ImportsController.Link) },
        };

        [Theory]
        [MemberData(nameof(PublicActions))]
        public void Accion_DeConsulta_EsLibreSinSesion(Type controller, string action)
            => Assert.NotNull(Method(controller, action).GetCustomAttribute<AllowAnonymousAttribute>());

        [Theory]
        [MemberData(nameof(AuthenticatedActions))]
        public void Accion_DeListasPropias_PideSesion(Type controller, string action)
        {
            Assert.Null(Method(controller, action).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.True(RequiresAuthorization(controller, action));
        }

        [Theory]
        [MemberData(nameof(AdminActions))]
        public void Accion_DeEscrituraOImportacion_EsSoloAdmin(Type controller, string action)
        {
            var method = Method(controller, action);
            Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());

            var policies = method.GetCustomAttributes<AuthorizeAttribute>()
                .Concat(controller.GetCustomAttributes<AuthorizeAttribute>())
                .Select(a => a.Policy);
            Assert.Contains("Admin", policies);
        }

        private static MethodInfo Method(Type controller, string action)
            => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Single(m => m.Name == action && m.GetCustomAttributes().Any(a => a is IRouteTemplateProvider));

        private static bool RequiresAuthorization(Type controller, string action)
            => Method(controller, action).GetCustomAttributes<AuthorizeAttribute>().Any()
               || controller.GetCustomAttributes<AuthorizeAttribute>().Any();
    }
}
