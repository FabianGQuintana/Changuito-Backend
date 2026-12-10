namespace ChanguitoApp.Application.Import
{
    /// <summary>Datos mínimos de un Product para el matching por texto (productos sin EAN).</summary>
    public record ProductMatchCandidate(Guid Id, string Name, string Brand, string UnitOfMeasurement);
}
