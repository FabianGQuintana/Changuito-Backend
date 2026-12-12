using ChanguitoApp.Application.Import;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;

namespace ChanguitoApp.UnitTests.Import
{
    public class ProductCategoryClassifierTests
    {
        private static readonly ProductCategoryClassifier Sut = new(new[]
        {
            new CategoryRuleOption
            {
                CategoryName = "Lácteos",
                Keywords = { "leche*", "yogur*", "dulce de leche" },
                Brands = { "La Serenísima" }
            },
            new CategoryRuleOption
            {
                CategoryName = "Panificados y Galletitas",
                Keywords = { "galletit*", "pan rallado" },
                Brands = { "Bagley" }
            },
            new CategoryRuleOption
            {
                CategoryName = "Almacén",
                Keywords = { "arroz", "sal" },
                Brands = { "Arcor" }
            }
        });

        [Theory]
        [InlineData("LECHE ENTERA 1 LT", "Lácteos")]
        [InlineData("Leches Descremadas", "Lácteos")]
        [InlineData("YOGUR BEBIBLE FRUTILLA", "Lácteos")]
        [InlineData("Galletitas Dulces 300 g", "Panificados y Galletitas")]
        [InlineData("Arroz Largo Fino", "Almacén")]
        public void Classify_PorPalabraClaveEnElNombre(string name, string expected)
            => Assert.Equal(expected, Sut.Classify(name, "Sin marca"));

        [Fact]
        public void Classify_IgnoraTildesYMayusculas()
            => Assert.Equal("Almacén", Sut.Classify("SAL FINA ÉXTRA", null));

        [Fact]
        public void Classify_PalabraCompleta_NoCoincideDentroDeOtraPalabra()
            // "sal" no debe coincidir con "salsa" ni "salame"
            => Assert.Null(Sut.Classify("Salsa Golf", "Sin marca"));

        [Fact]
        public void Classify_ElNombreTienePrioridadSobreLaMarca()
            // Arcor es una marca de Almacén en las reglas, pero el nombre indica galletitas
            => Assert.Equal("Panificados y Galletitas", Sut.Classify("Galletitas de Agua", "Arcor"));

        [Fact]
        public void Classify_SinPalabraClave_UsaLaMarcaExacta()
            => Assert.Equal("Lácteos", Sut.Classify("Postre de Vainilla", "LA SERENISIMA"));

        [Fact]
        public void Classify_LaMarcaDebeSerExacta()
            => Assert.Null(Sut.Classify("Postre de Vainilla", "Serenísima Premium"));

        [Fact]
        public void Classify_PrimeraReglaGana()
            // "dulce de leche" y "galletit*" coinciden: gana la regla que aparece antes
            => Assert.Equal("Lácteos", Sut.Classify("Galletitas Rellenas con Dulce de Leche", null));

        [Fact]
        public void Classify_SinCoincidencias_DevuelveNull()
            => Assert.Null(Sut.Classify("Producto Raro", "Marca Desconocida"));

        [Fact]
        public void SinReglas_NoClasificaNada()
        {
            var sut = new ProductCategoryClassifier(null);

            Assert.False(sut.HasRules);
            Assert.Null(sut.Classify("Leche Entera", "La Serenísima"));
        }

        [Fact]
        public void IgnoraReglasSinCategoriaOSinCriterios()
        {
            var sut = new ProductCategoryClassifier(new[]
            {
                new CategoryRuleOption { CategoryName = "  ", Keywords = { "leche" } },
                new CategoryRuleOption { CategoryName = "Vacía", Keywords = { " ", "*" } }
            });

            Assert.False(sut.HasRules);
        }

