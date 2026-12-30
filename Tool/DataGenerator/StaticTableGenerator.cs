using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;


namespace DataGenerator;

public sealed record StaticTableJsonData(
    string TableName,
    Dictionary<string, object> RowsById);

public static class StaticTableGenerator
{
    private static readonly BindingFlags PublicProperties =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase;

    public static void Generate(StaticTableData source, string outputDirectory)
    {
        ValidateSource(source);
        foreach (var table in source.Tables)
            GenerateTable(source, table.TableName, outputDirectory);
    }

    public static string GenerateTable(
        StaticTableData source,
        string tableName,
        string outputDirectory)
    {
        ValidateSource(source);
        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("A table name is required.", nameof(tableName));
        if (string.IsNullOrWhiteSpace(outputDirectory))
            throw new ArgumentException("An output directory is required.", nameof(outputDirectory));

        int tableIndex = source.Tables.FindIndex(item =>
            string.Equals(item.TableName, tableName, StringComparison.OrdinalIgnoreCase));
        if (tableIndex < 0)
            throw new KeyNotFoundException($"Loaded table '{tableName}' was not found.");
        Excel.Table table = source.Tables[tableIndex];
        StaticTableJsonData jsonTable = CreateJsonTable(table, source.ConfigByName);

        Directory.CreateDirectory(outputDirectory);
        var options = new JsonSerializerOptions { WriteIndented = true };
        string json = JsonSerializer.Serialize(jsonTable.RowsById, options);
        string filePath = Path.Combine(outputDirectory, $"{jsonTable.TableName}.json");
        File.WriteAllText(filePath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        Console.WriteLine($"[JSON generated] {filePath}");
        return filePath;
    }

    private static void ValidateSource(StaticTableData source)
    {
        if (source.Configs.Count == 0 || source.Tables.Count == 0)
            throw new InvalidOperationException("JSON을 생성할 데이터 행이 있는 엑셀 시트가 없습니다.");
    }

    public static void SaveJsonFiles(string outputDirectory, IEnumerable<StaticTableJsonData> tables)
    {
        Directory.CreateDirectory(outputDirectory);
        var options = new JsonSerializerOptions { WriteIndented = true };

        foreach (var table in tables)
        {
            string json = JsonSerializer.Serialize(table.RowsById, options);
            string filePath = Path.Combine(outputDirectory, $"{table.TableName}.json");
            File.WriteAllText(filePath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Console.WriteLine($"[JSON 생성] {filePath}");
        }
    }

    private static StaticTableJsonData CreateJsonTable(
        Excel.Table table,
        Dictionary<string, Excel.TableConfig> configs)
    {
        if (!configs.TryGetValue(table.TableName, out var config))
            throw new InvalidOperationException($"'{table.TableName}' 시트의 컬럼 설정을 읽지 못했습니다.");

        ValidateFileName(table.TableName);
        Type modelType = FindModelType(table.TableName);
        var columns = DataGeneratorHelper.MakeDatabaseColumnNames(config.AttributeConfigs);
        ValidateColumnNames(table.TableName, columns);

        int idIndex = FindIdColumnIndex(table.TableName, config.AttributeConfigs);
        var groups = FindListGroups(config.AttributeConfigs);
        var properties = FindModelProperties(modelType, columns, groups);
        var rowsById = CreateRowsById(table, columns, groups, properties, modelType, idIndex);

        return new StaticTableJsonData(table.TableName, rowsById);
    }

    private static Dictionary<string, object> CreateRowsById(
        Excel.Table table,
        List<(string Name, string Variable)> columns,
        List<ListPropertyGroup> groups,
        Dictionary<string, PropertyInfo> properties,
        Type modelType,
        int idIndex)
    {
        var rowsById = new Dictionary<string, object>(StringComparer.Ordinal);
        var seenIds = new HashSet<object>();

        foreach (var sourceRow in table.Rows)
        {
            if (sourceRow.Cells.Count != columns.Count)
                throw new InvalidOperationException($"{table.TableName} 데이터 셀 수가 컬럼 설정과 일치하지 않습니다.");

            object[] values = ConvertRow(sourceRow, columns, table.TableName);
            EnsureUniqueId(table.TableName, values[idIndex], seenIds);

            object model = CreateModel(modelType);
            SetScalarProperties(model, values, columns, properties);
            SetListProperties(model, values, groups, properties);

            string key = Convert.ToString(values[idIndex], CultureInfo.InvariantCulture)!;
            rowsById.Add(key, model);
        }

        return rowsById;
    }

    private static object[] ConvertRow(
        Excel.Row row,
        List<(string Name, string Variable)> columns,
        string tableName)
    {
        var values = new object[columns.Count];
        for (int i = 0; i < columns.Count; i++)
        {
            values[i] = DataGeneratorHelper.ConvertValue(
                row.Cells[i].Value,
                columns[i].Variable,
                tableName,
                columns[i].Name);
        }

        return values;
    }

    private static void SetScalarProperties(
        object model,
        object[] values,
        List<(string Name, string Variable)> columns,
        Dictionary<string, PropertyInfo> properties)
    {
        for (int i = 0; i < columns.Count; i++)
            properties[columns[i].Name].SetValue(model, values[i]);
    }

    private static void SetListProperties(
        object model,
        object[] values,
        List<ListPropertyGroup> groups,
        Dictionary<string, PropertyInfo> properties)
    {
        foreach (var group in groups)
        {
            PropertyInfo property = properties[group.PropertyName];
            Type itemType = property.PropertyType.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType))!;

            foreach (int columnIndex in group.ColumnIndices)
                list.Add(values[columnIndex]);

            property.SetValue(model, list);
        }
    }

