using Kamgam.UGUIParticles;
using System;
using System.Collections;
using UnityEngine;
using R3;

public class ReactiveExample : MonoBehaviour
{
    #region Public Fields
    
    [SerializeField] private ParticleImage particleImage;

    #endregion

    private IDisposable clickSubscription;
    
    private void Awake()
    {
        
    }

    private void Start()
    {
        clickSubscription = Observable.EveryUpdate()
            .Where(_ => Input.GetMouseButtonDown(0))
            .TimeInterval()
            .Chunk(2, 1)
            .Where(clicks => clicks[1].Interval.TotalSeconds <= 2)
            .ThrottleFirst(TimeSpan.FromSeconds(2))
            .Subscribe(_ =>
            {
                Debug.Log("Two clicks within 2 seconds detected!");
                particleImage.Play();
            });
    }
    
    private void OnDestroy()
    {
        clickSubscription?.Dispose();
    }
}
