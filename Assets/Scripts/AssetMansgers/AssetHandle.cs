using System;
using System.Threading.Tasks;
using UnityEngine;

public class AssetHandle<T> : IAssetHandle where T : UnityEngine.Object
{
    private readonly AssetKey<T> _key;
    private readonly Action<AssetKey> _onRelease;
    private Task<UnityEngine.Object> _loadingTask;
    private T _asset;
    private int _refCount = 1;

    public bool IsDone { get; private set; }
    public bool IsValid => _asset != null;
    public UnityEngine.Object Asset => _asset;
    public T TypedAsset => _asset;
    public event Action<IAssetHandle> OnCompleted;
    public Task<UnityEngine.Object> Task => _loadingTask ?? System.Threading.Tasks.Task.FromResult<UnityEngine.Object>(null);

    public AssetHandle(AssetKey<T> key, Task<T> loadingTask, Action<AssetKey> onRelease)
    {
        _key = key;
        _onRelease = onRelease;

        if (loadingTask != null)
        {
            _loadingTask = loadingTask.ContinueWith(t =>
            {
                if (t.IsCompletedSuccessfully)
                {
                    _asset = t.Result;
                }
                else
                {
                    _asset = null;
                }
                IsDone = true;
                OnCompleted?.Invoke(this);
                return (UnityEngine.Object)_asset;
            });
        }
        else
        {
            _loadingTask = System.Threading.Tasks.Task.FromResult<UnityEngine.Object>(null);
            IsDone = true;
        }
    }

    public void AddRef() => _refCount++;

    public void Dispose()
    {
        _refCount--;
        if (_refCount <= 0)
        {
            _onRelease?.Invoke(_key);
            _asset = null;
        }
    }
}