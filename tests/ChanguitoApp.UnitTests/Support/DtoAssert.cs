using System.Collections;

namespace ChanguitoApp.UnitTests.Support
{
    /// <summary>
    /// Compara DTOs propiedad por propiedad (los DTOs no sobreescriben Equals,
    /// así que el Equals por referencia no sirve para los tests de paridad).
    /// </summary>
    internal static class DtoAssert
    {
        public static void Equal(object? expected, object? actual)
        {
            if (expected is null || actual is null)
            {
                Assert.True(expected is null && actual is null,
                    $"Se esperaba null pero se obtuvo '{actual}'.");
                return;
            }

            // Tipos simples (string, Guid, DateTime, enums, decimal, etc.)
            if (expected is string || expected.GetType().IsValueType)
            {
                Assert.Equal(expected, actual);
                return;
            }

            // Colecciones (List<T>, etc.)
            if (expected is IEnumerable expectedSequence && actual is IEnumerable actualSequence)
            {
                var expectedItems = expectedSequence.Cast<object?>().ToList();
                var actualItems = actualSequence.Cast<object?>().ToList();

                Assert.Equal(expectedItems.Count, actualItems.Count);
                for (var i = 0; i < expectedItems.Count; i++)
                {
                    Equal(expectedItems[i], actualItems[i]);
                }

                return;
            }

            // Objetos anidados: comparación recursiva por propiedades públicas.
            Assert.Equal(expected.GetType(), actual.GetType());
            foreach (var property in expected.GetType().GetProperties())
            {
                Equal(property.GetValue(expected), property.GetValue(actual));
            }
        }
    }
}
