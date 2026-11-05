using SyncnetPlatform.Databases;

namespace SyncnetPlatform.Repositories;
public static class PlayerModelMetadataCache
{
    private static IReadOnlyList<string>? _indexerPropertyNames;
    private static readonly Lock Lock = new();

    public static IReadOnlyList<string> GetIndexerPropertyNames(SyncnetDbContext dbContext)
    {
        if (_indexerPropertyNames != null) return _indexerPropertyNames;
        lock(Lock)
        {
            if(_indexerPropertyNames == null)
            {
                var entityType = dbContext.Model.FindEntityType(typeof(PlayerData));
                _indexerPropertyNames = entityType?.GetProperties()
                    .Where(p => p.IsIndexerProperty())
                    .Select(p => p.Name)
                    .ToList() ?? [];
            }
        }
        return _indexerPropertyNames;
    }
}
