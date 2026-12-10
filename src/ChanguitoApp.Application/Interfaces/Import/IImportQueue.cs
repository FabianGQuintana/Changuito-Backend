namespace ChanguitoApp.Application.Interfaces.Import
{
    /// <summary>Carga pedida a mano. Force = correrla aunque la fuente no haya cambiado.</summary>
    public record ImportRequest(string Source, bool Force);

    /// <summary>
    /// Cola de cargas pedidas a mano. El endpoint encola y responde 202; el worker las ejecuta.
    /// </summary>
    public interface IImportQueue
    {
        /// <summary>Encola una carga. Devuelve false si ya hay una pendiente para esa fuente.</summary>
        bool TryEnqueue(ImportRequest request);

        /// <summary>Espera la próxima carga pedida.</summary>
        ValueTask<ImportRequest> DequeueAsync(CancellationToken ct);
    }
}
