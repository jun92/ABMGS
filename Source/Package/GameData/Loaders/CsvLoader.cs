
using Microsoft.CodeAnalysis.Operations;

namespace SyncnetPlatform.GameData.Loaders;
public class CsvLoader : IGameDataLoader
{
    private readonly Dictionary<string, List<Dictionary<string, object?>>> _gameData = new();
    /// <summary>
    /// 
    /// </summary>
    /// <param name="path">The path containing csv files</param>
    /// <returns></returns>
    public Task LoadAsync(string path)
    {
        if (!Directory.Exists(path))
        {
            return Task.FromException(new DirectoryNotFoundException());
        }
        
        string[] csvFiles = Directory.GetFiles(path, "*.csv", SearchOption.AllDirectories);

        foreach (string csvFile in csvFiles)
        {
            string tableName = Path.GetFileNameWithoutExtension(csvFile);
            
            
        }
        
        
        return Task.CompletedTask;
    }

    private List<Dictionary<string, object?>> LoadCsvFileToRowsStruct(string csvFile)
    {
        return new();
    }
}
