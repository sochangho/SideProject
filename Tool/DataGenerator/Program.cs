using DataGenerator;

const string databaseName = "gamestatictables";
const string defaultExcelPath = @"..\..\..\Excel";
const string defaultConnectionString = "Server=127.0.0.1;Port=3306;Database=gamestatictables;User ID=root;Password=qweasd741@";

try
{
    bool dbOnly = args.Contains("--db-only", StringComparer.OrdinalIgnoreCase);
    bool filesOnly = args.Contains("--files-only", StringComparer.OrdinalIgnoreCase);
    if (dbOnly && filesOnly)
        throw new ArgumentException("--db-only와 --files-only를 동시에 지정할 수 없습니다.");

    string? excelPathArgument = args.FirstOrDefault(arg => !arg.StartsWith("--", StringComparison.Ordinal));
    string excelPath = Path.GetFullPath(excelPathArgument ?? defaultExcelPath);
    string projectRoot = Directory.GetParent(excelPath)!.FullName;
    string jsonOutputPath = Path.Combine(projectRoot, "GameClient", "Assets", "Resources", "StaticData");

    Console.WriteLine($"[Excel 로드] {excelPath}");
    StaticTableData source = StaticTableDataLoader.LoadFromExcel(excelPath);

    if (!filesOnly)
    {
        string connectionString = Environment.GetEnvironmentVariable("GAME_STATIC_TABLES_CONNECTION_STRING")
            ?? defaultConnectionString;
        var dbGenerator = new StaticDbTableGenerator(databaseName);
        await dbGenerator.GenerateAsync(source, connectionString);
    }

    if (!dbOnly)
        StaticTableGenerator.Generate(source, jsonOutputPath);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"[생성 실패] {ex.Message}");
    Environment.ExitCode = 1;
}
