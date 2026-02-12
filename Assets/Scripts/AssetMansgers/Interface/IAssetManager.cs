using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public interface IAssetManager
{
    Task<T> LoadAsync<T>(AssetKey<T> key, CancellationToken ct = default) where T : UnityEngine.Object;
    IAssetHandle LoadAsyncHandle<T>(AssetKey<T> key, CancellationToken ct = default) where T : UnityEngine.Object;
    void Release(AssetKey key);
    void Preload(IEnumerable<AssetKey> keys);
    void ClearCache();
}