using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EnemyAnimator : MonoBehaviour
{
    [SerializeField] private Animator anim;
    [SerializeField] private EnemyStat enemyStat;
    [SerializeField] private EnemyAttack enemyAttack;
    [SerializeField] private Collider2D bodyCollider;

    private void Awake()
    {
        if (anim == null) anim = GetComponent<Animator>();
        if (enemyStat == null) enemyStat = GetComponent<EnemyStat>();
        if (enemyAttack == null) enemyAttack = GetComponent<EnemyAttack>();
    }

    private void OnEnable()
    {
        if (enemyStat != null)
        {
            enemyStat.OnDamaged += HandleDamaged;
            enemyStat.OnDeath += HandleDeath;
        }

        if (enemyAttack != null)
        {
            enemyAttack.OnAttackTriggered += HandleAttackTriggered;
        }
    }

    private void OnDisable()
    {
        if (enemyStat != null)
        {
            enemyStat.OnDamaged -= HandleDamaged;
            enemyStat.OnDeath -= HandleDeath;
        }

        if (enemyAttack != null)
        {
            enemyAttack.OnAttackTriggered -= HandleAttackTriggered;
        }
    }

    private void HandleDamaged()
    {
        anim.SetTrigger("Hit");
    }

    private void HandleDeath()
    {
        anim.SetTrigger("Death");

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }
    }

    private void HandleAttackTriggered()
    {
        anim.SetTrigger("Attack");
    }
}