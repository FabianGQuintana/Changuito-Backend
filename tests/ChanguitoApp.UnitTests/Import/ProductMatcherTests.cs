using ChanguitoApp.Application.Import;

namespace ChanguitoApp.UnitTests.Import
{
    public class ProductMatcherTests
    {
        private const string Ean = "7791234000012";
        private static readonly Guid ByEanId = Guid.NewGuid();
        private static readonly Guid ByTextId = Guid.NewGuid();

        private static ProductMatcher CreateMatcher() => new(
            new Dictionary<string, Guid> { [Ean] = ByEanId },
            new[] { new ProductMatchCandidate(ByTextId, "Pan Casero", "Panadería Don José", "kg") });

        [Fact]
        public void Match_RetailProductYaAsociado_UsaEseProducto()
        {
            var known = Guid.NewGuid();
            var result = CreateMatcher().Match(known, Ean, "Lo que sea", null, "kg");

            Assert.Equal(known, result.ProductId);
            Assert.Equal(MatchKind.KnownRetailProduct, result.Kind);
        }

        [Fact]
        public void Match_PorEan()
        {
            var result = CreateMatcher().Match(null, Ean, "Otro Nombre", "Otra Marca", "unidad");

            Assert.Equal(ByEanId, result.ProductId);
            Assert.Equal(MatchKind.Ean, result.Kind);
        }

        [Fact]
        public void Match_SinEan_PorNombreMarcaYUnidadNormalizados()
        {
            var result = CreateMatcher().Match(null, null, "PAN  CASERO", "panaderia don jose", "KG");

            Assert.Equal(ByTextId, result.ProductId);
            Assert.Equal(MatchKind.Text, result.Kind);
        }

        [Fact]
        public void Match_ConEanDesconocido_NoBuscaPorTexto()
        {
            var result = CreateMatcher().Match(null, "7791234000029", "Pan Casero", "Panadería Don José", "kg");

            Assert.Equal(MatchResult.NoMatch, result);
        }

        [Fact]
        public void Match_SinEanYSinCoincidencia_NoAsocia()
            => Assert.Null(CreateMatcher().Match(null, null, "Pan Lactal", "Fargo", "kg").ProductId);

        [Fact]
        public void Register_ProductoNuevo_LoEncuentranLasFilasSiguientes()
        {
            var matcher = CreateMatcher();
            var id = Guid.NewGuid();
            matcher.Register(id, "7791234000029", "Fideos", "Marolio", "kg");

            Assert.Equal(id, matcher.Match(null, "7791234000029", "Fideos", "Marolio", "kg").ProductId);
        }
    }
}
