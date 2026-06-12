using System;
using R3;
using R3.Triggers;
using UnityEngine;

public class Player : MonoBehaviour
{
    public event Action<int> OnPlayerDamaged;

    public SerializableReactiveProperty<int> playerScore = new(0);

    public int maxHp = 150;
    
    public ReactiveProperty<int> CurrentHp { get; private set; }
    public ReactiveProperty<bool> IsDead { get; private set; }

    private void Start()
    {
        CurrentHp = new ReactiveProperty<int>(maxHp);
        IsDead = new ReactiveProperty<bool>(false);

        CurrentHp.Subscribe(hp => IsDead.Value = hp <= 0).AddTo(this);
        this.OnCollisionEnterAsObservable()
            .Where(collision => collision.gameObject.CompareTag("Reward"))
            .Do(collision => Debug.Log("Collision detected with Reward!"))
            .Select(collision => collision.contacts[0].point)
            .Subscribe(collisionPoint =>
            {
                Debug.Log($"Processed collision at point: {collisionPoint}");
                playerScore.Value += 10;
            }).AddTo(this);

        playerScore.Subscribe(score => Debug.Log($"Player Score: {score}")).AddTo(this);
    }

    public void TakeDamage(int damage)
    {
        OnPlayerDamaged?.Invoke(damage);

        CurrentHp.Value = Mathf.Max(0, CurrentHp.Value - damage);
    }
}