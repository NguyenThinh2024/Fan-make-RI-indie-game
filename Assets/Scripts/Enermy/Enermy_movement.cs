using UnityEngine;
using Enemy_SO_Model;
using UnityEngine.XR;
using Unity.VisualScripting;
using Player_Model;

public class Enermy_movement : MonoBehaviour
{
    private Rigidbody2D rb;
    public Transform player;
    public Enemy_SO enemyData;
    private int facingDirection = -1;
    public float attackCooldown;
    private float attackCooldownTimer;
    public Transform detectionPoint;
    public LayerMask playerLayer;
    private Animator anim;
    private EnemyState currentState;
    private float attackRange;
    private float detectRange;
    private Enermy_health enermyHealth;
    private PlayerData playerData;
    
    private bool hasHowledThisPhase = false;
    private bool hasSpawnedForThisHowl = false;
    private Enermy_howl enermyHowl;
    
    // Escape variables
    private Camera mainCamera;
    private bool hasStartedEscape = false;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        enermyHealth = GetComponent<Enermy_health>();
        enermyHowl = GetComponent<Enermy_howl>();
        mainCamera = Camera.main;

        if (enemyData != null)
        {
            attackRange = enemyData.attackRange;
            detectRange = enemyData.detectRange;
        }
        ChangeState(EnemyState.Idle);
    }

    void Update()
    {
        checkedForPlayer();
        if (currentState != EnemyState.Knockback)
        {
            if (attackCooldownTimer > 0)
            {
                attackCooldownTimer -= Time.deltaTime;
                if (attackCooldownTimer <= 0)
                {
                    rb.linearVelocity = Vector2.zero;
                }
            }
            if (currentState == EnemyState.Chasing)
            {
                Chase();
            }
            else if (currentState == EnemyState.Attacking)
            {
                rb.linearVelocity = Vector2.zero;

                AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName("Attack 01") && stateInfo.normalizedTime >= 1f)
                {
                    ChangeState(EnemyState.Idle);
                }
            }
            else if (currentState == EnemyState.Howl)
            {
                rb.linearVelocity = Vector2.zero;

                AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName("Howl"))
                {
                    if (!hasSpawnedForThisHowl)
                    {
                        hasSpawnedForThisHowl = true;
                        if (enermyHowl != null)
                        {
                            enermyHowl.SpawnEnemies();
                        }
                    }
                    if (stateInfo.normalizedTime >= 1f)
                    {
                        hasHowledThisPhase = true;  // Mark as howled after animation completes
                        ChangeState(EnemyState.Idle);
                    }
                }
            }
            else if (currentState == EnemyState.Away)
            {
                Escape();
                CheckIfOutOfCamera();
            }
        }
    }
    private void Chase()
    {
        if (player.position.x > transform.position.x && facingDirection == -1 ||
            player.position.x < transform.position.x && facingDirection == 1)
        {
            Flip();
        }
        Vector2 direction = (player.position - transform.position).normalized;
        rb.linearVelocity = direction * enemyData.stats.speed * 2;
    }

    private void Escape()
    {
        if (player == null) return;

        Vector2 awayDirection = (transform.position - player.position).normalized;
        rb.linearVelocity = awayDirection * enemyData.stats.speed * 2;

        bool playerOnRight = player.position.x > transform.position.x;
        bool facingRight = facingDirection == 1;
        if ((playerOnRight && facingRight) || (!playerOnRight && !facingRight))
        {
            Flip();
        }
    }

    private void CheckIfOutOfCamera()
    {
        if (mainCamera == null) return;

        if (currentState != EnemyState.Away) return;

        Vector3 screenPos = mainCamera.WorldToViewportPoint(transform.position);
        if (screenPos.x < -0.5f || screenPos.x > 1.5f || screenPos.y < -0.5f || screenPos.y > 1.5f)
        {
            Destroy(gameObject);
        }
    }

    private bool ShouldEscape()
    {
        if (enermyHealth == null || player == null)
            return false;

        playerData = player.GetComponent<PlayerData>();
        if (playerData == null)
            return false;

        float enemyHealthPercent = (enermyHealth.currentHealth / enermyHealth.GetMaxHealth()) * 100f;
        float playerHealthPercent = (playerData.currentHealth / playerData.health) * 100f;
        
        return enemyHealthPercent <= 50f && playerHealthPercent > enemyHealthPercent;
    }

    private bool ShouldHowl()
    {
        if (enermyHealth == null || player == null)
            return false;

        if (hasHowledThisPhase)
            return false;

        playerData = player.GetComponent<PlayerData>();
        if (playerData == null)
            return false;
        float enemyHealthPercent = (enermyHealth.currentHealth / enermyHealth.GetMaxHealth()) * 100f;
        float playerHealthPercent = (playerData.currentHealth / playerData.health) * 100f;
        return enemyHealthPercent <= 50f && playerHealthPercent <= 50f;
    }

    private void checkedForPlayer()
    {
        if (attackCooldownTimer > 0) return;
        if (ShouldEscape())
        {
            ChangeState(EnemyState.Away);
            return;
        }
        if (ShouldHowl())
        {
            ChangeState(EnemyState.Howl);
            return;
        }
        Collider2D[] hits = Physics2D.OverlapCircleAll(detectionPoint.position, detectRange, playerLayer);
        if (hits.Length > 0)
        {
            player = hits[0].transform;
            float distanceToPlayer = Vector2.Distance(transform.position, player.position);
            if (distanceToPlayer <= attackRange && attackCooldownTimer <= 0)
            {
                FacePlayer();
                rb.linearVelocity = Vector2.zero;
                attackCooldownTimer = attackCooldown;
                ChangeState(EnemyState.Attacking);
            }
            else if (distanceToPlayer > attackRange && currentState != EnemyState.Attacking)
            {
                ChangeState(EnemyState.Chasing);
            }
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            ChangeState(EnemyState.Idle);
        }
    }

    private void FacePlayer()
    {
        if (player == null) return;
        bool playerOnRight = player.position.x > transform.position.x;
        bool facingRight = facingDirection == 1;
        if ((playerOnRight && !facingRight) || (!playerOnRight && facingRight))
        {
            Flip();
        }
    }
    private void Flip()
    {
        facingDirection *= -1;
        transform.localScale = new Vector3(transform.localScale.x * -1, transform.localScale.y, transform.localScale.z);
    }
    public void ChangeState(EnemyState newState)
    {
        if (currentState == newState) return;
        if (currentState == EnemyState.Idle)
        {
            anim.SetBool("isIdle", false);
        }
        else if (currentState == EnemyState.Chasing)
        {
            anim.SetBool("isChasing", false);
        }
        else if (currentState == EnemyState.Attacking)
        {
            anim.SetBool("isAttacking", false);
        }
        else if (currentState == EnemyState.Howl)
        {
            anim.SetBool("isHowl", false);
        }
        else if (currentState == EnemyState.Away)
        {
            anim.SetBool("isAway", false);
        }
        currentState = newState;
        if (currentState == EnemyState.Idle)
        {
            anim.SetBool("isIdle", true);
            anim.Play("Idle", 0, 0f);
        }
        else if (currentState == EnemyState.Chasing)
        {
            anim.SetBool("isChasing", true);
            anim.Play("Chase", 0, 0f);
        }
        else if (currentState == EnemyState.Attacking)
        {
            anim.SetBool("isAttacking", true);
            anim.Play("Attack 01", 0, 0f);
        }
        else if (currentState == EnemyState.Howl)
        {
            anim.SetBool("isHowl", true);
            anim.Play("Howl", 0, 0f);
            hasSpawnedForThisHowl = false; 
        }
        else if (currentState == EnemyState.Away)
        {
            anim.SetBool("isChasing", true); 
            anim.Play("Chase", 0, 0f);
            hasStartedEscape = true;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (detectionPoint != null && enemyData != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(detectionPoint.position, enemyData.detectRange);
        }
    }
    public enum EnemyState
    {
        Idle,
        Chasing,
        Attacking,
        Knockback,
        Howl,
        Away
    }
}
