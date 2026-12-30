namespace DataGenerator;

/// <summary>Optional command-line entry logic for a separate executable host.</summary>
public static class DataGeneratorCommandLine
{
    public static async Task<int> RunAsync(string[] args)
    {
        const string databaseName = "gamestatictables";
        const string defaultExcelPath = @"..\..\..\Excel";

        try
        {
            bool dbOnly = args.Contains("--db-only", StringComparer.OrdinalIgnoreCase);
            bool filesOnly = args.Contains("--files-only", StringComparer.OrdinalIgnoreCase);
            if (dbOnly && filesOnly)
                throw new ArgumentException("--db-only and --files-only cannot be used together.");

            string? excelPathArgument = args.FirstOrDefault(arg => !arg.StartsWith("--", StringComparison.Ordinal));
            string excelPath = Path.GetFullPath(excelPathArgument ?? defaultExcelPath);
            string projectRoot = Directory.GetParent(excelPath)!.FullName;
            string jsonOutputPath = Path.Combine(projectRoot, "GameClient", "Assets", "TableData");

            Console.WriteLine($"[Excel load] {excelPath}");
            StaticTableData source = StaticTableDataLoader.LoadFromExcel(excelPath);

            if (!filesOnly)
            {
                string connectionString = Environment.GetEnvironmentVariable(
                    "GAME_STATIC_TABLES_CONNECTION_STRING")
                    ?? throw new InvalidOperationException(
                        "Set GAME_STATIC_TABLES_CONNECTION_STRING before generating database tables.");
                var dbGenerator = new StaticDbTableGenerator(databaseName);
                await dbGenerator.GenerateAsync(source, connectionString);
            }

            if (!dbOnly)
                StaticTableGenerator.Generate(source, jsonOutputPath);

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"[Generation failed] {exception.Message}");
            return 1;
        }
    }
}
