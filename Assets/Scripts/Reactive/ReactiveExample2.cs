using System;
using System.Threading;
using Kamgam.UGUIParticles;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReactiveExample2 : MonoBehaviour
{
    #region Public Fields

    [SerializeField] private ParticleImage particleImage;
    [SerializeField] private TextMeshProUGUI counterText;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button coinButton;

    #endregion

    [SerializeField] private Player player;

    private IDisposable subScription;
    private CancellationTokenSource cts;

    private IDisposable disposable;

    private void Awake()
    {
        counterText.text = "0";
        cts = new CancellationTokenSource();
        cancelButton.onClick.AddListener(() => cts.Cancel());
    }

    // private void Start()
    // {
    //     Observable.FromEvent<int>(
    //         handler => player.OnPlayerDamaged += handler,
    //         handler => player.OnPlayerDamaged -= handler
    //     ).Subscribe(damage => Debug.Log($"Player took {damage} damage!")
    //     ).AddTo(this);
    //
    //     player.CurrentHp.Subscribe(x => Debug.Log("HP:" + x)).AddTo(this);
    //     player.IsDead.Where(isDead => isDead == true).Subscribe(_ => coinButton.enabled = false).AddTo(this);
    //     
    //     // subScription = coinButton.onClick.AsObservable(cts.Token).Subscribe(_ =>
    //     subScription = coinButton.OnClickAsObservable().Subscribe(_ =>
    //     {
    //         player.TakeDamage(99);
    //         particleImage.Play();
    //     });
    // }

    // private void OnDestroy()
    // {
    //     subScription?.Dispose();
    //     cts?.Dispose();
    // }
    //
    // private void Start()
    // {
    //     var d1 = Observable.FromEvent<int>(
    //         handler => player.OnPlayerDamaged += handler,
    //         handler => player.OnPlayerDamaged -= handler
    //     ).Subscribe(damage => Debug.Log($"Player took {damage} damage!")
    //     );
    //     
    //     var d2 = player.CurrentHp.Subscribe(x => Debug.Log("HP:" + x));
    //     var d3 = player.IsDead.Where(isDead => isDead == true).Subscribe(_ => coinButton.enabled = false);
    //     
    //     subScription = coinButton.OnClickAsObservable().Subscribe(_ =>
    //     {
    //         player.TakeDamage(99);
    //         particleImage.Play();
    //     });
    //
    //     disposable = Disposable.Combine(d1, d2, d3, subScription);
    // }
    //
    // private void OnDestroy()
    // {
    //     disposable?.Dispose();
    //     cts?.Dispose();
    // }
    
    // private void Start()
    // {
    //     var d = Disposable.CreateBuilder();
    //     
    //     Observable.FromEvent<int>(
    //         handler => player.OnPlayerDamaged += handler,
    //         handler => player.OnPlayerDamaged -= handler
    //     ).Subscribe(damage => Debug.Log($"Player took {damage} damage!")
    //     ).AddTo(ref d);
    //     
    //     player.CurrentHp.Subscribe(x => Debug.Log("HP:" + x)).AddTo(ref d);
    //     player.IsDead.Where(isDead => isDead == true).Subscribe(_ => coinButton.enabled = false).AddTo(ref d);
    //     
    //     disposable = d.Build();
    //     
    //     subScription = coinButton.OnClickAsObservable().Subscribe(_ =>
    //     {
    //         player.TakeDamage(99);
    //         particleImage.Play();
    //     });
    // }
    //
    // private void OnDestroy()
    // {
    //     disposable?.Dispose();
    //     cts?.Dispose();
    // }

    private DisposableBag d;    // Struct, best for dynamically added items
    
    private void Start()
    {
        player.playerScore.Where(value => value > 0)
            .Subscribe(_ =>
            {
                counterText.text = player.playerScore.Value.ToString();
                // particleImage.Play();
            })
            .AddTo(ref d);
        
        Observable.FromEvent<int>(
            handler => player.OnPlayerDamaged += handler,
            handler => player.OnPlayerDamaged -= handler
        ).Subscribe(damage => Debug.Log($"Player took {damage} damage!")
        ).AddTo(ref d);
        
        player.CurrentHp.Subscribe(x => Debug.Log("HP:" + x)).AddTo(ref d);
        player.IsDead.Where(isDead => isDead == true).Subscribe(_ => coinButton.enabled = false).AddTo(ref d);
        
        subScription = coinButton.OnClickAsObservable().Subscribe(_ =>
        {
            player.TakeDamage(99);
            particleImage.Play();
        });
    }

    private void OnDestroy()
    {
        d.Dispose();
        
        disposable?.Dispose();
        cts?.Dispose();
    }
}