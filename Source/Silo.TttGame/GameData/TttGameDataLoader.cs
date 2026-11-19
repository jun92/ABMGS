using SyncnetPlatform.GameData;
using CsvHelper;
using System.Diagnostics.CodeAnalysis;
using GameDataRowType = System.Collections.Generic.IReadOnlyDictionary<string, object?>;

namespace Silo.TttGame.GameData;

[CsvRecord]
public partial record LevelUpData(int Level, int Low, int High);

public class TttGameDataLoader() : IGameDataLoader
{
    public Task LoadAsync(string patch)
    {

        using CsvReader levelUpCsv = CsvReader.FromFile("./levelup.csv");
        List<LevelUpData> levelUpTable = [.. levelUpCsv.GetRecords<LevelUpData>()];

        foreach (LevelUpData item in levelUpTable)
        { 
            Console.WriteLine($"Level:{item.Level}, Exp: {item.Low} ~ {item.High}" );
        }
        
        return Task.CompletedTask;
    }
}




// public interface IGameData
// {
//     Task Initialize(IGameDataLoader gameDataLoader);
//     TDataType GetOneItem<TDataType>(string category, string rowKey, string columnKey);
//     GameDataRowType GetRow(string category, string rowKey);
//     IReadOnlyList<GameDataRowType> GetRows(string category, string[] rowKeys);
// }
//
// public interface IGameDataContainer
// {
//     IGameDataContainer Register<TData>(string tableName) where TData : class;
//     IGameDataContainer Register<TData, TKey>(string tableName, TData data, Func<TData, TKey> getKey)
//         where TData : class
//         where TKey : notnull;
//     
//     Task LoadAsync(CancellationToken ct = default);
//     
//     IReadOnlyList<TData> Get<TData>(string tableName) where TData : class;
//     bool TryGet<TData>(string tableName, [NotNullWhen(true)] out IReadOnlyList<TData> value) where TData : class;
//     
//     // TData Get<TData, TKey>(string tableName, TKey key) 
//     //     where TData : class
//     //     where TKey : notnull;
//     //
//     // bool TryGet<TData, TKey>(string tableName, TKey key, [NotNullWhen(true)] out TData value)
//     //     where TData : class
//     //     where TKey : notnull;
//
// }

// public abstract class GameDataContainerBase : IGameDataContainer
// {
//     private readonly Dictionary<string, IList> _storage = new(StringComparer.OrdinalIgnoreCase);
//     // private readonly Dictionary<string, object> _indexedStorage = new(StringComparer.OrdinalIgnoreCase);
//     public abstract Task LoadAsync(CancellationToken ct = default);
//     public abstract IGameDataContainer Register<TData>(string tableName) where TData : class;
//
//     public IGameDataContainer Register<TData, TKey>(string tableName, TData data, Func<TData, TKey> getKey)
//         where TData : class 
//         where TKey : notnull
//     {
//         
//     }
//
//     protected void AddOrMerge(string tableName, IList parsedList)
//     {
//         if (_storage.TryGetValue(tableName, out IList? existingList))
//         {
//             foreach (IList list in existingList)
//             {
//                 existingList.Add(list);
//             }
//         }
//         else
//         {
//             _storage[tableName] = parsedList;
//         }
//     }
//     // public IGameDataContainer Register<TData, TKey>(string tableName, TData data, Func<TData, TKey> getKey) where TData : class where TKey : notnull
//     // {
//     // }
//     
//     protected void Clear() => _storage.Clear();
//     
//     public IReadOnlyList<TData> Get<TData>(string tableName) where TData : class
//     {
//         if (_storage.TryGetValue(tableName, out IList? existingList) && existingList is List<TData> typedList)
//         {
//             return typedList;
//         }
//         return [];
//     }
//
//     public bool TryGet<TData>(string tableName, out IReadOnlyList<TData> value) where TData : class
//     {
//         if (_storage.TryGetValue(tableName, out IList? existingList) && existingList is List<TData> typedList)
//         {
//             value = typedList;
//             return true;
//         }
//         value = [];
//         return false;
//     }
//
//     // public TData Get<TData, TKey>(string tableName, TKey key) where TData : class where TKey : notnull
//     // {
//     // }
//     //
//     // public bool TryGet<TData, TKey>(string tableName, TKey key, out TData value) where TData : class where TKey : notnull
//     // {
//     // }
// }

// public class CsvGameDataContainer(string rootDirectoryPath, CsvReaderOptions? csvReaderOptions) : GameDataContainerBase
// {
//     private readonly Dictionary<string, Func<string, IList>> _parsers = new(StringComparer.OrdinalIgnoreCase);
//     public override IGameDataContainer Register<TData>(string tableName)
//     {
//         _parsers[tableName] = filePath =>
//         {
//             using CsvReader reader = csvReaderOptions is not null
//                 ? CsvReader.FromFile(filePath, csvReaderOptions)
//                 : CsvReader.FromFile(filePath);
//             return reader.GetRecords<TData>().ToList();
//         };
//
//         return this;
//     }
//     public override Task LoadAsync(CancellationToken ct = default)
//     {
//         if (!Directory.Exists(rootDirectoryPath))
//         {
//             return Task.FromException(new DirectoryNotFoundException(rootDirectoryPath));
//         }
//
//         return Task.Run(() =>
//         {
//             string [] filePaths =  Directory.GetFiles(rootDirectoryPath, "*.csv", SearchOption.AllDirectories);
//             foreach (string filePath in filePaths)
//             {
//                 ct.ThrowIfCancellationRequested();
//                 string tableName = Path.GetFileNameWithoutExtension(filePath);
//                 if (!_parsers.TryGetValue(tableName, out Func<string, IList>? parser))
//                 {
//                     continue;
//                 }
//                // IList parsedList = parser(filePath);
//                 AddOrMerge(tableName, parsedList);
//             }
//         }, ct);
//     }
//
// }