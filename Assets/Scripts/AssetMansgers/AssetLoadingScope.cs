using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class AssetLoadingScope : IDisposable
{
    private readonly List<IAssetHandle> _handles = new();

    public async Task<T> LoadAsync<T>(AssetKey<T> key, CancellationToken ct = default)
        where T : UnityEngine.Object
    {
        var handle = AssetManager.Instance.LoadAsyncHandle(key, ct);
        _handles.Add(handle);

        await handle.Task;
        return handle.Asset as T;
    }

    public void Dispose()
    {
        foreach (var handle in _handles)
        {
            handle.Dispose();
        }
        _handles.Clear();
    }
}