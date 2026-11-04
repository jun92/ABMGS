namespace SyncnetPlatform.Databases;
public interface IPlayerDataExtendDefinition
{
    IReadOnlyList<(Type, string, object)> GetExtendDataDefinitions(); 
}
