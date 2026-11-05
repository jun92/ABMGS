using SyncnetPlatform.Authentication.SyncnetAuthProvider;
using System.ComponentModel.DataAnnotations.Schema;

namespace SyncnetPlatform.Databases;
public class PlayerExternalIdentities
{
    public int Id { get; set; }
    public IdProviderType IdProvider { get; set; }
    public string IdExternal { get; set; } = String.Empty;
    public Guid SyncnetId { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;

}
