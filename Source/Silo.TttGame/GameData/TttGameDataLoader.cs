using SyncnetPlatform.GameData;
using CsvHelper;
using System.Diagnostics.CodeAnalysis;
using GameDataRowType = System.Collections.Generic.IReadOnlyDictionary<string, object?>;

namespace Silo.TttGame.GameData;

[CsvRecord]
public partial record LevelUpData(int Level, int Low, int High);
