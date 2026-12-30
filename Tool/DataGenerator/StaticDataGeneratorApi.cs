namespace DataGenerator;

/// <summary>Table metadata returned to an external tool after Excel data is loaded.</summary>
public sealed class LoadedTableInfo
{
    public LoadedTableInfo(string name, int rowCount)
    {
        Name = name;
        RowCount = rowCount;
    }

    public string Name { get; }
    public int RowCount { get; }
}

/// <summary>One table operation result that a UI can display directly.</summary>
public sealed class TableGenerationResult
{
    public TableGenerationResult(string tableName, string target, bool succeeded, string message)
    {
        TableName = tableName;
        Target = target;
        Succeeded = succeeded;
        Message = message;
    }

    public string TableName { get; }
    public string Target { get; }
    public bool Succeeded { get; }
    public string Message { get; }

    public override string ToString()
    {
        string status = Succeeded ? "Success" : "Failed";
        return $"[{status}] {Target} {TableName}: {Message}";
    }
}

/// <summary>
/// Managed API for a desktop tool to load Excel tables and generate selected DB/JSON outputs.
/// Keep one instance alive while the external tool processes the loaded table list.
/// </summary>
public sealed class StaticDataGeneratorApi
{
    private readonly StaticDbTableGenerator _dbGenerator;
    private StaticTableData? _loadedData;

    public StaticDataGeneratorApi(string? defaultDatabaseName = "gamestatictables")
    {
        _dbGenerator = new StaticDbTableGenerator(defaultDatabaseName);
    }

    /// <summary>Loads Excel data and returns table names for the caller's selection UI.</summary>
    public string[] LoadData(string excelDirectory)
    {
        _loadedData = null;
        _loadedData = StaticTableDataLoader.LoadFromExcel(excelDirectory);
        return GetLoadedTableNames();
    }

    /// <summary>COM-friendly load method: returns the number of loaded tables.</summary>
    public int LoadDataCount(string excelDirectory)
    {
        LoadData(excelDirectory);
        return GetLoadedTableCount();
    }

    public string[] GetLoadedTableNames()
    {
        return RequireLoadedData().Tables
            .Select(table => table.TableName)
            .ToArray();
    }

    public int GetLoadedTableCount()
    {
        return RequireLoadedData().Tables.Count;
    }

    /// <summary>Returns one loaded table name for native callers that don't consume SAFEARRAYs.</summary>
    public string GetLoadedTableName(int index)
    {
        var tables = RequireLoadedData().Tables;
        if ((uint)index >= (uint)tables.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        return tables[index].TableName;
    }

    public LoadedTableInfo[] GetLoadedTables()
    {
        return RequireLoadedData().Tables
            .Select(table => new LoadedTableInfo(table.TableName, table.Rows.Count))
            .ToArray();
    }

    /// <summary>Updates one selected DB table and its Load{TableName}Table procedure.</summary>
    public async Task<string> GenerateDatabaseTableAsync(
        string tableName,
        string connectionString)
    {
        try
        {
            await _dbGenerator.GenerateTableAsync(
                RequireLoadedData(), tableName, connectionString);
            return new TableGenerationResult(
                tableName, "Database", true, "Database table and load procedure generated.").ToString();
        }
        catch (Exception exception)
        {
            return new TableGenerationResult(tableName, "Database", false, exception.Message).ToString();
        }
    }

    /// <summary>
    /// Synchronous entry point for native/COM callers. Call this from a worker thread
    /// so the MFC UI thread remains responsive while the database operation runs.
    /// </summary>
    public string GenerateDatabaseTable(string tableName, string connectionString)
    {
        return Task.Run(() => GenerateDatabaseTableAsync(tableName, connectionString))
            .GetAwaiter()
            .GetResult();
    }

    /// <summary>Writes one selected table to {outputDirectory}/{TableName}.json.</summary>
    public string GenerateJsonTable(string tableName, string outputDirectory)
    {
        try
        {
            string outputPath = StaticTableGenerator.GenerateTable(
                RequireLoadedData(), tableName, outputDirectory);
            return new TableGenerationResult(tableName, "JSON", true, outputPath).ToString();
        }
        catch (Exception exception)
        {
            return new TableGenerationResult(tableName, "JSON", false, exception.Message).ToString();
        }
    }

    private StaticTableData RequireLoadedData()
    {
        return _loadedData ?? throw new InvalidOperationException(
            "Call LoadData before generating database tables or JSON files.");
    }
}
