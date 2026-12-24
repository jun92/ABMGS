namespace SyncnetPlatform.GameData.Interfaces;
public interface IGameDataStore<in TKey, TEntity> 
    where TKey : notnull 
    where TEntity : IGameData<TKey>
{
    TEntity Get(TKey id);
    bool TryGet(TKey id, out TEntity entity);
    IReadOnlyCollection<TEntity> GetAll();
}
