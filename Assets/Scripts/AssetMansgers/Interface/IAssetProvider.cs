using System;
using System.Threading;
using System.Threading.Tasks;

public interface IAssetProvider
{
    string Name { get; }
    bool CanLoad(AssetKey key);
    Task<UnityEngine.Object> LoadAsync(AssetKey key, CancellationToken ct);
    UnityEngine.Object LoadSync(AssetKey key);
    void Unload(AssetKey key);
    void ClearCache();
}