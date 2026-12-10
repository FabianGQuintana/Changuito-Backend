namespace ChanguitoApp.Application.Interfaces.Import
{
    /// <summary>
    /// Cola de cargas pedidas a mano. El endpoint encola y responde 202; el worker las ejecuta.
    /// </summary>
    public interface IImportQueue
    {
        /// <summary>Encola una carga. Devuelve false si ya hay una pendiente para esa fuente.</summary>
        bool TryEnqueue(string sourceName);

        /// <summary>Espera la próxima carga pedida.</summary>
        ValueTask<string> DequeueAsync(CancellationToken ct);
    }
}
