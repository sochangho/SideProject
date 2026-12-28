using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UISystem
{
    /// <summary>
    /// Loads UI prefabs from Addressables using the UI view type name as the address.
    /// </summary>
    [CreateAssetMenu(
        fileName = "UIAddressablePrefabProvider",
        menuName = "UI System/UI Addressable Prefab Provider")]
    public sealed class UIAddressablePrefabProvider : ScriptableObject, IUIPrefabProvider
    {
        [NonSerialized]
        private Dictionary<string, AsyncOperationHandle<GameObject>> _handles;

        private Dictionary<string, AsyncOperationHandle<GameObject>> Handles =>
            _handles ??= new Dictionary<string, AsyncOperationHandle<GameObject>>(StringComparer.Ordinal);

        public Awaitable<GameObject> LoadPrefabAsync(
            Type viewType,
            CancellationToken cancellationToken = default)
        {
            var completion = new AwaitableCompletionSource<GameObject>();
            if (viewType == null)
            {
                completion.SetException(new ArgumentNullException(nameof(viewType)));
                return completion.Awaitable;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                completion.SetCanceled();
                return completion.Awaitable;
            }

            string address = viewType.Name;
            AsyncOperationHandle<GameObject> handle = GetOrStartLoad(address);
            if (handle.IsDone)
            {
                CompleteRequest(address, handle, cancellationToken, completion, default);
                return completion.Awaitable;
            }

            SynchronizationContext synchronizationContext = SynchronizationContext.Current;
            CancellationTokenRegistration cancellationRegistration = cancellationToken.Register(() =>
            {
                if (synchronizationContext == null)
                    completion.TrySetCanceled();
                else
                    synchronizationContext.Post(_ => completion.TrySetCanceled(), null);
            });

            handle.Completed += operation =>
                CompleteRequest(address, operation, cancellationToken, completion, cancellationRegistration);

            return completion.Awaitable;
        }

        private void CompleteRequest(
            string address,
            AsyncOperationHandle<GameObject> operation,
            CancellationToken cancellationToken,
            AwaitableCompletionSource<GameObject> completion,
            CancellationTokenRegistration cancellationRegistration)
        {
            cancellationRegistration.Dispose();

            if (operation.Status != AsyncOperationStatus.Succeeded || operation.Result == null)
            {
                Exception reason = operation.OperationException ??
                    new InvalidOperationException("The loaded Addressable did not contain a prefab.");
                ReleaseHandle(address, operation);
                completion.TrySetException(new InvalidOperationException(
                    $"[UISystem] Could not load UI prefab Addressable '{address}'.",
                    reason));
                return;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                completion.TrySetCanceled();
                return;
            }

            completion.TrySetResult(operation.Result);
        }

        public void ReleaseAll()
        {
            if (_handles == null)
                return;

            foreach (AsyncOperationHandle<GameObject> handle in _handles.Values)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }

            _handles.Clear();
        }

        private AsyncOperationHandle<GameObject> GetOrStartLoad(string address)
        {
            if (Handles.TryGetValue(address, out AsyncOperationHandle<GameObject> handle) && handle.IsValid())
                return handle;

            handle = Addressables.LoadAssetAsync<GameObject>(address);
            Handles[address] = handle;
            return handle;
        }

        private void ReleaseHandle(string address, AsyncOperationHandle<GameObject> handle)
        {
            if (Handles.TryGetValue(address, out AsyncOperationHandle<GameObject> cached) && cached.Equals(handle))
                Handles.Remove(address);

            if (handle.IsValid())
                Addressables.Release(handle);
        }
    }
}
