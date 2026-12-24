using System.Globalization;
using Excel;
using MySqlConnector;

namespace DataGenerator;

public static class DataGeneratorHelper
{
    public static string GetSqlType(string type) => type switch
    {
        "byte" => "TINYINT UNSIGNED",
        "sbyte" => "TINYINT",
        "bool" => "BOOLEAN",
        "short" => "SMALLINT",
        "ushort" => "SMALLINT UNSIGNED",
        "int" => "INT",
        "long" => "BIGINT",
        "float" => "FLOAT",
        "double" => "DOUBLE",
        "string" => "TEXT",
        _ => throw new InvalidOperationException($"지원하지 않는 엑셀 타입입니다: {type}")
    };

    public static MySqlDbType GetDbType(string type) => type switch
    {
        "byte" => MySqlDbType.UByte,
        "sbyte" => MySqlDbType.Byte,
        "bool" => MySqlDbType.Bool,
        "short" => MySqlDbType.Int16,
        "ushort" => MySqlDbType.UInt16,
        "int" => MySqlDbType.Int32,
        "long" => MySqlDbType.Int64,
        "float" => MySqlDbType.Float,
        "double" => MySqlDbType.Double,
        "string" => MySqlDbType.Text,
        _ => throw new InvalidOperationException($"지원하지 않는 엑셀 타입입니다: {type}")
    };

    public static List<(string Name, string Variable)> MakeDatabaseColumnNames(
        List<AttributeConfig> attributes)
    {
        var counts = attributes
            .GroupBy(attribute => (attribute.Variable, attribute.Name))
            .ToDictionary(group => group.Key, group => group.Count());
        var indices = new Dictionary<(string Variable, string Name), int>();
        var columns = new List<(string Name, string Variable)>(attributes.Count);

        foreach (var attribute in attributes)
        {
            var key = (attribute.Variable, attribute.Name);
            string columnName = attribute.Name;

            if (counts[key] > 1)
            {
                indices.TryGetValue(key, out int index);
                index++;
                indices[key] = index;
                columnName = $"{attribute.Name}_{index}";
            }

            columns.Add((columnName, attribute.Variable));
        }

        return columns;
    }

    public static object ConvertValue(string value, string type, string tableName, string columnName)
    {
        try
        {
            return type switch
            {
                "byte" => byte.Parse(value, CultureInfo.InvariantCulture),
                "sbyte" => sbyte.Parse(value, CultureInfo.InvariantCulture),
                "bool" => bool.Parse(value),
                "short" => short.Parse(value, CultureInfo.InvariantCulture),
                "ushort" => ushort.Parse(value, CultureInfo.InvariantCulture),
                "int" => int.Parse(value, CultureInfo.InvariantCulture),
                "long" => long.Parse(value, CultureInfo.InvariantCulture),
                "float" => float.Parse(value, CultureInfo.InvariantCulture),
                "double" => double.Parse(value, CultureInfo.InvariantCulture),
                "string" => value,
                _ => throw new InvalidOperationException($"지원하지 않는 엑셀 타입입니다: {type}")
            };
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or ArgumentException)
        {
            throw new InvalidOperationException(
                $"{tableName}.{columnName} 값 '{value}'을(를) {type} 타입으로 변환할 수 없습니다.", ex);
        }
    }

    public static void ValidateIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier) || identifier.Contains('\0'))
            throw new InvalidOperationException($"잘못된 DB 테이블/컬럼 이름입니다: '{identifier}'");
    }

    public static string QuoteIdentifier(string identifier) =>
        $"`{identifier.Replace("`", "``")}`";
}