    private static List<ListPropertyGroup> FindListGroups(List<Excel.AttributeConfig> attributes)
    {
        return attributes
            .Select((attribute, index) => (attribute, index))
            .GroupBy(item => (item.attribute.Variable, item.attribute.Name))
            .Where(group => group.Count() > 1)
            .Select(group => new ListPropertyGroup(
                $"{group.Key.Name}s",
                group.Select(item => item.index).ToList()))
            .ToList();
    }

    private static Dictionary<string, PropertyInfo> FindModelProperties(
        Type modelType,
        List<(string Name, string Variable)> columns,
        List<ListPropertyGroup> groups)
    {
        var properties = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (var column in columns)
        {
            PropertyInfo property = modelType.GetProperty(column.Name, PublicProperties)
                ?? throw new InvalidOperationException(
                    $"{modelType.Name} 모델에 '{column.Name}' 속성이 없습니다. CodeGenerator를 실행하세요.");
            properties.Add(column.Name, property);
        }

        foreach (var group in groups)
        {
            PropertyInfo? property = modelType.GetProperty(group.PropertyName, PublicProperties);
            if (property?.PropertyType.IsGenericType != true ||
                property.PropertyType.GetGenericTypeDefinition() != typeof(List<>))
            {
                throw new InvalidOperationException(
                    $"{modelType.Name} 모델에 List 속성 '{group.PropertyName}'이 없습니다. CodeGenerator를 실행하세요.");
            }

            properties.Add(group.PropertyName, property);
        }

        return properties;
    }

    private static Type FindModelType(string tableName)
    {
        var assembly = typeof(Common.Data.Test1Table).Assembly;
        return assembly.GetType($"Common.Data.{tableName}Table", throwOnError: false, ignoreCase: true)
            ?? throw new InvalidOperationException(
                $"Common 데이터 모델 '{tableName}Table'을 찾지 못했습니다. CodeGenerator를 실행하세요.");
    }

    private static int FindIdColumnIndex(string tableName, List<Excel.AttributeConfig> attributes)
    {
        var indices = attributes
            .Select((attribute, index) => (attribute, index))
            .Where(item => string.Equals(item.attribute.Name, "Id", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.index)
            .ToList();

        if (indices.Count != 1)
            throw new InvalidOperationException($"{tableName} 시트에는 Id 컬럼이 정확히 하나 있어야 합니다.");

        return indices[0];
    }

    private static void ValidateColumnNames(
        string tableName,
        List<(string Name, string Variable)> columns)
    {
        var duplicateNames = columns
            .GroupBy(column => column.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateNames.Count > 0)
            throw new InvalidOperationException(
                $"{tableName} 시트의 DB 컬럼 이름이 겹칩니다: {string.Join(", ", duplicateNames)}");
    }

    private static void ValidateFileName(string tableName)
    {
        if (tableName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || tableName is "." or "..")
            throw new InvalidOperationException($"'{tableName}' 시트 이름은 JSON 파일명으로 사용할 수 없습니다.");
    }

    private static void EnsureUniqueId(string tableName, object id, HashSet<object> seenIds)
    {
        object comparableId = id is string text ? text.ToUpperInvariant() : id;
        if (!seenIds.Add(comparableId))
            throw new InvalidOperationException($"{tableName} 시트의 Id '{id}'이 중복되었습니다.");
    }

    private static object CreateModel(Type modelType) =>
        Activator.CreateInstance(modelType)
        ?? throw new InvalidOperationException($"{modelType.Name} 객체를 생성할 수 없습니다.");

    private sealed record ListPropertyGroup(string PropertyName, List<int> ColumnIndices);
}
