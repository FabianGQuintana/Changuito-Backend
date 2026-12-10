using System.Collections.Concurrent;
using System.Threading.Channels;
using ChanguitoApp.Application.Interfaces.Import;

namespace ChanguitoApp.Application.Import
{
    /// <summary>Cola en memoria (singleton). Evita encolar dos veces la misma fuente.</summary>
    public class ImportQueue : IImportQueue
    {
        private readonly Channel<string> _channel = Channel.CreateUnbounded<string>();
        private readonly ConcurrentDictionary<string, byte> _pending = new(StringComparer.OrdinalIgnoreCase);

        public bool TryEnqueue(string sourceName)
        {
            if (!_pending.TryAdd(sourceName, 0)) return false;
            return _channel.Writer.TryWrite(sourceName);
        }

        public async ValueTask<string> DequeueAsync(CancellationToken ct)
        {
            var source = await _channel.Reader.ReadAsync(ct);
            _pending.TryRemove(source, out _);
            return source;
        }
    }
}
