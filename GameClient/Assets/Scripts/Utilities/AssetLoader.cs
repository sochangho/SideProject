using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UniRx;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;

namespace Utilities
{
    /// <summary>
    /// Loads Addressable assets and keeps their handles alive until explicitly released.
    /// Calls that request the same address and type share one Addressables operation.
    /// </summary>
    public static class AssetLoader
    {
        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<string, AsyncOperationHandle> AssetHandles =
            new Dictionary<string, AsyncOperationHandle>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Task<UnityEngine.Object>> AssetLoads =
            new Dictionary<string, Task<UnityEngine.Object>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> AtlasSprites =
            new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly Dictionary<int, AsyncOperationHandle<GameObject>> InstanceHandles =
            new Dictionary<int, AsyncOperationHandle<GameObject>>();

        public static int CachedAssetCount
        {
            get { lock (SyncRoot) return AssetHandles.Count; }
        }

        public static int InstantiatedObjectCount
        {
            get { lock (SyncRoot) return InstanceHandles.Count; }
        }

        /// <summary>Loads and caches an Addressable asset. Subscribe to start or join the load.</summary>
        public static IObservable<T> LoadAssetAsync<T>(string address) where T : UnityEngine.Object
        {
            return Observable.Defer(() => ObserveTask(() => LoadAssetTaskAsync<T>(address)));
        }

        public static IObservable<SpriteAtlas> LoadAtlasAsync(string address)
        {
            return LoadAssetAsync<SpriteAtlas>(address);
        }

        /// <summary>Loads a Sprite that has its own Addressables address.</summary>
        public static IObservable<Sprite> LoadSpriteAsync(string address)
        {
            return LoadAssetAsync<Sprite>(address);
        }

        /// <summary>Loads an atlas and returns one of its named sprites.</summary>
        public static IObservable<Sprite> LoadSpriteFromAtlasAsync(string atlasAddress, string spriteName)
        {
            return Observable.Defer(() => ObserveTask(
                () => LoadSpriteFromAtlasTaskAsync(atlasAddress, spriteName)));
        }

        /// <summary>Loads and caches a prefab asset. Use InstantiateAsync to create a managed instance.</summary>
        public static IObservable<GameObject> LoadGameObjectAsync(string address)
        {
            return LoadAssetAsync<GameObject>(address);
        }

        /// <summary>Creates an Addressables instance and retains its instance handle for ReleaseInstance.</summary>
        public static IObservable<GameObject> InstantiateAsync(string address, Transform parent = null)
        {
            return Observable.Defer(() => ObserveTask(() => InstantiateTaskAsync(address, parent)));
        }

        public static bool TryGetAsset<T>(string address, out T asset) where T : UnityEngine.Object
        {
            asset = null;
            if (string.IsNullOrWhiteSpace(address))
                return false;

            string cacheKey = MakeCacheKey<T>(address);
            lock (SyncRoot)
            {
                if (!AssetHandles.TryGetValue(cacheKey, out AsyncOperationHandle handle) ||
                    !handle.IsValid() || !handle.IsDone || handle.Status != AsyncOperationStatus.Succeeded)
                    return false;

                asset = handle.Result as T;
                return asset != null;
            }
        }

        public static void ReleaseAsset<T>(string address) where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(address))
                return;

            string cacheKey = MakeCacheKey<T>(address);
            AsyncOperationHandle handle;
            lock (SyncRoot)
            {
                if (!AssetHandles.TryGetValue(cacheKey, out handle))
                    return;

                AssetHandles.Remove(cacheKey);
                AssetLoads.Remove(cacheKey);

                if (typeof(T) == typeof(SpriteAtlas))
                    RemoveAtlasSprites(address);
            }

