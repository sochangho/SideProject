using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using System.Text.Json;
using MySqlConnector;

namespace Common
{
    public sealed class StaticDataManager
    {
        private const string TableModelSuffix = "Table";

        private static readonly Lazy<StaticDataManager> Singleton =
            new Lazy<StaticDataManager>(() => new StaticDataManager());

        private readonly Dictionary<Type, object> _tables = new Dictionary<Type, object>();
        private readonly object _cacheLock = new object();

        private StaticDataManager()
        {
        }

        public static StaticDataManager Instance => Singleton.Value;

        public async Task LoadAllTablesAsync(MySqlConnection connection)
        {
            ValidateOpenConnection(connection);

            foreach (Type modelType in GetTableModelTypes())
                await LoadTableAsync(connection, modelType);
        }

        public async Task<IReadOnlyDictionary<string, TTable>> LoadTableAsync<TTable>(MySqlConnection connection)
            where TTable : class, new()
        {
            await LoadTableAsync(connection, typeof(TTable));
            return GetTable<TTable>();
        }

        public IReadOnlyDictionary<string, TTable> GetTable<TTable>() where TTable : class
        {
            lock (_cacheLock)
            {
                if (_tables.TryGetValue(typeof(TTable), out object table))
                    return (IReadOnlyDictionary<string, TTable>)table;
            }

            throw new InvalidOperationException($"{typeof(TTable).Name} 데이터가 아직 로드되지 않았습니다.");
        }

        public IReadOnlyList<TTable> GetTableToList<TTable>() where TTable: class
        {
           return GetTable<TTable>().Values.ToList();
        }

        public void Clear()
        {
            lock (_cacheLock)
                _tables.Clear();
        }

        private void StoreTable(Type modelType, object table)
        {
            lock (_cacheLock)
                _tables[modelType] = table;
        }

        private static List<Type> GetTableModelTypes()
        {
            return typeof(StaticDataManager).Assembly.GetTypes()
                .Where(type => type.IsClass &&
                               !type.IsAbstract &&
                               type.Namespace == "Common.Data" &&
                               type.Name.EndsWith(TableModelSuffix, StringComparison.Ordinal))
                .OrderBy(type => type.Name, StringComparer.Ordinal)
                .ToList();
        }

        private static string GetTableName(Type modelType)
        {
            if (!modelType.Name.EndsWith(TableModelSuffix, StringComparison.Ordinal))
                throw new InvalidOperationException($"모델 이름 '{modelType.Name}'이 Table 접미사로 끝나지 않습니다.");

            return modelType.Name.Substring(0, modelType.Name.Length - TableModelSuffix.Length);
        }

        private async Task LoadTableAsync(MySqlConnection connection, Type modelType)
        {
            string procedureName = $"Load{GetTableName(modelType)}Table";
            Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(typeof(string), modelType);
            var rowsById = (IDictionary)(Activator.CreateInstance(dictionaryType)
                ?? throw new InvalidOperationException($"{dictionaryType.Name} 캐시를 만들 수 없습니다."));

            await using var transaction = await connection.BeginTransactionAsync();
            try
            {
                string sql = $"CALL {QuoteIdentifier(procedureName)}()";
                await using var command = new MySqlCommand(sql, connection, transaction);

                await using (var reader = await command.ExecuteReaderAsync())
                {
                    PropertyInfo idProperty = modelType.GetProperty(
                        "Id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)
                        ?? throw new InvalidOperationException($"{modelType.Name} 모델에 Id 속성이 없습니다.");

                    var mappings = GetColumnMappings(modelType, reader);
                    while (await reader.ReadAsync())
                    {
                        object row = Activator.CreateInstance(modelType)
                            ?? throw new InvalidOperationException($"{modelType.Name} 객체를 생성할 수 없습니다.");

                        foreach (var (property, ordinal) in mappings)
                        {
                            object value = reader.IsDBNull(ordinal)
                                ? null!
                                : ConvertDatabaseValue(reader.GetValue(ordinal), property.PropertyType);
                            property.SetValue(row, value);
                        }

                        string id = Convert.ToString(idProperty.GetValue(row), CultureInfo.InvariantCulture)
                            ?? throw new InvalidOperationException($"{modelType.Name} 행에 Id 값이 없습니다.");
                        rowsById.Add(id, row);
                    }
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            StoreTable(modelType, rowsById);
        }

        private static void ValidateOpenConnection(MySqlConnection connection)
        {
            if (connection == null)
                throw new ArgumentNullException(nameof(connection));
            if (connection.State != System.Data.ConnectionState.Open)
                throw new InvalidOperationException("StaticDataManager에 열린 DB 연결을 전달해야 합니다.");
        }

        private static List<(PropertyInfo Property, int Ordinal)> GetColumnMappings(
            Type modelType,
            MySqlDataReader reader)
        {
            var properties = modelType.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.CanWrite)
                .ToDictionary(property => property.Name, StringComparer.OrdinalIgnoreCase);
            var mappings = new List<(PropertyInfo Property, int Ordinal)>(reader.FieldCount);

            for (int ordinal = 0; ordinal < reader.FieldCount; ordinal++)
            {
                string columnName = reader.GetName(ordinal);
                if (!properties.TryGetValue(columnName, out PropertyInfo property))
                    throw new InvalidOperationException($"{modelType.Name} 모델에 '{columnName}' 속성이 없습니다.");

                mappings.Add((property, ordinal));
            }

            return mappings;
        }

        private static object ConvertDatabaseValue(object value, Type propertyType)
        {
            if (propertyType.IsInstanceOfType(value))
                return value;

            if (value is string json && propertyType.IsGenericType &&
                propertyType.GetGenericTypeDefinition() == typeof(List<>))
            {
                return JsonSerializer.Deserialize(json, propertyType)
                    ?? throw new InvalidOperationException($"JSON 리스트를 {propertyType.Name}으로 변환하지 못했습니다.");
            }

            Type targetType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
            return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }

        private static string QuoteIdentifier(string identifier) =>
            $"`{identifier.Replace("`", "``")}`";
    }
}
