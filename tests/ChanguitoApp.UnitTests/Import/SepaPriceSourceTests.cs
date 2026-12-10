using System.IO.Compression;
using System.Text;
using ChanguitoApp.Application.DTOs.Import;
using ChanguitoApp.Infrastructure.Import.Sepa;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.UnitTests.Import
{
    /// <summary>
    /// Arma un zip SEPA chiquito en disco (zip del día con un zip por comercio adentro)
    /// y verifica el filtro por provincia. Nunca pega a internet.
    /// </summary>
    public class SepaPriceSourceTests : IDisposable
    {
        private readonly string _zipPath = Path.Combine(Path.GetTempPath(), $"sepa-test-{Guid.NewGuid():N}.zip");

        private const string SucursalesHeader =
            "id_comercio|id_bandera|id_sucursal|sucursales_nombre|sucursales_tipo|sucursales_calle|sucursales_numero|sucursales_latitud|sucursales_longitud|sucursales_observaciones|sucursales_barrio|sucursales_codigo_postal|sucursales_localidad|sucursales_provincia|sucursales_lunes_horario_atencion|sucursales_martes_horario_atencion|sucursales_miercoles_horario_atencion|sucursales_jueves_horario_atencion|sucursales_viernes_horario_atencion|sucursales_sabado_horario_atencion|sucursales_domingo_horario_atencion";

        private const string ProductosHeader =
            "id_comercio|id_bandera|id_sucursal|id_producto|productos_ean|productos_descripcion|productos_cantidad_presentacion|productos_unidad_medida_presentacion|productos_marca|productos_precio_lista|productos_precio_referencia|productos_cantidad_referencia|productos_unidad_medida_referencia";

        public SepaPriceSourceTests()
        {
            // Comercio 10: una sucursal en Corrientes (AR-W) y otra en Córdoba (AR-X)
            var comercio10 = BuildInnerZip(
                comercio: "id_comercio|id_bandera|comercio_cuit|comercio_razon_social|comercio_bandera_nombre|comercio_bandera_url|comercio_ultima_actualizacion|comercio_version_sepa\n" +
                          "10|1|30000000001|INC S.A.|Carrefour|www.carrefour.com.ar|2026-12-10|v1\n",
                sucursales: SucursalesHeader + "\n" +
                            "10|1|561|Corrientes Centro|Hipermercado|Av. 3 de Abril|1200|-27.4692|-58.8306||Centro|3400|Corrientes|AR-W|08:00 a 22:00|08:00 a 22:00|08:00 a 22:00|08:00 a 22:00|08:00 a 22:00|08:00 a 22:00|09:00 a 13:00\n" +
                            "10|1|700|Cordoba Nueva Cba|Hipermercado|Av. Colon|500|-31.41|-64.18||Centro|5000|Córdoba|AR-X|08:00 a 22:00||||||\n" +
                            "Última actualización: 2026-12-10\n",
                productos: ProductosHeader + "\n" +
                           "10|1|561|7791234000012|1|YERBA MATE PLAYADITO 500 GR|500|gr|PLAYADITO|2150.50|4301|1|kg\n" +
                           "10|1|561|INT-55|0|PAN FRANCES X KG|1|kg|SIN MARCA|1800|1800|1|kg\n" +
                           "10|1|700|7791234000012|1|YERBA MATE PLAYADITO 500 GR|500|gr|PLAYADITO|2300|4600|1|kg\n" +
                           "10|1|561|ROTA\n" +
                           "Última actualización: 2026-12-10\n");

            // Comercio 20: solo sucursales fuera de Corrientes → se saltea entero
            var comercio20 = BuildInnerZip(
                comercio: "id_comercio|id_bandera|comercio_bandera_nombre|comercio_bandera_url\n20|1|Otro|\n",
                sucursales: SucursalesHeader + "\n" +
                            "20|1|1|Rosario|Super|San Martin|1|-32.9|-60.6||||Rosario|AR-S|||||||\n",
                productos: ProductosHeader + "\n" +
                           "20|1|1|7791234000029|1|FIDEOS|500|gr|MAROLIO|900|1800|1|kg\n");

            using var file = File.Create(_zipPath);
            using var outer = new ZipArchive(file, ZipArchiveMode.Create);
            AddEntry(outer, "sepa_1_comercio-sepa-10_2026-12-10.zip", comercio10);
            AddEntry(outer, "sepa_1_comercio-sepa-20_2026-12-10.zip", comercio20);
        }

        public void Dispose()
        {
            if (File.Exists(_zipPath)) File.Delete(_zipPath);
        }

        private static SepaPriceSource CreateSource(params string[] provinces)
        {
            var options = new SepaOptions { Provinces = provinces.ToList() };
            return new SepaPriceSource(new HttpClient(), Options.Create(options), NullLogger<SepaPriceSource>.Instance);
        }

        private async Task<List<SourceBranchDto>> ReadAll(SepaPriceSource source)
        {
            var result = new List<SourceBranchDto>();
            await foreach (var b in source.ReadZipAsync(_zipPath, CancellationToken.None))
                result.Add(b);
            return result;
        }

        [Fact]
        public async Task ReadZip_FiltraSoloSucursalesDeCorrientes()
        {
            var branches = await ReadAll(CreateSource("AR-W"));

            var branch = Assert.Single(branches);
            Assert.Equal("SEPA:10-1-561", branch.Retail.ExternalId);
            Assert.Equal("Carrefour", branch.Retail.Chain);
            Assert.Equal("https://www.carrefour.com.ar", branch.Retail.Url);
            Assert.Equal("Corrientes", branch.Retail.Locality);
            Assert.Equal(-27.4692, branch.Retail.Latitude);
            Assert.Equal("08:00 a 22:00", branch.Retail.OpeningHours[DayOfWeek.Monday]);
            Assert.Equal(2, branch.Rows.Count);
        }

        [Fact]
        public async Task ReadZip_InterpretaLaMarcaDeEanYLosPrecios()
        {
            var rows = (await ReadAll(CreateSource("AR-W"))).Single().Rows;

            var yerba = rows.Single(r => r.ProductExternalId == "7791234000012");
            Assert.Equal("7791234000012", yerba.Ean);
            Assert.Equal(2150.50m, yerba.Price);
            Assert.Equal(500m, yerba.Quantity);
            Assert.Equal("gr", yerba.Unit);
            Assert.Equal("PLAYADITO", yerba.Brand);

            var pan = rows.Single(r => r.ProductExternalId == "INT-55");
            Assert.Null(pan.Ean); // productos_ean = 0: código interno
        }

        [Fact]
        public async Task ReadZip_CuentaLasFilasRotasSinCortar()
        {
            var branch = (await ReadAll(CreateSource("AR-W"))).Single();

            // "10|1|561|ROTA" y la leyenda final de productos.csv
            Assert.True(branch.SkippedRows >= 2);
        }

        [Fact]
        public async Task ReadZip_ProvinciaSinSucursales_NoDevuelveNada()
            => Assert.Empty(await ReadAll(CreateSource("AR-T")));

        [Theory]
        [InlineData("1", "7791234000012")]
        [InlineData("0", null)]
        [InlineData(null, null)]
        [InlineData("7791234000029", "7791234000029")]
        public void ResolveEan_AceptaMarcaOCodigo(string? field, string? expected)
            => Assert.Equal(expected, SepaPriceSource.ResolveEan("7791234000012", field));

        private static byte[] BuildInnerZip(string comercio, string sucursales, string productos)
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                AddEntry(zip, "comercio.csv", Encoding.UTF8.GetBytes(comercio));
                AddEntry(zip, "sucursales.csv", Encoding.UTF8.GetBytes(sucursales));
                AddEntry(zip, "productos.csv", Encoding.UTF8.GetBytes(productos));
            }
            return ms.ToArray();
        }

        private static void AddEntry(ZipArchive zip, string name, byte[] content)
        {
            var entry = zip.CreateEntry(name);
            using var s = entry.Open();
            s.Write(content);
        }
    }
}
