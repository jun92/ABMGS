using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SyncnetPlatform.GameData.Interfaces;
using System.Reflection;

namespace SyncnetPlatform.GameData;
internal sealed class GameDataDbContext<TContext>(
    DbContextOptions<GameDataDbContext<TContext>> options
) : DbContext(options) 
    where TContext : GameDataContext
{
    // AppGameDataContext.cs에 있는 프로퍼티를 검색해서  DbContext의 엔티티로 등록한다.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Where AppGameDataContext.cs(from user's gen) is a kind of TContext.
        // TContext(예: AppGameDataContext)에 선언된 모든 public 인스턴스 프로퍼티 조회
        PropertyInfo[] props = typeof(TContext).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (PropertyInfo prop in props)
        {
            Type propType = prop.PropertyType;
            // IGameDataStore<TKey, TEntity> 형태의 프로퍼티만 필터링
            if (!propType.IsGenericType || propType.GetGenericTypeDefinition() != typeof(IGameDataStore<,>))
            {
                continue;
            }
            
            // 두 번째 제네릭 인자인 TEntity(예: RpgItemsData) 추출
            Type entityType = propType.GetGenericArguments()[1];
            GameDataTableAttribute? attr = entityType.GetCustomAttribute<GameDataTableAttribute>();
            if (attr is null) continue;
            
            // EF Core에 엔티티 등록 및 [GameDataTable("rpg_items", "game_data")] 테이블 매핑
            EntityTypeBuilder entityBuilder = modelBuilder.Entity(entityType);
            if (!string.IsNullOrWhiteSpace(attr.TableName))
            {
                entityBuilder.ToTable(attr.TableName, attr.Schema);
            }
        }
    }
}
