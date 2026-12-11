using ChanguitoApp.Application.Import;

namespace ChanguitoApp.UnitTests.Import
{
    public class UnitNormalizerTests
    {
        [Theory]
        [InlineData(500, "gr", "kg", 0.5)]
        [InlineData(500, "GRM", "kg", 0.5)]
        [InlineData(1, "kg", "kg", 1)]
        [InlineData(2250, "cc", "l", 2.25)]
        [InlineData(900, "ml", "l", 0.9)]
        [InlineData(1.5, "lt", "l", 1.5)]
        [InlineData(6, "un", "unidad", 6)]
        public void Normalize_ConCantidadYUnidad_ConvierteAUnidadDeChanguito(
            decimal quantity, string unit, string expectedUnit, decimal expectedQuantity)
        {
            var result = UnitNormalizer.Normalize(quantity, unit);

            Assert.Equal(expectedUnit, result.Unit);
            Assert.Equal(expectedQuantity, result.Quantity);
        }

        [Theory]
        [InlineData("Yerba Playadito 500 g", "kg", 0.5)]
        [InlineData("Gaseosa Cola 2,25 Lt", "l", 2.25)]
        [InlineData("Leche Entera 1L", "l", 1)]
        [InlineData("Arroz Largo Fino 1 Kg", "kg", 1)]
        public void Normalize_SinCantidad_LaSacaDelNombre(string name, string expectedUnit, decimal expectedQuantity)
        {
            var result = UnitNormalizer.Normalize(null, null, name);

            Assert.Equal(expectedUnit, result.Unit);
            Assert.Equal(expectedQuantity, result.Quantity);
        }

        [Fact]
        public void Normalize_SinDatos_DevuelveUnaUnidad()
        {
            var result = UnitNormalizer.Normalize(null, null, "Esponja multiuso");

            Assert.Equal("unidad", result.Unit);
            Assert.Equal(1m, result.Quantity);
        }

        [Fact]
        public void QuantityText_UsaPuntoDecimalSinCerosDeMas()
            => Assert.Equal("0.5", UnitNormalizer.Normalize(500, "gr").QuantityText);

        [Theory]
        [InlineData("1234.50", 1234.50)]
        [InlineData("1234,50", 1234.50)]
        [InlineData("$ 99.9", 99.9)]
        public void TryParseDecimal_AceptaPuntoOComa(string text, decimal expected)
        {
            Assert.True(UnitNormalizer.TryParseDecimal(text, out var value));
            Assert.Equal(expected, value);
        }
    }
}
