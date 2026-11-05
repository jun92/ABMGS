using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using SyncnetPlatform.Authentication.SyncnetAuthProvider;
using SyncnetPlatform.Databases;

namespace SyncnetPlatform.Repositories;
public class RdbExternalIdentityRepository(
    ILogger<RdbExternalIdentityRepository> logger,
    IDbContextFactory<SyncnetDbContext> dbContextFactory)
    : IExternalIdentityRepository
{
    private readonly ILogger<RdbExternalIdentityRepository> _logger = logger;

    public async Task<Guid> GetOrCreate(IdProviderType idProviderType, string idExternal)
    {
        await using SyncnetDbContext dbContext = await dbContextFactory.CreateDbContextAsync();
        PlayerExternalIdentities? entity = await dbContext.ExternalIdentities
            .SingleOrDefaultAsync(p => 
                p.IdProvider == idProviderType &&
                p.IdExternal == idExternal);
        if (entity == null)
        {
            try
            {
                entity = new PlayerExternalIdentities
                {
                    Id = 0,
                    IdProvider = idProviderType,
                    IdExternal = idExternal,
                    SyncnetId = Guid.NewGuid(),
                    Created = DateTime.UtcNow
                };
                await dbContext.ExternalIdentities.AddAsync(entity);
                await dbContext.SaveChangesAsync();
            }
            catch(DbUpdateException ex) when (ex.InnerException is PostgresException pg)
            {
                if(pg.SqlState == PostgresErrorCodes.UniqueViolation)
                {
                    // Reload the entity.
                    entity = await dbContext.ExternalIdentities
                        .SingleAsync(p => 
                            p.IdProvider == idProviderType &&
                            p.IdExternal == idExternal);

                    return entity.SyncnetId;
                }
                else
                {
                    throw;
                }
            }
        }
        return entity.SyncnetId;
    }

    public async Task Remove(IdProviderType idProviderType, string idExternal)
    {
        await using SyncnetDbContext dbContext = await dbContextFactory.CreateDbContextAsync();

        _ = await dbContext.ExternalIdentities
            .Where(w =>
                w.IdProvider == idProviderType &&
                w.IdExternal == idExternal)
            .ExecuteDeleteAsync();
    }
}
