namespace ShortUrl.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using ShortUrl.Core.Entities;
using ShortUrl.Core.Interfaces;
using ShortUrl.Infrastructure.Data;

public sealed class EfUrlClickRepository : IUrlClickRepository
{
    private readonly ShortUrlDbContext context;

    public EfUrlClickRepository(ShortUrlDbContext context)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task AddAsync(UrlClickRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        await context.UrlClickRecords.AddAsync(record, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UrlClickRecord>> GetByShortCodeAsync(
        string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
            return Array.Empty<UrlClickRecord>();

        return await context.UrlClickRecords
            .Where(r => r.ShortCode == shortCode)
            .OrderByDescending(r => r.ClickedAt)
            .ToListAsync(cancellationToken);
    }
}
