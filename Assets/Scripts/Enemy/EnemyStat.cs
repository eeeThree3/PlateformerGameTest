using System;
using UnityEngine;

public class EnemyStat : MonoBehaviour, IDamageable
{
    [Header("Base Stats")]
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float defense = 0f;
    [SerializeField] private float knockbackResistance = 0f;
    [SerializeField] private float deathAnimationDuration = 1f;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDeath;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (IsDead) return;

        float finalDamage = Mathf.Max(0f, damage - defense);
        CurrentHealth -= finalDamage;
        CurrentHealth = Mathf.Max(0f, CurrentHealth);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke();

        Debug.Log($"[{gameObject.name}] took {finalDamage} damage. HP: {CurrentHealth}/{maxHealth}");

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    public void TakeDamage(float damage, Vector2 knockback, Rigidbody2D targetRb)
    {
        TakeDamage(damage);

        if (targetRb != null && knockbackResistance < 1f)
        {
            targetRb.linearVelocity = Vector2.zero;
            targetRb.AddForce(knockback * (1f - knockbackResistance), ForceMode2D.Impulse);
        }
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        OnDeath?.Invoke();
        Debug.Log($"[{gameObject.name}] died");

        Destroy(gameObject, deathAnimationDuration);
    }
}