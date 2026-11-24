namespace SyncnetPlatform.GameData;
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class GameDataTableAttribute(string? tableName = null) : Attribute
{
    public string? TableName { get; } =  tableName;
}
