using ChanguitoApp.API.Workers;
using ChanguitoApp.Application.Services;

namespace ChanguitoApp.UnitTests.Import
{
    public class OpeningHoursTests
    {
        [Fact]
        public void ParseOpeningHours_RangoSimple()
        {
            var result = ImportService.ParseOpeningHours("08:00 a 22:00");

            var (open, close) = Assert.Single(result);
            Assert.Equal(new TimeOnly(8, 0), open);
            Assert.Equal(new TimeOnly(22, 0), close);
        }

        [Fact]
        public void ParseOpeningHours_HorarioCortado()
        {
            var result = ImportService.ParseOpeningHours("8:30 - 13:00 y 17:00 a 21:30");

            Assert.Equal(2, result.Count);
            Assert.Equal(new TimeOnly(17, 0), result[1].Opening);
            Assert.Equal(new TimeOnly(21, 30), result[1].Closing);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Cerrado")]
        public void ParseOpeningHours_SinHorario_DevuelveVacio(string? text)
            => Assert.Empty(ImportService.ParseOpeningHours(text));

        [Fact]
        public void ParseOpeningHours_24Horas_CierraA2359()
            => Assert.Equal(new TimeOnly(23, 59), ImportService.ParseOpeningHours("00:00 a 24:00")[0].Closing);

        [Fact]
        public void TimeUntilNext_AntesDeLaHora_EsperaHastaHoy()
            => Assert.Equal(TimeSpan.FromHours(2),
                ImportWorker.TimeUntilNext(new TimeOnly(7, 0), new DateTime(2026, 12, 10, 5, 0, 0, DateTimeKind.Utc)));

        [Fact]
        public void TimeUntilNext_DespuesDeLaHora_EsperaHastaManiana()
            => Assert.Equal(TimeSpan.FromHours(23),
                ImportWorker.TimeUntilNext(new TimeOnly(7, 0), new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc)));
    }
}
