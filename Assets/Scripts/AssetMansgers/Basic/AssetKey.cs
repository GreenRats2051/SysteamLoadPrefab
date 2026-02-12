using System;
using UnityEngine;

public abstract class AssetKey : IEquatable<AssetKey>
{
    public readonly string Path;
    public readonly Type AssetType;

    protected AssetKey(string path, Type assetType)
    {
        Path = path;
        AssetType = assetType;
    }

    public abstract object ParseResult(object loadedAsset);

    public override bool Equals(object obj) =>
        obj is AssetKey other && Equals(other);

    public bool Equals(AssetKey other) =>
        Path == other?.Path && AssetType == other.AssetType;

    public override int GetHashCode() =>
        HashCode.Combine(Path, AssetType);
}

public class AssetKey<T> : AssetKey where T : UnityEngine.Object
{
    public AssetKey(string path) : base(path, typeof(T)) { }

    public override object ParseResult(object loadedAsset) =>
        loadedAsset as T;

    public T ParseResultTyped(object loadedAsset) =>
        loadedAsset as T;
}