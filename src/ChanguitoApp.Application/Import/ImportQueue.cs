using System.Collections.Concurrent;
using System.Threading.Channels;
using ChanguitoApp.Application.Interfaces.Import;

namespace ChanguitoApp.Application.Import
{
    /// <summary>Cola en memoria (singleton). Evita encolar dos veces la misma fuente.</summary>
    public class ImportQueue : IImportQueue
    {
        private readonly Channel<ImportRequest> _channel = Channel.CreateUnbounded<ImportRequest>();
        private readonly ConcurrentDictionary<string, byte> _pending = new(StringComparer.OrdinalIgnoreCase);

        public bool TryEnqueue(ImportRequest request)
        {
            if (!_pending.TryAdd(request.Source, 0)) return false;
            return _channel.Writer.TryWrite(request);
        }

        public async ValueTask<ImportRequest> DequeueAsync(CancellationToken ct)
        {
            var request = await _channel.Reader.ReadAsync(ct);
            _pending.TryRemove(request.Source, out _);
            return request;
        }
    }
}
