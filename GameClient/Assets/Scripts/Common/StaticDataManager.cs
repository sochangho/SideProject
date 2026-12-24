using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Newtonsoft.Json;
using UnityEngine;

namespace Common
{
    public sealed class StaticDataManager
    {
        private const string TableModelSuffix = "Table";
        private const string ClientResourcePath = "StaticData";

        private static readonly Lazy<StaticDataManager> Singleton =
            new Lazy<StaticDataManager>(() => new StaticDataManager());

        private readonly Dictionary<Type, object> _tables = new Dictionary<Type, object>();
        private readonly object _cacheLock = new object();

        private StaticDataManager()
        {
        }

        public static StaticDataManager Instance => Singleton.Value;

        public void LoadAllTables()
        {
            var assets = Resources.LoadAll<TextAsset>(ClientResourcePath)
                .ToDictionary(asset => asset.name, StringComparer.OrdinalIgnoreCase);

            foreach (Type modelType in GetTableModelTypes())
            {
                string tableName = GetTableName(modelType);
                if (!assets.TryGetValue(tableName, out TextAsset asset))
                    throw new InvalidOperationException($"Resources/{ClientResourcePath}/{tableName}.json 파일을 찾지 못했습니다.");

                LoadTable(asset, modelType);
            }
        }

        public IReadOnlyDictionary<string, TTable> LoadTable<TTable>(TextAsset jsonAsset)
            where TTable : class
        {
            if (jsonAsset == null)
                throw new ArgumentNullException(nameof(jsonAsset));

            LoadTable(jsonAsset, typeof(TTable));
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

        private void LoadTable(TextAsset jsonAsset, Type modelType)
        {
            Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(typeof(string), modelType);
            object table = JsonConvert.DeserializeObject(jsonAsset.text, dictionaryType)
                ?? throw new InvalidOperationException($"{jsonAsset.name} JSON 데이터를 읽지 못했습니다.");

            StoreTable(modelType, table);
        }

        private static List<Type> GetTableModelTypes()
        {
            return typeof(StaticDataManager).Assembly.GetTypes()
                .Where(type => type.IsClass &&
                               !type.IsAbstract &&
                               type.Namespace == typeof(StaticDataManager).Namespace &&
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

    }
}
