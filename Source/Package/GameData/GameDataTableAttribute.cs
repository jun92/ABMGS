namespace SyncnetPlatform.GameData;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class GameDataTableAttribute(string? tableName = null, string? schema = null) : Attribute
{
    public string? TableName { get; } = tableName;
    public string? Schema { get; } = schema;

    internal string ResolveTableName(Type entityType) =>
        string.IsNullOrWhiteSpace(TableName) ? entityType.Name : TableName;
}
