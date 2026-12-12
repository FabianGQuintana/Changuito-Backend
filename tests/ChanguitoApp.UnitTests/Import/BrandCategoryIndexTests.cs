using ChanguitoApp.Application.Import;

namespace ChanguitoApp.UnitTests.Import
{
    public class BrandCategoryIndexTests
    {
        private static BrandCategoryIndex Create(int minProducts = 4, double minShare = 0.8) => new(new BrandInferenceOptions
        {
            MinProducts = minProducts,
            MinShare = minShare
        });

        [Fact]
        public void Suggest_MarcaConCategoriaDominante_LaDevuelve()
        {
            var sut = Create();
            sut.Add("Listerine", "Perfumería e Higiene", 7);
            sut.Add("Listerine", "Limpieza", 1);

            Assert.Equal("Perfumería e Higiene", sut.Suggest("LISTERINE"));
        }

        [Fact]
        public void Suggest_PocosProductos_NoSugiere()
        {
            var sut = Create(minProducts: 4);
            sut.Add("Valente", "Panificados y Galletitas", 3);

            Assert.Null(sut.Suggest("Valente"));
        }

        [Fact]
        public void Suggest_MarcaRepartidaEntreCategorias_NoSugiere()
        {
            var sut = Create(minShare: 0.8);
            sut.Add("Disney", "Indumentaria", 6);
            sut.Add("Disney", "Libreria y Jugueteria", 4);

            Assert.Null(sut.Suggest("Disney"));
        }

        [Fact]
        public void Add_IgnoraTildesYMayusculasEnMarcaYCategoria()
        {
            var sut = Create();
            sut.Add("La Serenísima", "Lácteos", 2);
            sut.Add("la serenisima", "LACTEOS", 2);

            Assert.Equal("Lácteos", sut.Suggest("La Serenisima"));
        }

        [Theory]
        [InlineData("Sin marca")]
        [InlineData("Carrefour")]
        [InlineData("Genérico")]
        public void MarcasGenericas_NuncaSugieren(string brand)
        {
            var sut = Create();
            sut.Add(brand, "Almacén", 50);

            Assert.Null(sut.Suggest(brand));
        }

        [Fact]
        public void Deshabilitado_NoSugiere()
        {
            var sut = new BrandCategoryIndex(new BrandInferenceOptions { Enabled = false });
            sut.Add("Listerine", "Perfumería e Higiene", 10);

            Assert.False(sut.Enabled);
            Assert.Null(sut.Suggest("Listerine"));
        }
    }
}
