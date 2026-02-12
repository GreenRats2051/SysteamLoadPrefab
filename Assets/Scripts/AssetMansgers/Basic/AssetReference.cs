using UnityEngine;
using System;

public abstract class AssetReference : ScriptableObject
{
    public abstract AssetKey GetKey();
    public abstract Type GetAssetType();
}

public class AssetReference<T> : AssetReference where T : UnityEngine.Object
{
    [SerializeField] private string assetPath;

    public override AssetKey GetKey() => new AssetKey<T>(assetPath);
    public override Type GetAssetType() => typeof(T);
}