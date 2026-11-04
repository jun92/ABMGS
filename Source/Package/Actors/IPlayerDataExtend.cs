namespace SyncnetPlatform.Actors
{
    public interface IPlayerDataExtend
    {
        void Initialize(IReadOnlyDictionary<string, object?> state);
        byte[] Serialize(IReadOnlyDictionary<string, object?> playerState);
        Dictionary<string, object?> ToDictionary(byte[] data);
        Dictionary<string, object?> ToDictionary();
    }
}