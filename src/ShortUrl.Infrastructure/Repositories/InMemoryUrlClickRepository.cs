namespace ShortUrl.Infrastructure.Repositories;

using System.Collections.Concurrent;
using ShortUrl.Core.Entities;
using ShortUrl.Core.Interfaces;

public sealed class InMemoryUrlClickRepository : IUrlClickRepository
{
    private readonly ConcurrentDictionary<string, ConcurrentQueue<UrlClickRecord>> store = new();
    private long counter;

    public Task AddAsync(UrlClickRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        var queue = store.GetOrAdd(record.ShortCode, _ => new ConcurrentQueue<UrlClickRecord>());
        queue.Enqueue(record);
        Interlocked.Increment(ref counter);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<UrlClickRecord>> GetByShortCodeAsync(
        string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
            return Task.FromResult<IReadOnlyList<UrlClickRecord>>(Array.Empty<UrlClickRecord>());

        if (!store.TryGetValue(shortCode, out var queue))
            return Task.FromResult<IReadOnlyList<UrlClickRecord>>(Array.Empty<UrlClickRecord>());

        return Task.FromResult<IReadOnlyList<UrlClickRecord>>(queue.ToArray());
    }
}