        [Theory]
        [InlineData("Leche Entera Sachet 1 L", "La Serenisima", "Lácteos")]
        [InlineData("Dulce de Leche Clasico 400 Gr", "Sancor", "Lácteos")]
        [InlineData("Galletitas de Chocolate Rellenas", "Bagley", "Panificados y Galletitas")]
        [InlineData("Galletitas Dulce De Leche X273gr", "Okebon", "Panificados y Galletitas")]
        [InlineData("Pan De Molde Semillas", "Fargo", "Panificados y Galletitas")]
        [InlineData("Papas Fritas Clasicas 145 Gr", "Lays", "Golosinas y Snacks")]
        [InlineData("Chocolate Con Leche Cofler Block", "Cofler", "Golosinas y Snacks")]
        [InlineData("Tomate Triturado 520 Gr", "Arcor", "Almacén")]
        [InlineData("Ravioles Con Jamon Y Mozzarella", "El Sol", "Almacén")]
        [InlineData("Arvejas Congeladas 300 Gr", "Mccain", "Congelados y Helados")]
        [InlineData("Jabon Liquido para Ropa 3 L", "Ala", "Limpieza")]
        [InlineData("Yerba Mate Suave 1 Kg", "Playadito", "Infusiones y Desayuno")]
        [InlineData("Alimento para Perros Adultos 3 Kg", "Dog Chow", "Mascotas")]
        [InlineData("Snack Perros Carrefour Carne Asada 400 Gr", "Carrefour", "Mascotas")]
        [InlineData("Cerveza Rubia Lata 473 Ml", "Quilmes", "Bebidas con Alcohol")]
        [InlineData("Gaseosa Naranja Reg Carrefour Pet X 2.25 Lt", "Carrefour", "Bebidas sin Alcohol")]
        [InlineData("Shampoo Hidratacion 400 Ml", "Sedal", "Perfumería e Higiene")]
        [InlineData("Toalla Femenina Nocturna C Alas X 8 Uni", "Carrefour", "Perfumería e Higiene")]
        [InlineData("Panales Talle G x 30", "Pampers", "Bebés")]
        [InlineData("Hg Rem Mc Est Mesa B", "Hg", "Indumentaria")]
        [InlineData("Hav Ojo Top H 4344", "Havaianas", "Indumentaria")]
        [InlineData("Vaso Durax Cobra Pack X 6", "Durax", "Hogar y Bazar")]
        [InlineData("Vela Organic Spa Pistacho Frutos Rojos", "Sin Marca", "Hogar y Bazar")]
        [InlineData("Vent Pie 20 Liliana", "Liliana", "Electro y Tecnologia")]
        [InlineData("Cubre Volante 38Cm Negro", "Sin Marca", "Ferreteria y Automotor")]
        [InlineData("Peluche Stitch 30 Cm", "Disney", "Libreria y Jugueteria")]
        [InlineData("Bluey Super Stickers", "Prh", "Libreria y Jugueteria")]
        public void ReglasDeCategoryRulesJson_ClasificanProductosTipicosDeSepa(string name, string brand, string expected)
            => Assert.Equal(expected, ConfiguredClassifier.Value.Classify(name, brand));

        [Theory]
        [InlineData("Papas Tubo Sabor Crema Y Cebolla", "Limpieza")] // "cebo" no debe coincidir con "cebolla"
        [InlineData("Aceite De Oliva Extra Virgen Pet 500Ml", "Mascotas")] // "Pet" es el envase
        [InlineData("Fideos Tallarin Org Espinaca", "Hogar y Bazar")] // "Org" es orgánico, no organizador
        public void ReglasDeCategoryRulesJson_NoConfundenAbreviaturasNiEnvases(string name, string notExpected)
            => Assert.NotEqual(notExpected, ConfiguredClassifier.Value.Classify(name, "Sin marca"));

        private static readonly Lazy<ProductCategoryClassifier> ConfiguredClassifier = new(() =>
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile(FindCategoryRulesJson(), optional: false)
                .Build();

            var options = configuration.GetSection(ImportOptions.SectionName).Get<ImportOptions>()!;
            Assert.NotEmpty(options.CategoryRules);
            return new ProductCategoryClassifier(options.CategoryRules);
        });

        // Busca hacia arriba desde la salida del build y, si se compiló fuera del repo, desde este archivo fuente
        private static string FindCategoryRulesJson([CallerFilePath] string sourceFile = "")
        {
            foreach (var start in new[] { AppContext.BaseDirectory, Path.GetDirectoryName(sourceFile) })
            {
                for (var dir = string.IsNullOrEmpty(start) ? null : new DirectoryInfo(start); dir is not null; dir = dir.Parent)
                {
                    var candidate = Path.Combine(dir.FullName, "src", "ChanguitoApp.API", "categoryrules.json");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }

            throw new FileNotFoundException("No se encontró src/ChanguitoApp.API/categoryrules.json");
        }
    }
}
