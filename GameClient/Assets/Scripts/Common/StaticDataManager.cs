using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Common
{
    public sealed class StaticDataManager
    {
        private const string TableModelSuffix = "Table";
        private const string TableModelNamespace = "Common.Data";
        private const string TableDataLabel = "TableData";

        private static readonly Lazy<StaticDataManager> Singleton =
            new Lazy<StaticDataManager>(() => new StaticDataManager());

        private readonly Dictionary<Type, object> _tables = new Dictionary<Type, object>();
        private readonly object _cacheLock = new object();

        private StaticDataManager()
        {
        }

        public static StaticDataManager Instance => Singleton.Value;

        public async Task LoadAllTablesAsync()
        {
            AsyncOperationHandle<IList<TextAsset>> handle =
                Addressables.LoadAssetsAsync<TextAsset>(TableDataLabel, null);

            try
            {
                IList<TextAsset> loadedAssets = await handle.Task;
                if (handle.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException(
                        $"Failed to load the TableData Addressables label: {handle.OperationException}");

                var assets = loadedAssets.ToDictionary(
                    asset => asset.name,
                    StringComparer.OrdinalIgnoreCase);

                foreach (Type modelType in GetTableModelTypes())
                {
                    string tableName = GetTableName(modelType);
                    if (!assets.TryGetValue(tableName, out TextAsset asset))
                        throw new InvalidOperationException(
                            $"The TableData label does not contain '{tableName}.json'.");

                    LoadTable(asset, modelType);
                }
            }
            finally
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }

        public async Task<IReadOnlyDictionary<string, TTable>> LoadTableAsync<TTable>()
            where TTable : class
        {
            string tableName = GetTableName(typeof(TTable));
            AsyncOperationHandle<TextAsset> handle = Addressables.LoadAssetAsync<TextAsset>(tableName);

            try
            {
                TextAsset jsonAsset = await handle.Task;
                if (handle.Status != AsyncOperationStatus.Succeeded || jsonAsset == null)
                    throw new InvalidOperationException(
                        $"Failed to load Addressable '{tableName}': {handle.OperationException}");

                LoadTable(jsonAsset, typeof(TTable));
                return GetTable<TTable>();
            }
            finally
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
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
                               type.Namespace == TableModelNamespace &&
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
