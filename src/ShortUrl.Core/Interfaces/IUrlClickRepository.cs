using ShortUrl.Core.Entities;

namespace ShortUrl.Core.Interfaces;

public interface IUrlClickRepository
{
    Task AddAsync(UrlClickRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UrlClickRecord>> GetByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default);
}
