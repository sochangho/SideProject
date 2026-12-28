using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

[InitializeOnLoad]
internal static class TableDataAddressablesSync
{
    private const string TableDataFolder = "Assets/TableData";
    private const string GroupName = "TableData";
    private static bool _syncScheduled;

    static TableDataAddressablesSync()
    {
        ScheduleSync();
    }

    [MenuItem("Tools/Addressables/Sync TableData Group")]
    private static void SyncFromMenu()
    {
        Sync();
    }

    private static void ScheduleSync()
    {
        if (_syncScheduled)
            return;

        _syncScheduled = true;
        EditorApplication.delayCall += () =>
        {
            _syncScheduled = false;
            Sync();
        };
    }

    private static void Sync()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            ScheduleSync();
            return;
        }

        if (!AssetDatabase.IsValidFolder(TableDataFolder))
            return;

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            UnityEngine.Debug.LogWarning(
                "Addressables Settings를 찾지 못했습니다. Addressables Groups에서 Settings를 먼저 생성하세요.");
            return;
        }

        AddressableAssetGroup group = settings.FindGroup(GroupName);
        if (group == null)
        {
            group = settings.CreateGroup(
                GroupName,
                false,
                false,
                true,
                null,
                typeof(BundledAssetGroupSchema),
                typeof(ContentUpdateGroupSchema));
        }

        string[] jsonPaths = AssetDatabase.FindAssets("t:TextAsset", new[] { TableDataFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var currentPaths = jsonPaths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var labelsToPrune = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        int addedOrMoved = 0;
        int removed = 0;

        foreach (string path in jsonPaths)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid))
                continue;

            AddressableAssetEntry entry = settings.FindAssetEntry(guid);
            if (entry == null || entry.parentGroup != group)
            {
                entry = settings.CreateOrMoveEntry(guid, group);
                addedOrMoved++;
            }

            string address = Path.ChangeExtension(path.Substring(TableDataFolder.Length + 1), null)
                .Replace('\\', '/');
            if (!string.Equals(entry.address, address, StringComparison.Ordinal))
            {
                entry.address = address;
                settings.SetDirty(
                    AddressableAssetSettings.ModificationEvent.EntryModified,
                    entry,
                    true,
                    true);
            }

            foreach (string label in entry.labels.ToArray())
            {
                if (string.Equals(label, group.Name, StringComparison.Ordinal))
                    continue;

                labelsToPrune.Add(label);
                entry.SetLabel(label, false);
            }

            entry.SetLabel(group.Name, true);
        }

        foreach (AddressableAssetEntry entry in group.entries.ToList())
        {
            if (entry.AssetPath.StartsWith(TableDataFolder + "/", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(Path.GetExtension(entry.AssetPath), ".json", StringComparison.OrdinalIgnoreCase) &&
                !currentPaths.Contains(entry.AssetPath))
            {
                foreach (string label in entry.labels)
                {
                    if (!string.Equals(label, group.Name, StringComparison.Ordinal))
                        labelsToPrune.Add(label);
                }

                if (settings.RemoveAssetEntry(entry.guid))
                    removed++;
            }
        }

        foreach (string label in labelsToPrune)
        {
            bool labelInUse = settings.groups
                .SelectMany(addressableGroup => addressableGroup.entries)
                .Any(entry => entry.labels.Contains(label));
            if (!labelInUse && settings.GetLabels().Contains(label))
                settings.RemoveLabel(label);
        }

        AssetDatabase.SaveAssets();
        UnityEngine.Debug.Log(
            $"TableData Addressables 동기화 완료: JSON {jsonPaths.Length}개, 이동/추가 {addedOrMoved}개, 제거 {removed}개.");
    }

    private sealed class TableDataAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (importedAssets.Concat(deletedAssets).Concat(movedAssets).Concat(movedFromAssetPaths)
                .Any(IsTableDataJson))
            {
                ScheduleSync();
            }
        }
    }

    private static bool IsTableDataJson(string path)
    {
        return path.StartsWith(TableDataFolder + "/", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase);
    }
}
