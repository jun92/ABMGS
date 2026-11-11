using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SyncnetPlatform.Databases;
using System;
using System.Collections.Generic;
using System.Text;

namespace SyncnetPlatform.Extensions;

public static class IHostExtension
{
    public static IHost SyncnetDbMigrate(this IHost host)
    {
        using IServiceScope scope = host.Services.CreateScope();
        SyncnetDbContext db = scope.ServiceProvider.GetRequiredService<SyncnetDbContext>();
        db.Database.Migrate();
        return host;
    }
}
