using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class ResourcesProvider : IAssetProvider
{
    public string Name => "Resources";

    public bool CanLoad(AssetKey key)
    {
        return true;
    }

    public async Task<UnityEngine.Object> LoadAsync(AssetKey key, CancellationToken ct)
    {
        return await Task.Run(() =>
        {
            if (ct.IsCancellationRequested)
                return null;

            return Resources.Load(key.Path, key.AssetType);
        });
    }

    public UnityEngine.Object LoadSync(AssetKey key)
    {
        return Resources.Load(key.Path, key.AssetType);
    }

    public void Unload(AssetKey key)
    {
        var asset = LoadSync(key);

        if (asset != null)
            Resources.UnloadAsset(asset);
    }

    public void ClearCache()
    {
        Resources.UnloadUnusedAssets();
    }
}