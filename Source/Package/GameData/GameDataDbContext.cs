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
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        PropertyInfo[] props = typeof(TContext).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (PropertyInfo prop in props)
        {
            Type propType = prop.PropertyType;
            if (!propType.IsGenericType || propType.GetGenericTypeDefinition() != typeof(IGameDataStore<,>))
            {
                continue;
            }

            Type entityType = propType.GetGenericArguments()[1];
            GameDataTableAttribute? attr = entityType.GetCustomAttribute<GameDataTableAttribute>();
            if (attr is null) continue;
            EntityTypeBuilder entityBuilder = modelBuilder.Entity(entityType);
            if (!string.IsNullOrWhiteSpace(attr.TableName))
            {
                entityBuilder.ToTable(attr.TableName, attr.Schema);
            }
        }
    }
}
