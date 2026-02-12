using System;
using System.Threading.Tasks;

public interface IAssetHandle : IDisposable
{
    bool IsDone { get; }
    bool IsValid { get; }
    UnityEngine.Object Asset { get; }
    event Action<IAssetHandle> OnCompleted;
    Task<UnityEngine.Object> Task { get; }
}