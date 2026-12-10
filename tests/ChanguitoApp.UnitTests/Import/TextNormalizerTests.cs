using ChanguitoApp.Application.Import;

namespace ChanguitoApp.UnitTests.Import
{
    public class TextNormalizerTests
    {
        [Fact]
        public void ForDisplay_PasaATitleCaseYColapsaEspacios()
            => Assert.Equal("Yerba Mate Playadito", TextNormalizer.ForDisplay("  YERBA   MATE PLAYADITO ", 100));

        [Fact]
        public void ForDisplay_RecortaAlLargoMaximo()
            => Assert.Equal("Yerba", TextNormalizer.ForDisplay("YERBA MATE", 5));

        [Fact]
        public void ForComparison_QuitaTildesYMayusculas()
            => Assert.Equal("cafe azucar", TextNormalizer.ForComparison(" Café  AZÚCAR "));
    }
}
