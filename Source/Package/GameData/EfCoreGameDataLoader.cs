using Microsoft.EntityFrameworkCore;
using SyncnetPlatform.GameData.Interfaces;

namespace SyncnetPlatform.GameData;
public sealed class EfCoreGameDataLoader<TDbContext, TEntity>(
    IDbContextFactory<TDbContext> dbContextFactory)
    : IGameDataLoader<TEntity>
    where TDbContext : DbContext
    where TEntity : class, IGameData<TEntity>
{
    public async Task<IEnumerable<TEntity>> FetchAllAsync(CancellationToken cancellationToken = default)
    {
        await using TDbContext dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return 
            await dbContext
                .Set<TEntity>()
                .AsNoTracking()
                .ToListAsync(cancellationToken);
    }
}
