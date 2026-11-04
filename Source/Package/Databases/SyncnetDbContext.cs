using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql.EntityFrameworkCore.PostgreSQL;

namespace SyncnetPlatform.Databases;

public class SyncnetDbContext(
    DbContextOptions options, 
    IPlayerDataExtendDefinition? playerDataExtendDefinition = null
    ) : DbContext(options)
{
    public DbSet<PlayerData> Players { get; set; }
    public DbSet<PlayerExternalIdentities> ExternalIdentities { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        OnModelCreating_Player(modelBuilder);
        OnModelCreating_ExternalIdentities(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    private void OnModelCreating_Player(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerData>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).ValueGeneratedOnAdd();

            e.HasIndex(p => p.PlayerId).IsUnique();
            if(playerDataExtendDefinition is not null)
            {
                IReadOnlyList<(Type, string, object)> customData = playerDataExtendDefinition.GetExtendDataDefinitions();
                foreach( (Type dataType, string name, object defaultValue) in customData)
                {
                    e.IndexerProperty(dataType, name).HasDefaultValue(defaultValue);
                }
            }
        });
    }

    private static void OnModelCreating_ExternalIdentities(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerExternalIdentities>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).ValueGeneratedOnAdd();

            e.Property(p => p.IdProvider).HasConversion<string>().HasMaxLength(64);

            e.Property(p => p.IdExternal).IsRequired().HasMaxLength(256);
            e.Property(p => p.Created).HasDefaultValueSql("now() AT TIME ZONE 'utc'");
            
            e.HasIndex(p => new {p.IdProvider, p.IdExternal }).IsUnique();
        });
    }
}