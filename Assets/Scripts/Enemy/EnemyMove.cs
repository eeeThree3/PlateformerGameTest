using UnityEngine;

public class EnemyMove : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private EnemyStat enemyStat;

    [Header("Move Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float detectRange = 4f;
    [SerializeField] private float attackRange = 1f;

    private Rigidbody2D rigid;
    private int patrolMove;
    private bool isChasing;

    void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
        if (enemyStat == null) enemyStat = GetComponent<EnemyStat>();
        FindPlayer();
        Invoke(nameof(Think), 5f);
    }

    void FixedUpdate()
    {
        if (enemyStat != null && enemyStat.IsDead)
        {
            rigid.linearVelocity = new Vector2(0f, rigid.linearVelocity.y);
            return;
        }

        int moveDir = patrolMove;
        isChasing = false;

        if (playerTransform == null)
            FindPlayer();

        if (playerTransform != null)
        {
            float distance = Vector2.Distance(transform.position, playerTransform.position);

            if (distance <= detectRange)
            {
                isChasing = true;
                int playerDirection = playerTransform.position.x > transform.position.x ? 1 : -1;
                FlipTowards(playerDirection);

                if (distance > attackRange)
                {
                    moveDir = playerDirection;
                }
                else
                {
                    moveDir = 0;
                }
            }
        }

        rigid.linearVelocity = new Vector2(moveDir * moveSpeed, rigid.linearVelocity.y);

        if (moveDir != 0)
        {
            FlipTowards(moveDir);
        }

        if (!isChasing)
        {
            Vector2 frontVec = new Vector2(rigid.position.x + moveDir, rigid.position.y);
            Debug.DrawRay(frontVec, Vector3.down, Color.green);
            RaycastHit2D rayHit = Physics2D.Raycast(frontVec, Vector3.down, 1f, LayerMask.GetMask("Ground"));
            if (rayHit.collider == null)
            {
                patrolMove *= -1;
            }
        }
    }

    private void FlipTowards(int moveDir)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (moveDir > 0 ? 1 : -1);
        transform.localScale = scale;
    }

    private void FindPlayer()
    {
        PlayerStat playerStat = PlayerStat.FindAnyInScene();
        if (playerStat != null)
            playerTransform = playerStat.transform;
    }

    void Think()
    {
        if (!isChasing)
        {
            patrolMove = Random.Range(-1, 2);
        }
        Invoke(nameof(Think), 5f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}