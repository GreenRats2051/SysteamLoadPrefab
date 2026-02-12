using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

//Анастасия этот скрипт просто пример
public class GameController : MonoBehaviour
{
    [SerializeField] private AssetReference<Sprite> _heroIconRef;
    [SerializeField] private Image _iconImage;

    private CancellationTokenSource _cts;
    private IAssetHandle _iconHandle;

    private async void Start()
    {
        var heroIconKey = new AssetKey<Sprite>("Sprites/HeroIcon");
        await LoadAndDisplayIcon(heroIconKey);

        if (_heroIconRef != null)
            await LoadAndDisplayIcon(_heroIconRef.GetKey() as AssetKey<Sprite>);
    }

    private async Task LoadAndDisplayIcon(AssetKey<Sprite> iconKey)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        using var scope = new AssetLoadingScope();

        try
        {
            var sprite = await AssetManager.Instance.LoadAsync<Sprite>( iconKey, _cts.Token);

            if (sprite != null && _iconImage != null)
                _iconImage.sprite = sprite;
        }
        catch (TaskCanceledException)
        {

        }
    }

    private void OnDestroy()
    {
        _cts?.Cancel();
        _cts?.Dispose();

        if (_iconHandle != null)
            _iconHandle.Dispose();
    }
}