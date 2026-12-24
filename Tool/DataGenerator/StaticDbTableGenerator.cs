using Excel;
using MySqlConnector;

namespace DataGenerator;

public sealed class StaticDbTableGenerator
{
    private readonly string _databaseName;

    public StaticDbTableGenerator(string databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentException("DB 이름을 지정해야 합니다.", nameof(databaseName));

        _databaseName = databaseName;
    }

    public async Task GenerateAsync(StaticTableData source, string connectionString)
    {
        if (source.Configs.Count == 0 || source.Tables.Count == 0)
            throw new InvalidOperationException("DB를 생성할 데이터 행이 있는 엑셀 시트가 없습니다.");

        var tables = PrepareTables(source);
        await using var connection = await OpenConnectionAsync(connectionString);

        await DropGeneratedProceduresAsync(connection, tables);
        await DropAllTablesAsync(connection);

        await using var transaction = await connection.BeginTransactionAsync();
        foreach (var table in tables)
            await CreateAndInsertTableAsync(connection, transaction, table);

        await transaction.CommitAsync();

        foreach (var table in tables)
            await CreateLoadProcedureAsync(connection, table);

        Console.WriteLine($"{_databaseName} DB 테이블과 읽기 프로시저 생성이 완료되었습니다.");
    }

    private async Task<MySqlConnection> OpenConnectionAsync(string connectionString)
    {
        var builder = new MySqlConnectionStringBuilder(connectionString)
        {
            Database = _databaseName
        };

        var connection = new MySqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private async Task CreateAndInsertTableAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        PreparedTable table)
    {
        string createSql = BuildCreateTableSql(table);
        await using (var create = new MySqlCommand(createSql, connection, transaction))
            await create.ExecuteNonQueryAsync();

        string insertSql = BuildInsertSql(table);
        await using var insert = new MySqlCommand(insertSql, connection, transaction);
        AddInsertParameters(insert, table);

        foreach (var row in table.Rows)
        {
            for (int i = 0; i < row.Length; i++)
                insert.Parameters[i].Value = row[i];

            await insert.ExecuteNonQueryAsync();
        }

        Console.WriteLine($"[생성 완료] {table.TableName}: {table.Rows.Count}행");
    }

    private static string BuildCreateTableSql(PreparedTable table)
    {
        var definitions = table.Columns.Select(column =>
        {
            string sqlType = GetSqlType(column);
            return $"{DataGeneratorHelper.QuoteIdentifier(column.Name)} {sqlType} NOT NULL";
        });

        string primaryKey = DataGeneratorHelper.QuoteIdentifier("Id");
        string definitionSql = string.Join(", ", definitions);
        return $"CREATE TABLE {DataGeneratorHelper.QuoteIdentifier(table.TableName)} " +
               $"({definitionSql}, PRIMARY KEY ({primaryKey})) CHARACTER SET utf8mb4";
    }

    private static string GetSqlType(DatabaseColumn column)
    {
        if (string.Equals(column.Name, "Id", StringComparison.OrdinalIgnoreCase) && column.Variable == "string")
            return "VARCHAR(255)";

        return DataGeneratorHelper.GetSqlType(column.Variable);
    }

    private static string BuildInsertSql(PreparedTable table)
    {
        string columns = string.Join(", ", table.Columns.Select(column =>
            DataGeneratorHelper.QuoteIdentifier(column.Name)));
        string parameters = string.Join(", ", Enumerable.Range(0, table.Columns.Count).Select(i => $"@p{i}"));

        return $"INSERT INTO {DataGeneratorHelper.QuoteIdentifier(table.TableName)} ({columns}) " +
               $"VALUES ({parameters})";
    }

    private static void AddInsertParameters(MySqlCommand command, PreparedTable table)
    {
        for (int i = 0; i < table.Columns.Count; i++)
        {
            command.Parameters.Add(new MySqlParameter(
                $"@p{i}", DataGeneratorHelper.GetDbType(table.Columns[i].Variable)));
        }
    }

