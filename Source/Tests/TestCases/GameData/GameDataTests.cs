using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using SyncnetPlatform.GameData;
using SyncnetPlatform.GameData.Interfaces;

namespace SyncnetPlatform.Tests.TestCases.GameData;

public sealed class GameDataTests
{
    [GameDataTable("items", "game_data")]
    private sealed record TestItemData(long Id, string Name) : IGameData<long>
    {
        public const string SchemaFingerprint = "fp-const-v1";
    }

    [GameDataTable(schema: "custom_schema")]
    private sealed record SchemaOnlyData(long Id, string Value) : IGameData<long>
    {
        public static readonly string SchemaFingerprint = "fp-readonly-v2";
    }

    [GameDataTable("items", "other_schema")]
    private sealed record DuplicateTableData(long Id) : IGameData<long>;

    private sealed class TestGameDataContext : GameDataContext
    {
        public IGameDataStore<long, TestItemData> Items { get; set; } = null!;
        public IGameDataStore<long, SchemaOnlyData> SchemaOnly { get; set; } = null!;
    }

    private sealed class DuplicateTableContext : GameDataContext
    {
        public IGameDataStore<long, TestItemData> ItemsA { get; set; } = null!;
        public IGameDataStore<long, DuplicateTableData> ItemsB { get; set; } = null!;
    }

    private sealed class ReadOnlyPropertyContext : GameDataContext
    {
        public IGameDataStore<long, TestItemData> Items { get; } = null!;
    }

    private sealed class InMemoryLoader<TEntity>(Func<IEnumerable<TEntity>> provider) : IGameDataLoader<TEntity>
        where TEntity : class
    {
        public int CallCount { get; private set; }

        public Task<IEnumerable<TEntity>> FetchAllAsync(CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(provider());
        }
    }

    [Fact]
    public void GameDataOptions_Validate_ValidDefaults_DoesNotThrow()
    {
        GameDataOptions options = new();
        options.Validate();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GameDataOptions_Validate_InvalidSchemaOrSyncTable_Throws(string invalid)
    {
        GameDataOptions opt1 = new() { SchemaName = invalid };
        Assert.ThrowsAny<ArgumentException>(() => opt1.Validate());

        GameDataOptions opt2 = new() { SyncStateTableName = invalid };
        Assert.ThrowsAny<ArgumentException>(() => opt2.Validate());
    }

    [Fact]
    public void GameDataOptions_Validate_InvalidConcurrencyOrHotReload_Throws()
    {
        GameDataOptions badConcurrency = new() { MaxLoadConcurrency = 0 };
        Assert.Throws<ArgumentOutOfRangeException>(() => badConcurrency.Validate());

        GameDataOptions badPoll = new();
        badPoll.HotReload.Enabled = true;
        badPoll.HotReload.FallbackPollingInterval = TimeSpan.Zero;
        Assert.Throws<ArgumentOutOfRangeException>(() => badPoll.Validate());

        GameDataOptions badReconnect = new();
        badReconnect.HotReload.Enabled = true;
        badReconnect.HotReload.ReconnectDelay = TimeSpan.FromSeconds(-1);
        Assert.Throws<ArgumentOutOfRangeException>(() => badReconnect.Validate());

        GameDataOptions badJitter = new();
        badJitter.HotReload.Enabled = true;
        badJitter.HotReload.MaxReloadJitterMs = -5;
        Assert.Throws<ArgumentOutOfRangeException>(() => badJitter.Validate());
    }

    [Theory]
    [InlineData("game_data", "game_data")]
    [InlineData(" Game-Data! ", "game_data_")]
    [InlineData("123table", "_123table")]
    public void SanitizeIdentifier_ValidInputs_ReturnsSanitized(string raw, string expected)
    {
        Assert.Equal(expected, GameDataSyncStateTracker.SanitizeIdentifier(raw));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SanitizeIdentifier_EmptyOrWhitespace_Throws(string raw)
    {
        Assert.ThrowsAny<ArgumentException>(() => GameDataSyncStateTracker.SanitizeIdentifier(raw));
    }

    [Fact]
    public void SyncStateTracker_SetTryGetRemove_WorksCaseInsensitively()
    {
        GameDataSyncStateTracker tracker = new(new GameDataOptions(), NullLogger<GameDataSyncStateTracker>.Instance);
        TableSyncState state = new(1, "fp", "hash");

        tracker.SetLoadedState("Items", state);
        Assert.True(tracker.TryGetLoadedState("items", out TableSyncState loaded));
        Assert.Equal(state, loaded);

        tracker.RemoveLoadedState("ITEMS");
        Assert.False(tracker.TryGetLoadedState("items", out _));
    }

    [Fact]
    public async Task GameDataStore_LoadGetTryGetAndMissingKeyMessage()
    {
        List<TestItemData> data = [new(1, "Sword"), new(2, "Shield")];
        InMemoryLoader<TestItemData> loader = new(() => data);
        GameDataStore<long, TestItemData> store = new(loader, "items", "game_data", "fp-const-v1");

        await store.LoadAsync();

        Assert.Equal("Sword", store.Get(1).Name);
        Assert.True(store.TryGet(2, out TestItemData shield));
        Assert.Equal("Shield", shield.Name);
        Assert.Equal(2, store.GetAll().Count);

        KeyNotFoundException ex = Assert.Throws<KeyNotFoundException>(() => store.Get(999));
        Assert.Contains(nameof(TestItemData), ex.Message);
        Assert.Contains("999", ex.Message);

        data = [new(1, "Upgraded Sword")];
        await store.LoadAsync();
        Assert.Equal("Upgraded Sword", store.Get(1).Name);
        Assert.False(store.TryGet(2, out _));
    }

    [Fact]
    public async Task GameDataContext_InitializeAndReload_SupportsConstAndStaticReadonlyFingerprints()
    {
        InMemoryLoader<TestItemData> itemLoader = new(() => [new(10, "Potion")]);
        InMemoryLoader<SchemaOnlyData> schemaLoader = new(() => [new(20, "Val")]);

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<IGameDataLoader<TestItemData>>(itemLoader);
        services.AddSingleton<IGameDataLoader<SchemaOnlyData>>(schemaLoader);
        services.AddGameData<TestGameDataContext>(opt => opt.UseNpgsql("Host=localhost;Database=test;Username=u;Password=p"));

        await using ServiceProvider sp = services.BuildServiceProvider();
        TestGameDataContext ctx = sp.GetRequiredService<TestGameDataContext>();

        Assert.Equal(2, ctx.GameDataLoadables.Count);
        Assert.Equal("fp-const-v1", ctx.LoadablesByTableName["items"].ExpectedSchemaFingerprint);
        Assert.Equal("fp-readonly-v2", ctx.LoadablesByTableName[nameof(SchemaOnlyData)].ExpectedSchemaFingerprint);

        await ctx.ReloadAllAsync();
        Assert.Equal("Potion", ctx.Items.Get(10).Name);
        Assert.Equal("Val", ctx.SchemaOnly.Get(20).Value);

        await ctx.ReloadTableAsync("items");
        Assert.Equal(2, itemLoader.CallCount);
        Assert.Equal(1, schemaLoader.CallCount);

        await ctx.ReloadTablesAsync(["items", "ITEMS", nameof(SchemaOnlyData)]);
        Assert.Equal(3, itemLoader.CallCount);
        Assert.Equal(2, schemaLoader.CallCount);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => ctx.ReloadTableAsync("nonexistent"));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => ctx.ReloadTablesAsync(["items", "nonexistent"]));
    }

