using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class AssetManager : MonoBehaviour, IAssetManager
{
    private static AssetManager _instance;

    [SerializeField] private bool _enableLogging = true;
    [SerializeField] private float _autoUnloadTimeout = 300f;

    private readonly List<IAssetProvider> _providers = new();
    private readonly ConcurrentDictionary<AssetKey, IAssetHandle> _loadedAssets = new();
    private readonly ConcurrentDictionary<AssetKey, Task<UnityEngine.Object>> _loadingTasks = new();
    private readonly LRUCache<AssetKey> _lruCache = new(50);

    public static IAssetManager Instance => _instance;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;

            DontDestroyOnLoad(gameObject);
            InitializeProviders();
        }
    }

    private void InitializeProviders()
    {
        _providers.Add(new ResourcesProvider());
    }

    public async Task<T> LoadAsync<T>(AssetKey<T> key, CancellationToken ct = default)
        where T : UnityEngine.Object
    {
        if (ct.IsCancellationRequested)
        {
            Log($"Loading cancelled before start: {key.Path}");
            return null;
        }

        if (_loadedAssets.TryGetValue(key, out var cachedHandle))
        {
            if (cachedHandle is AssetHandle<T> typedHandle)
            {
                typedHandle.AddRef();
                _lruCache.Touch(key);

                if (typedHandle.IsDone)
                {
                    Log($"Asset from cache: {key.Path}");
                    return typedHandle.TypedAsset;
                }

                await typedHandle.Task;
                return typedHandle.TypedAsset;
            }
        }

        if (_loadingTasks.TryGetValue(key, out var existingTask))
        {
            Log($"Deduplicated loading: {key.Path}");
            try
            {
                var result = await existingTask;
                return result as T;
            }
            catch (Exception e)
            {
                LogError($"Error in deduplicated task for {key.Path}: {e.Message}");
                return null;
            }
        }

        var provider = _providers.FirstOrDefault(p => p.CanLoad(key));

        if (provider == null)
        {
            LogError($"No provider found for asset: {key.Path}");
            return null;
        }

        Log($"Loading with {provider.Name}: {key.Path}");

        var loadingTask = provider.LoadAsync(key, ct);
        _loadingTasks[key] = loadingTask;

        try
        {
            var asset = await loadingTask;

            if (asset == null)
            {
                LogError($"Failed to load asset: {key.Path}");
                _loadingTasks.TryRemove(key, out _);
                return null;
            }

            if (!(asset is T typedAsset))
            {
                LogError($"Type mismatch. Expected {typeof(T)}, got {asset.GetType()}");
                _loadingTasks.TryRemove(key, out _);
                return null;
            }

            var handle = new AssetHandle<T>(key, Task.FromResult(typedAsset), k => OnAssetReleased(k));

            _loadedAssets[key] = handle;
            _lruCache.Add(key);

            Log($"Asset loaded successfully: {key.Path}");
            return typedAsset;
        }
        catch (OperationCanceledException)
        {
            Log($"Loading cancelled: {key.Path}");
            return null;
        }
        catch (Exception e)
        {
            LogError($"Error loading asset {key.Path}: {e.Message}");
            return null;
        }
        finally
        {
            _loadingTasks.TryRemove(key, out _);
        }
    }

    public IAssetHandle LoadAsyncHandle<T>(AssetKey<T> key, CancellationToken ct = default)
        where T : UnityEngine.Object
    {
        var tcs = new TaskCompletionSource<T>();

        _ = LoadAsync(key, ct).ContinueWith(task =>
        {
            if (task.IsCompletedSuccessfully)
                tcs.SetResult(task.Result);
            else if (task.IsCanceled)
                tcs.SetCanceled();
            else
                tcs.SetException(task.Exception);
        }, TaskScheduler.FromCurrentSynchronizationContext());

        var handle = new AssetHandle<T>(key, tcs.Task, k => OnAssetReleased(k));

        return handle;
    }

    public void Release(AssetKey key)
    {
        if (_loadedAssets.TryGetValue(key, out var handle))
            handle.Dispose();
    }

    public void Preload(IEnumerable<AssetKey> keys)
    {
        foreach (var key in keys)
        {
            _ = PreloadAssetInternal(key, CancellationToken.None);
        }
    }

    public void ClearCache()
    {
        Log("Clearing all caches");

        foreach (var handle in _loadedAssets.Values)
        {
            handle.Dispose();
        }

        _loadedAssets.Clear();
        _loadingTasks.Clear();
        _lruCache.Clear();

        foreach (var provider in _providers)
        {
            provider.ClearCache();
        }

        Resources.UnloadUnusedAssets();
    }

    private async Task PreloadAssetInternal(AssetKey key, CancellationToken ct)
    {
        try
        {
            var method = typeof(AssetManager).GetMethod("LoadAsync")
                .MakeGenericMethod(key.AssetType);

            var task = (Task)method.Invoke(this, new object[] { key, ct });
            await task;
        }
        catch (Exception e)
        {
            LogError($"Preload failed for {key.Path}: {e.Message}");
        }
    }

    private void OnAssetReleased(AssetKey key)
    {
        if (_loadedAssets.TryRemove(key, out var handle))
        {
            _lruCache.Remove(key);

            var provider = _providers.FirstOrDefault(p => p.CanLoad(key));
            provider?.Unload(key);

            Log($"Asset released: {key.Path}");
        }
    }

    private void Log(string message)
    {
        if (_enableLogging)
            Debug.Log($"AssetManager: {message}");
    }

    private void LogError(string message)
    {
        Debug.LogError($"AssetManager: {message}");
    }

    private void Update()
    {
        var currentTime = Time.time;
        var oldKeys = _lruCache.GetOldKeys(currentTime - _autoUnloadTimeout);

        foreach (var key in oldKeys)
        {
            Log($"Auto-unloading due to timeout: {key.Path}");
            Release(key);
        }
    }
}