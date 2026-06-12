using System;
using R3;
using R3.Triggers;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    [SerializeField] private ParticleSystem collectedVFX;
    [SerializeField] private AudioClip collectedSFX;

    private void Start()
    {
        this.OnCollisionEnterAsObservable()
            .Subscribe(_ =>
            {
                Instantiate(collectedVFX, transform.position, Quaternion.identity).Play();
                AudioSource.PlayClipAtPoint(collectedSFX, transform.position);
                Destroy(gameObject);
            })
            .AddTo(this);
    }
}