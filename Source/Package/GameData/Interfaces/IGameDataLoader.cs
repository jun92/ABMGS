namespace SyncnetPlatform.GameData.Interfaces;
public interface IGameDataLoader<TEntity> where TEntity : class
{
    Task<IEnumerable<TEntity>> FetchAllAsync(CancellationToken cancellationToken = default);

}
