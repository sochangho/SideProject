using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

[InitializeOnLoad]
internal static class UIAddressablesSync
{
    private const string PrefabRoot = "Assets/AssetBundles/UI";
    private const string GroupName = "UI";
    private static bool _syncScheduled;

    static UIAddressablesSync()
    {
        ScheduleSync();
    }

    [MenuItem("Tools/Addressables/Sync UI Group")]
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

        if (!AssetDatabase.IsValidFolder(PrefabRoot))
            return;

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            UnityEngine.Debug.LogWarning(
                "Addressables Settings were not found. Create the settings from the Addressables Groups window.");
            return;
        }

        string[] prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(IsUiPrefab)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var duplicateAddresses = prefabPaths
            .GroupBy(path => Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateAddresses.Length > 0)
        {
            UnityEngine.Debug.LogError(
                $"UI prefab addresses must be unique. Duplicates: {string.Join(", ", duplicateAddresses)}");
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

        var currentPaths = prefabPaths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var labelsToPrune = new HashSet<string>(StringComparer.Ordinal);
        int addedOrMoved = 0;
        int removed = 0;

        foreach (string path in prefabPaths)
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

            string address = Path.GetFileNameWithoutExtension(path);
            if (!string.Equals(entry.address, address, StringComparison.Ordinal))
            {
                entry.address = address;
                settings.SetDirty(
                    AddressableAssetSettings.ModificationEvent.EntryModified,
                    entry,
                    true,
                    true);
            }

            string[] folderLabels = GetFolderLabels(path);
            foreach (string label in entry.labels.ToArray())
            {
                if (folderLabels.Contains(label, StringComparer.Ordinal))
                    continue;

                labelsToPrune.Add(label);
                entry.SetLabel(label, false);
            }

            foreach (string label in folderLabels)
                entry.SetLabel(label, true);
        }

        foreach (AddressableAssetEntry entry in group.entries.ToList())
        {
            if (!entry.AssetPath.StartsWith(PrefabRoot + "/", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetExtension(entry.AssetPath), ".prefab", StringComparison.OrdinalIgnoreCase) ||
                currentPaths.Contains(entry.AssetPath))
            {
                continue;
            }

            foreach (string label in entry.labels)
                labelsToPrune.Add(label);

            if (settings.RemoveAssetEntry(entry.guid))
                removed++;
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
            $"UI Addressables sync complete: prefabs {prefabPaths.Length}, added/moved {addedOrMoved}, removed {removed}.");
    }

    private static string[] GetFolderLabels(string assetPath)
    {
        string relativePath = assetPath.Substring(PrefabRoot.Length + 1);
        string[] segments = relativePath.Split('/');
        return segments.Take(segments.Length - 1).ToArray();
    }

    private static bool IsUiPrefab(string path)
    {
        return path.StartsWith(PrefabRoot + "/", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(Path.GetExtension(path), ".prefab", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class UiPrefabAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (importedAssets.Concat(deletedAssets).Concat(movedAssets).Concat(movedFromAssetPaths)
                .Any(IsUiPrefab))
            {
                ScheduleSync();
            }
        }
    }
}