    private async Task CreateLoadProcedureAsync(MySqlConnection connection, PreparedTable table)
    {
        string procedureName = GetLoadProcedureName(table.TableName);
        var selectColumns = table.Columns.Select(column =>
            DataGeneratorHelper.QuoteIdentifier(column.Name)).ToList();

        selectColumns.AddRange(table.ListGroups.Select(group =>
            $"JSON_ARRAY({string.Join(", ", group.ColumnNames.Select(DataGeneratorHelper.QuoteIdentifier))}) " +
            $"AS {DataGeneratorHelper.QuoteIdentifier(group.PropertyName)}"));

        string sql = $"CREATE PROCEDURE {DataGeneratorHelper.QuoteIdentifier(procedureName)}() " +
                     $"SELECT {string.Join(", ", selectColumns)} " +
                     $"FROM {DataGeneratorHelper.QuoteIdentifier(table.TableName)}";

        await using var command = new MySqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
        Console.WriteLine($"[읽기 프로시저 생성] {procedureName}()");
    }

    private async Task DropGeneratedProceduresAsync(MySqlConnection connection, List<PreparedTable> tables)
    {
        foreach (var table in tables)
        {
            string procedureName = GetLoadProcedureName(table.TableName);
            string sql = $"DROP PROCEDURE IF EXISTS {DataGeneratorHelper.QuoteIdentifier(procedureName)}";
            await using var command = new MySqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private async Task DropAllTablesAsync(MySqlConnection connection)
    {
        List<string> tableNames = await GetDatabaseTableNamesAsync(connection);
        await SetForeignKeyChecksAsync(connection, enabled: false);

        try
        {
            foreach (string tableName in tableNames)
            {
                string sql = $"DROP TABLE {DataGeneratorHelper.QuoteIdentifier(tableName)}";
                await using var command = new MySqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync();
                Console.WriteLine($"[테이블 삭제] {tableName}");
            }
        }
        finally
        {
            await SetForeignKeyChecksAsync(connection, enabled: true);
        }
    }

    private async Task<List<string>> GetDatabaseTableNamesAsync(MySqlConnection connection)
    {
        const string sql = """
            SELECT TABLE_NAME
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = @databaseName
              AND TABLE_TYPE = 'BASE TABLE'
            """;

        var tableNames = new List<string>();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@databaseName", _databaseName);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            tableNames.Add(reader.GetString(0));

        return tableNames;
    }

    private static async Task SetForeignKeyChecksAsync(MySqlConnection connection, bool enabled)
    {
        string value = enabled ? "1" : "0";
        await using var command = new MySqlCommand($"SET FOREIGN_KEY_CHECKS = {value}", connection);
        await command.ExecuteNonQueryAsync();
    }

    private static List<PreparedTable> PrepareTables(StaticTableData source)
    {
        var tables = new List<PreparedTable>(source.Tables.Count);
        foreach (var table in source.Tables)
            tables.Add(PrepareTable(table, source.ConfigByName));

        return tables;
    }

    private static PreparedTable PrepareTable(
        Table table,
        Dictionary<string, TableConfig> configs)
    {
        if (!configs.TryGetValue(table.TableName, out var config))
            throw new InvalidOperationException($"'{table.TableName}' 시트의 컬럼 설정을 읽지 못했습니다.");

        DataGeneratorHelper.ValidateIdentifier(table.TableName);
        ValidateColumnNames(table.TableName, config.AttributeConfigs);

        var columns = DataGeneratorHelper.MakeDatabaseColumnNames(config.AttributeConfigs)
            .Select(column => new DatabaseColumn(column.Name, column.Variable))
            .ToList();
        var listGroups = CreateListGroups(config.AttributeConfigs, columns);
        int idIndex = FindIdColumnIndex(table.TableName, config.AttributeConfigs);
        var rows = ReadRows(table, columns, idIndex);

        return new PreparedTable(table.TableName, columns, listGroups, rows);
    }

    private static void ValidateColumnNames(string tableName, List<AttributeConfig> attributes)
    {
        var columns = DataGeneratorHelper.MakeDatabaseColumnNames(attributes);
        foreach (var column in columns)
            DataGeneratorHelper.ValidateIdentifier(column.Name);

        var duplicateNames = columns
            .GroupBy(column => column.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateNames.Count > 0)
            throw new InvalidOperationException(
                $"{tableName} 시트에서 DB 컬럼 이름이 겹칩니다: {string.Join(", ", duplicateNames)}");
    }

    private static List<ListColumnGroup> CreateListGroups(
        List<AttributeConfig> attributes,
        List<DatabaseColumn> columns)
    {
        var groups = attributes
            .Select((attribute, index) => (attribute, index))
            .GroupBy(item => (item.attribute.Variable, item.attribute.Name))
            .Where(group => group.Count() > 1)
            .Select(group => new ListColumnGroup(
                $"{group.Key.Name}s",
                group.Select(item => columns[item.index].Name).ToList()))
            .ToList();

        ValidateListPropertyNames(groups, columns);
        return groups;
    }

    private static void ValidateListPropertyNames(
        List<ListColumnGroup> groups,
        List<DatabaseColumn> columns)
    {
        var duplicateListNames = groups
            .GroupBy(group => group.PropertyName, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        bool collidesWithColumn = groups.Any(group =>
            columns.Any(column => string.Equals(column.Name, group.PropertyName, StringComparison.OrdinalIgnoreCase)));

        if (duplicateListNames.Count > 0 || collidesWithColumn)
            throw new InvalidOperationException("리스트 속성 이름이 DB 컬럼 이름과 겹칩니다.");
    }

    private static int FindIdColumnIndex(string tableName, List<AttributeConfig> attributes)
    {
        var idIndices = attributes
            .Select((attribute, index) => (attribute, index))
            .Where(item => string.Equals(item.attribute.Name, "Id", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.index)
            .ToList();

        if (idIndices.Count != 1)
            throw new InvalidOperationException($"{tableName} 시트에는 Id 컬럼이 정확히 하나 있어야 합니다.");

        return idIndices[0];
    }

    private static List<object[]> ReadRows(Table table, List<DatabaseColumn> columns, int idIndex)
    {
        var rows = new List<object[]>(table.Rows.Count);
        var seenIds = new HashSet<object>();

        for (int rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            var excelRow = table.Rows[rowIndex];
            if (excelRow.Cells.Count != columns.Count)
                throw new InvalidOperationException($"{table.TableName} {rowIndex + 3}행의 셀 개수가 컬럼 수와 일치하지 않습니다.");

            var values = new object[columns.Count];
            for (int columnIndex = 0; columnIndex < columns.Count; columnIndex++)
            {
                var column = columns[columnIndex];
                values[columnIndex] = DataGeneratorHelper.ConvertValue(
                    excelRow.Cells[columnIndex].Value,
                    column.Variable,
                    table.TableName,
                    column.Name);
            }

            EnsureUniqueId(table.TableName, values[idIndex], seenIds);
            rows.Add(values);
        }

        return rows;
    }

    private static void EnsureUniqueId(string tableName, object value, HashSet<object> seenIds)
    {
        object key = value is string text ? text.ToUpperInvariant() : value;
        if (!seenIds.Add(key))
            throw new InvalidOperationException($"{tableName} 시트의 Id 값 '{value}'이 중복되었습니다.");
    }

    private static string GetLoadProcedureName(string tableName) => $"Load{tableName}Table";

    private sealed record PreparedTable(
        string TableName,
        List<DatabaseColumn> Columns,
        List<ListColumnGroup> ListGroups,
        List<object[]> Rows);

    private sealed record DatabaseColumn(string Name, string Variable);

    private sealed record ListColumnGroup(string PropertyName, List<string> ColumnNames);
}