            if (handle.IsValid())
                Addressables.Release(handle);
        }

        public static void ReleaseInstance(GameObject instance)
        {
            if (instance == null)
                return;

            AsyncOperationHandle<GameObject> handle;
            lock (SyncRoot)
            {
                if (!InstanceHandles.TryGetValue(instance.GetInstanceID(), out handle))
                    return;

                InstanceHandles.Remove(instance.GetInstanceID());
            }

            if (handle.IsValid())
                Addressables.ReleaseInstance(handle);
        }

        /// <summary>Releases every asset handle and every instance created by this loader.</summary>
        public static void ReleaseAll()
        {
            List<AsyncOperationHandle> assets;
            List<AsyncOperationHandle<GameObject>> instances;

            lock (SyncRoot)
            {
                assets = new List<AsyncOperationHandle>(AssetHandles.Values);
                instances = new List<AsyncOperationHandle<GameObject>>(InstanceHandles.Values);
                AssetHandles.Clear();
                AssetLoads.Clear();
                AtlasSprites.Clear();
                InstanceHandles.Clear();
            }

            foreach (AsyncOperationHandle handle in assets)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }

            foreach (AsyncOperationHandle<GameObject> handle in instances)
            {
                if (handle.IsValid())
                    Addressables.ReleaseInstance(handle);
            }
        }

        private static Task<T> LoadAssetTaskAsync<T>(string address) where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("An Addressables address is required.", nameof(address));

            string cacheKey = MakeCacheKey<T>(address);
            Task<UnityEngine.Object> sharedLoad;

            lock (SyncRoot)
            {
                if (AssetHandles.TryGetValue(cacheKey, out AsyncOperationHandle existingHandle) &&
                    existingHandle.IsValid())
                {
                    if (AssetLoads.TryGetValue(cacheKey, out sharedLoad))
                        return CastAssetTask<T>(sharedLoad, address);

                    if (existingHandle.IsDone && existingHandle.Status == AsyncOperationStatus.Succeeded)
                        return Task.FromResult(existingHandle.Result as T);
                }

                var handle = Addressables.LoadAssetAsync<T>(address);
                var completion = new TaskCompletionSource<UnityEngine.Object>(
                    TaskCreationOptions.RunContinuationsAsynchronously);
                AssetHandles[cacheKey] = handle;
                sharedLoad = completion.Task;
                AssetLoads[cacheKey] = sharedLoad;

                handle.Completed += operation => CompleteAssetLoad(cacheKey, address, operation, completion);
            }

            return CastAssetTask<T>(sharedLoad, address);
        }

        private static async Task<T> CastAssetTask<T>(Task<UnityEngine.Object> load, string address)
            where T : UnityEngine.Object
        {
            UnityEngine.Object result = await load;
            if (result is T typedAsset && typedAsset != null)
                return typedAsset;

            throw new InvalidOperationException(
                $"Addressable '{address}' did not load an asset of type {typeof(T).Name}.");
        }

        private static void CompleteAssetLoad(
            string cacheKey,
            string address,
            AsyncOperationHandle operation,
            TaskCompletionSource<UnityEngine.Object> completion)
        {
            if (operation.Status == AsyncOperationStatus.Succeeded &&
                operation.Result is UnityEngine.Object result && result != null)
            {
                completion.TrySetResult(result);
                return;
            }

            Exception reason = operation.OperationException ??
                new InvalidOperationException("The Addressables operation did not return an asset.");

            lock (SyncRoot)
            {
                if (AssetHandles.TryGetValue(cacheKey, out AsyncOperationHandle cached) && cached.Equals(operation))
                {
                    AssetHandles.Remove(cacheKey);
                    AssetLoads.Remove(cacheKey);
                }
            }

            if (operation.IsValid())
                Addressables.Release(operation);

            completion.TrySetException(new InvalidOperationException(
                $"Could not load Addressable '{address}'.", reason));
        }

        private static async Task<Sprite> LoadSpriteFromAtlasTaskAsync(string atlasAddress, string spriteName)
        {
            if (string.IsNullOrWhiteSpace(spriteName))
                throw new ArgumentException("A sprite name is required.", nameof(spriteName));

            string spriteCacheKey = atlasAddress + "\0" + spriteName;
            lock (SyncRoot)
            {
                if (AtlasSprites.TryGetValue(spriteCacheKey, out Sprite cachedSprite) && cachedSprite != null)
                    return cachedSprite;
            }

            SpriteAtlas atlas = await LoadAssetTaskAsync<SpriteAtlas>(atlasAddress);
            Sprite sprite = atlas.GetSprite(spriteName);
            if (sprite == null)
                throw new KeyNotFoundException(
                    $"Sprite '{spriteName}' was not found in Addressable atlas '{atlasAddress}'.");

            lock (SyncRoot)
                AtlasSprites[spriteCacheKey] = sprite;

            return sprite;
        }

        private static async Task<GameObject> InstantiateTaskAsync(string address, Transform parent)
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("An Addressables address is required.", nameof(address));

            AsyncOperationHandle<GameObject> handle = Addressables.InstantiateAsync(address, parent);
            try
            {
                await handle.Task;
                if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
                {
                    Exception reason = handle.OperationException ??
                        new InvalidOperationException("The Addressables operation did not create a GameObject.");
                    throw new InvalidOperationException($"Could not instantiate Addressable '{address}'.", reason);
                }

                lock (SyncRoot)
                    InstanceHandles[handle.Result.GetInstanceID()] = handle;

                return handle.Result;
            }
            catch
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
                throw;
            }
        }

        private static void RemoveAtlasSprites(string atlasAddress)
        {
            string prefix = atlasAddress + "\0";
            var keysToRemove = new List<string>();
            foreach (string key in AtlasSprites.Keys)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                    keysToRemove.Add(key);
            }

            foreach (string key in keysToRemove)
                AtlasSprites.Remove(key);
        }

        private static string MakeCacheKey<T>(string address)
        {
            return typeof(T).AssemblyQualifiedName + "\0" + address;
        }

        private static IObservable<T> ObserveTask<T>(Func<Task<T>> taskFactory)
        {
            return Observable.FromCoroutine<T>(observer => ObserveTaskCoroutine(taskFactory, observer));
        }

        private static IEnumerator ObserveTaskCoroutine<T>(
            Func<Task<T>> taskFactory,
            IObserver<T> observer)
        {
            Task<T> task;
            try
            {
                task = taskFactory();
            }
            catch (Exception exception)
            {
                observer.OnError(exception);
                yield break;
            }

            while (!task.IsCompleted)
                yield return null;

            if (task.IsCanceled)
            {
                observer.OnError(new TaskCanceledException(task));
                yield break;
            }

            if (task.IsFaulted)
            {
                Exception exception = task.Exception?.InnerException ?? task.Exception;
                observer.OnError(exception ?? new InvalidOperationException("Addressables load failed."));
                yield break;
            }

            observer.OnNext(task.Result);
            observer.OnCompleted();
        }
    }
}