    [Fact]
    public void GameDataContext_DuplicateTableName_Throws()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<IGameDataLoader<TestItemData>>(new InMemoryLoader<TestItemData>(() => []));
        services.AddSingleton<IGameDataLoader<DuplicateTableData>>(new InMemoryLoader<DuplicateTableData>(() => []));
        services.AddGameData<DuplicateTableContext>(opt => opt.UseNpgsql("Host=localhost;Database=test;Username=u;Password=p"));

        using ServiceProvider sp = services.BuildServiceProvider();
        Assert.Throws<InvalidOperationException>(() => sp.GetRequiredService<DuplicateTableContext>());
    }

    [Fact]
    public void GameDataContext_ReadOnlyProperty_Throws()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<IGameDataLoader<TestItemData>>(new InMemoryLoader<TestItemData>(() => []));
        services.AddGameData<ReadOnlyPropertyContext>(opt => opt.UseNpgsql("Host=localhost;Database=test;Username=u;Password=p"));

        using ServiceProvider sp = services.BuildServiceProvider();
        Assert.Throws<InvalidOperationException>(() => sp.GetRequiredService<ReadOnlyPropertyContext>());
    }

    [Fact]
    public void GameDataDbContext_OnModelCreating_PreservesSchemaWhenTableNameOmitted()
    {
        DbContextOptions<GameDataDbContext<TestGameDataContext>> options =
            new DbContextOptionsBuilder<GameDataDbContext<TestGameDataContext>>()
                .UseNpgsql("Host=localhost;Database=test;Username=u;Password=p")
                .Options;

        using GameDataDbContext<TestGameDataContext> dbContext = new(options);

        var itemsEntity = dbContext.Model.FindEntityType(typeof(TestItemData));
        Assert.NotNull(itemsEntity);
        Assert.Equal("items", itemsEntity.GetTableName());
        Assert.Equal("game_data", itemsEntity.GetSchema());

        var schemaOnlyEntity = dbContext.Model.FindEntityType(typeof(SchemaOnlyData));
        Assert.NotNull(schemaOnlyEntity);
        Assert.Equal(nameof(SchemaOnlyData), schemaOnlyEntity.GetTableName());
        Assert.Equal("custom_schema", schemaOnlyEntity.GetSchema());
    }

    [Fact]
    public void AddGameData_RegistersHostedServicesConditionally()
    {
        ServiceCollection disabledServices = new();
        disabledServices.AddLogging();
        disabledServices.AddGameData<TestGameDataContext>(
            opt => opt.UseNpgsql("Host=localhost;Database=test;Username=u;Password=p"),
            opt =>
            {
                opt.LoadOnStartup = false;
                opt.HotReload.Enabled = false;
            });

        using (ServiceProvider sp = disabledServices.BuildServiceProvider())
        {
            Assert.Empty(sp.GetServices<IHostedService>());
        }

        ServiceCollection enabledServices = new();
        enabledServices.AddLogging();
        enabledServices.AddGameData<TestGameDataContext>(
            opt => opt.UseNpgsql("Host=localhost;Database=test;Username=u;Password=p"),
            opt =>
            {
                opt.LoadOnStartup = true;
                opt.HotReload.Enabled = true;
            });

        using (ServiceProvider sp = enabledServices.BuildServiceProvider())
        {
            IHostedService[] hostedServices = sp.GetServices<IHostedService>().ToArray();
            Assert.Contains(hostedServices, s => s is GameDataDbContextInitializer);
            Assert.Contains(hostedServices, s => s is PostgresGameDataHotReloadService);
        }
    }
}
