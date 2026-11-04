using System.ComponentModel.DataAnnotations.Schema;

namespace SyncnetPlatform.Databases;
public class PlayerData
{
    public int Id { get; init; }
    public Guid PlayerId { get; init; }
    public string PlayerName { get; set; } = string.Empty;
    public DateTime Created { get; init; } = DateTime.UtcNow;

    private readonly Dictionary<string, object?> _playerDataExtend = new();

    public object? this[string key]
    {
        get => _playerDataExtend.TryGetValue(key, out var value) ? value : null;
        set => _playerDataExtend[key] = value;
    }
}
