using SyncnetPlatform.GameData;
using CsvHelper;

namespace Silo.TttGame.GameData;

[CsvRecord]
public partial record LevelUpData(int Level, int Low, int High);

public class TttGameDataLoader() : IGameDataLoader
{
    public Task LoadAsync()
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
