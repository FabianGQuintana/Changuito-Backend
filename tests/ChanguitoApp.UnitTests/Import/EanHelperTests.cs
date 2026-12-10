using ChanguitoApp.Application.Import;

namespace ChanguitoApp.UnitTests.Import
{
    public class EanHelperTests
    {
        [Theory]
        [InlineData("7791234000012", "7791234000012")]
        [InlineData(" 7791234000012 ", "7791234000012")]
        [InlineData("779-1234-000012", "7791234000012")]
        [InlineData("00007791234000012", "7791234000012")] // GTIN-14 / rellenado con ceros
        [InlineData("036000291452", "0036000291452")]     // UPC-A (12) → 13
        [InlineData("73513537", "73513537")]              // EAN-8
        public void Normalize_CodigoValido_DevuelveEanNormalizado(string raw, string expected)
            => Assert.Equal(expected, EanHelper.Normalize(raw));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("7791234000013")]   // dígito verificador incorrecto
        [InlineData("12345")]           // largo inválido
        [InlineData("ABC1234000012")]   // no numérico
        [InlineData("0000000000000")]
        public void Normalize_CodigoInvalido_DevuelveNull(string? raw)
            => Assert.Null(EanHelper.Normalize(raw));
    }
}
