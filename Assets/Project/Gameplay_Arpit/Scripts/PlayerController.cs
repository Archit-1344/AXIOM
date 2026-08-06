using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 7.0f;
    [SerializeField] private float rotationSpeed = 15.0f;

    [Header("Combat Settings")]
    [SerializeField] private float lightAttackDamage = 15f;
    [SerializeField] private float heavyAttackDamage = 35f;
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private LayerMask enemyLayers;

    [Header("Dodge-Roll Settings")]
    [SerializeField] private float dodgeSpeed = 14.0f;
    [SerializeField] private float dodgeDuration = 0.4f;
    [SerializeField] private float dodgeCooldown = 1.0f;
    [SerializeField] private bool isInvulnerable = false;

    // Movement & State Variables
    private Rigidbody rb;
    private Vector3 moveInput;
    private Vector3 rollDirection;
    private float nextAttackTime = 0f;
    private float nextDodgeTime = 0f;

    public enum PlayerState { Idle, Moving, Attacking, Dodging, Stunned }
    public PlayerState currentState { get; private set; } = PlayerState.Idle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // Freeze rotations so physics doesn't tip your character over!
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;
    }

    private void Update()
    {
        // Don't accept movement input if rolling or stunned
        if (currentState == PlayerState.Dodging || currentState == PlayerState.Stunned) return;

        HandleInput();
        HandleRotation();
    }

    private void FixedUpdate()
    {
        if (currentState == PlayerState.Dodging)
        {
            PerformDodgePhysics();
            return;
        }

        if (currentState == PlayerState.Stunned) return;

        PerformMovementPhysics();
    }

    private void HandleInput()
    {
        // 1. WASD or Left-stick mapping
        float moveX = Input.GetAxisRaw("Horizontal"); // A/D or Left-Stick X
        float moveZ = Input.GetAxisRaw("Vertical");   // W/S or Left-Stick Y (maps to Z-axis depth)

        moveInput = new Vector3(moveX, 0f, moveZ).normalized;

        // Manage movement states
        if (moveInput.magnitude > 0.1f)
        {
            currentState = PlayerState.Moving;
        }
        else if (currentState == PlayerState.Moving)
        {
            currentState = PlayerState.Idle;
        }

        // 2. Combat triggers
        if (Time.time >= nextAttackTime)
        {
            if (Input.GetButtonDown("Fire1") || Input.GetKeyDown(KeyCode.J)) // Light attack (Mouse0 / J)
            {
                TriggerAttack(isHeavy: false);
            }
            else if (Input.GetButtonDown("Fire2") || Input.GetKeyDown(KeyCode.K)) // Heavy attack (Mouse1 / K)
            {
                TriggerAttack(isHeavy: true);
            }
        }

        // 3. Dodge-roll trigger (Spacebar)
        if (Input.GetKeyDown(KeyCode.Space) && Time.time >= nextDodgeTime)
        {
            StartCoroutine(DodgeRollRoutine());
        }
    }

    private void HandleRotation()
    {
        // Face the direction of the movement on the 2.5D plane
        if (moveInput.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveInput);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    private void PerformMovementPhysics()
    {
        Vector3 velocity = moveInput * moveSpeed;
        velocity.y = rb.linearVelocity.y; // Keep gravity working!
        rb.linearVelocity = velocity;
    }

    private void TriggerAttack(bool isHeavy)
    {
        currentState = PlayerState.Attacking;
        float damage = isHeavy ? heavyAttackDamage : lightAttackDamage;
        float cooldown = isHeavy ? attackCooldown * 1.5f : attackCooldown;
        nextAttackTime = Time.time + cooldown;

        Debug.Log($"[AXIOM COMBAT] Executing {(isHeavy ? "HEAVY" : "LIGHT")} attack! Range: {attackRange}");

        // Overlap Sphere checks for enemies on the specific layer
        Collider[] hitEnemies = Physics.OverlapSphere(attackPoint.position, attackRange, enemyLayers);
        foreach (Collider enemy in hitEnemies)
        {
            Debug.Log($"[AXIOM COMBAT] Hit {enemy.name} for {damage} damage!");
        }

        StartCoroutine(ResetStateAfterDelay(cooldown));
    }

    private IEnumerator DodgeRollRoutine()
    {
        currentState = PlayerState.Dodging;
        nextDodgeTime = Time.time + dodgeCooldown;
        isInvulnerable = true;

        // Roll in movement direction; if standing still, roll forward
        rollDirection = moveInput.magnitude > 0.1f ? moveInput : transform.forward;

        Debug.Log("[AXIOM MOVEMENT] Dodge-Roll started! I-Frames active.");

        yield return new WaitForSeconds(dodgeDuration);

        isInvulnerable = false;
        currentState = PlayerState.Idle;
        Debug.Log("[AXIOM MOVEMENT] Dodge-Roll finished.");
    }

    private void PerformDodgePhysics()
    {
        Vector3 velocity = rollDirection * dodgeSpeed;
        velocity.y = rb.linearVelocity.y; // Maintain gravity
        rb.linearVelocity = velocity;
    }

    private IEnumerator ResetStateAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (currentState == PlayerState.Attacking)
        {
            currentState = PlayerState.Idle;
        }
    }

    // Draws the attack range sphere inside the Editor scene view
    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }
}