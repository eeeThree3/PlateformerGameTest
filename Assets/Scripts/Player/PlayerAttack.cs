using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private PlayerAnimator playerAnimator;
    [SerializeField] private PlayerDash playerDash;
    [SerializeField] private PlayerStat playerStat;

    [Header("Combo Settings")]
    [SerializeField] private float comboResetTime = 1.0f;
    [SerializeField] private int maxCombo = 3;
    [SerializeField] private float attackMoveSpeed = 0.5f;
    [SerializeField] private float interAttackPause = 0.1f;

    [Header("Attack Hit")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 0.6f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private HitEffect hitEffect;

    private Vector3 attackPointLocalPos;
    private SpriteRenderer spriteRenderer;
    private bool facingRight = true;
    private bool pendingFacingRight = true;
    private bool hasPendingFacingDirection;
    private int attackDirection = 1;

    public event Action<int> OnAttackTriggered;
    public bool IsAttacking => isAttacking;
    public int AttackDirection => attackDirection;
    public float AttackMoveSpeed => attackMoveSpeed;

    private int comboStep = 0;
    private bool isAttacking = false;
    private bool comboWindowOpen = false;
    private bool queuedInput = false;
    private Coroutine comboResetRoutine;
    private Coroutine attackRecoveryRoutine;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (attackPoint != null)
        {
            attackPointLocalPos = attackPoint.localPosition;
        }
    }
    
    private void OnEnable()
{
     Debug.Log("[PlayerAttack] OnEnable - subscribing");
    Debug.Log("[PlayerAttack] OnEnable called");
    inputHandler.OnAttackInput += HandleAttackInput;
    inputHandler.MoveInputChanged += HandleMoveInputChanged;
    inputHandler.JumpPressed += HandleActionInput;
    inputHandler.DashPressed += HandleActionInput;
    Debug.Log("[PlayerAttack] MoveInputChanged subscribed");
    playerAnimator.OnComboWindowOpen += HandleComboWindowOpen;
    playerAnimator.OnAttackAnimationEnd += HandleAttackAnimationEnd;
}

    private void OnDisable()
    {
        inputHandler.OnAttackInput -= HandleAttackInput;
        inputHandler.MoveInputChanged -= HandleMoveInputChanged;
        inputHandler.JumpPressed -= HandleActionInput;
        inputHandler.DashPressed -= HandleActionInput;
        playerAnimator.OnComboWindowOpen -= HandleComboWindowOpen;
        playerAnimator.OnAttackAnimationEnd -= HandleAttackAnimationEnd;
    }

    private void HandleAttackInput()
    {
        if (playerDash != null && playerDash.IsDashing)
        {
            return;
        }
        
        if (!isAttacking && attackRecoveryRoutine == null)
        {
            StartAttack();
        }
        else if (isAttacking && comboWindowOpen || attackRecoveryRoutine != null)
        {
            queuedInput = true;
        }
    }

    private void StartAttack()
    {
        if (comboResetRoutine != null)
            StopCoroutine(comboResetRoutine);

        if (inputHandler != null && Mathf.Abs(inputHandler.MoveInput.x) > 0.01f)
        {
            pendingFacingRight = inputHandler.MoveInput.x > 0f;
            hasPendingFacingDirection = true;
        }

        if (hasPendingFacingDirection)
        {
            ApplyFacingDirection(pendingFacingRight);
            hasPendingFacingDirection = false;
        }

        isAttacking = true;
        comboWindowOpen = false;
        queuedInput = false;

        comboStep = (comboStep % maxCombo) + 1;
        attackDirection = facingRight ? 1 : -1;

        OnAttackTriggered?.Invoke(comboStep);
    }

    private void HandleComboWindowOpen()
    {
        comboWindowOpen = true;
    }

    private void HandleAttackAnimationEnd()
    {
        isAttacking = false;
        comboWindowOpen = false;
        attackRecoveryRoutine = StartCoroutine(AttackRecovery());
    }

    private IEnumerator AttackRecovery()
    {
        yield return new WaitForSeconds(interAttackPause);
        attackRecoveryRoutine = null;

        if (queuedInput)
        {
            queuedInput = false;
            StartAttack();
        }
        else
        {
            comboResetRoutine = StartCoroutine(ComboResetTimer());
        }
    }

    private IEnumerator ComboResetTimer()
    {
        yield return new WaitForSeconds(comboResetTime);
        comboStep = 0;
    }

    public void DealDamage()
{
    if (attackPoint == null)
    {
        Debug.LogWarning("[Attack] attackPoint가 연결 안 됨");
        return;
    }

    Debug.Log("[Attack] DealDamage called");
    Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayer);
    Debug.Log($"[Attack] DealDamage called, hits={hits.Length}");
    HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

    int damage = playerStat != null ? playerStat.AttackPower : 10;

    if (comboStep == 3)
    {
        damage = Mathf.RoundToInt(damage * 1.5f);
    }

    foreach (Collider2D hit in hits)
    {
        IDamageable damageable = hit.GetComponentInParent<IDamageable>();
        if (DamageUtility.TryApplyDamage(damageable, damage, damagedTargets))
        {
            if (hitEffect != null)
                hitEffect.SpawnAt(hit.bounds.center);
        }
    }
}

private void OnDrawGizmosSelected()
{
    if (attackPoint == null) return;
    Gizmos.color = Color.red;
    Gizmos.DrawWireSphere(attackPoint.position, attackRange);
}

private void HandleMoveInputChanged(Vector2 moveInput)
{
    if (attackRecoveryRoutine != null && moveInput.sqrMagnitude > 0.01f)
    {
        queuedInput = false;
    }

    if (moveInput.x == 0f) return;

    bool shouldFaceRight = moveInput.x > 0f;
    if (isAttacking)
    {
        pendingFacingRight = shouldFaceRight;
        hasPendingFacingDirection = true;
        return;
    }

    ApplyFacingDirection(shouldFaceRight);
}

private void HandleActionInput()
{
    if (attackRecoveryRoutine != null)
    {
        queuedInput = false;
    }
}

private void ApplyFacingDirection(bool shouldFaceRight)
{
    if (shouldFaceRight == facingRight) return;

    facingRight = shouldFaceRight;

    if (attackPoint != null)
    {
        Vector3 pos = attackPointLocalPos;
        pos.x = facingRight ? Mathf.Abs(pos.x) : -Mathf.Abs(pos.x);
        attackPoint.localPosition = pos;
    }

    if (spriteRenderer != null)
        spriteRenderer.flipX = !facingRight;

    Debug.Log($"[Attack] facingRight={facingRight}");
}
}