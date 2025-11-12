using UnityEngine;
using ithappy.Animals_FREE;

[RequireComponent(typeof(CreatureMover))]
public class Tiger : MonoBehaviour
{
    [Tooltip("How far the tiger can detect prey")]
    [Range(5f, 50f)] 
    public float detectionRadius = 20f;

    [Tooltip("How close the tiger needs to be to attack")]
    [Range(0.5f, 5f)] 
    public float attackRange = 2f;

    [Tooltip("How often the tiger picks a new random wander direction")]
    [Range(2f, 10f)] 
    [SerializeField] public float wanderDirectionChangeTime = 10f;

    [SerializeField] private State currentState = State.Wandering;
    [SerializeField] private Transform targetPrey;
    [SerializeField] private Vector3 currentMoveDirection;
    [SerializeField] private float timeUntilNewDirection;

    private CreatureMover m_Mover;
    private Vector2 moveAxis;
    private Vector3 lookTarget;
    private bool isRunning;

    private bool isIdle;
    [SerializeField] private float idleTimer = 0f;

    private enum State
    {
        Wandering,
        Hunting,
        Chasing,
        Attacking
    }

    private void Awake()
    {
        m_Mover = GetComponent<CreatureMover>();
    }

    private void Start()
    {
        StartWandering();
    }

    private void Update()
    {
        switch (currentState)
        {
            case State.Wandering: HandleWandering(); break;
            case State.Hunting: HandleHunting(); break;
            case State.Chasing: HandleChasing(); break;
            case State.Attacking: HandleAttacking(); break;
        }

        if (!isIdle)
        {
            m_Mover.SetInput(moveAxis, lookTarget, isRunning, false);
        }
    }

    private void HandleWandering()
    {
        if (isIdle)
        {
            moveAxis = Vector2.zero;
            lookTarget = transform.position;
            isRunning = false;

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
                isIdle = false;

            return;
        }

        // Look for prey while wandering
        Transform prey = FindClosestPrey();
        if (prey != null)
        {
            StartHunting(prey);
            return;
        }
        
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;

        if (Physics.Raycast(rayOrigin, currentMoveDirection, out RaycastHit hit, 2f))
        {
            bool isTerrain = hit.collider is TerrainCollider;

            // If terrain is too steep or we hit an obstacle, turn away
            if (isTerrain && Vector3.Dot(hit.normal, Vector3.up) < 0.3f || !isTerrain)
            {
                // Vector3 avoidDir = Vector3.Cross(hit.normal, Vector3.up).normalized;
                // float turnSign = Random.value < 0.5f ? -1f : 1f;
                // currentMoveDirection = Quaternion.Euler(0, 120f * turnSign * Time.deltaTime, 0) * currentMoveDirection;
                // // Debug.Log("obstacle hit");
                ChooseNewWanderDirection();
            }
        }

        moveAxis = new Vector2(currentMoveDirection.x, currentMoveDirection.z).normalized;
        lookTarget = transform.position + currentMoveDirection;
        isRunning = false;

        timeUntilNewDirection -= Time.deltaTime;
        if (timeUntilNewDirection <= 0f)
            ChooseNewWanderDirection();
    }

    private void HandleHunting()
    {
        if (targetPrey == null)
        {
            StartWandering();
            return;
        }

        Vector3 preyPos = targetPrey.position;
        float distance = Vector3.Distance(transform.position, preyPos);

        if (distance <= attackRange)
        {
            StartAttacking(targetPrey);
            return;
        }

        if (distance < detectionRadius / 2f)
        {
            StartChasing(targetPrey);
            return;
        }

        // Walk toward prey
        moveAxis = new Vector2(0, 1);
        lookTarget = preyPos;
        isRunning = false;
    }

    private void HandleChasing()
    {
        if (targetPrey == null)
        {
            StartWandering();
            return;
        }

        Vector3 preyPos = targetPrey.position;
        float distance = Vector3.Distance(transform.position, preyPos);

        if (distance <= attackRange)
        {
            StartAttacking(targetPrey);
            return;
        }

        moveAxis = new Vector2(0, 1);
        lookTarget = preyPos;
        isRunning = true;
    }

    private void HandleAttacking()
    {
        if (targetPrey == null)
        {
            StartWandering();
            return;
        }

        moveAxis = Vector2.zero;
        lookTarget = targetPrey.position;
        isRunning = false;

        // Simple "attack" effect: destroy prey
        Destroy(targetPrey.gameObject);
        targetPrey = null;

        // Resume wandering
        StartWandering();
    }

    private void StartWandering()
    {
        currentState = State.Wandering;
        targetPrey = null;
        ChooseNewWanderDirection();
    }

    private void StartHunting(Transform prey)
    {
        currentState = State.Hunting;
        targetPrey = prey;
    }

    private void StartChasing(Transform prey)
    {
        currentState = State.Chasing;
        targetPrey = prey;
    }

    private void StartAttacking(Transform prey)
    {
        currentState = State.Attacking;
        targetPrey = prey;
    }


    private void ChooseNewWanderDirection()
    {
    
        if (Random.value < 0.25f)
        {
            isIdle = true;
            idleTimer = Random.Range(2f, 5f);
            currentMoveDirection = Vector3.zero;
            return;
        }

        float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        currentMoveDirection = new Vector3(Mathf.Sin(randomAngle), 0f, Mathf.Cos(randomAngle));
        timeUntilNewDirection = wanderDirectionChangeTime + Random.Range(-1.5f, 1.5f);
    }

    private Transform FindClosestPrey()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius);
        Transform closest = null;
        float closestDist = float.MaxValue;

        foreach (var hit in hits)
        {
            if (hit.GetComponent<Chicken>() != null)
            {
                float dist = Vector3.Distance(transform.position, hit.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = hit.transform;
                }
            }
        }

        return closest;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(pos, detectionRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(pos, attackRange);

        if (targetPrey != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(pos, targetPrey.position);
        }

        if (currentState == State.Wandering)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(pos, currentMoveDirection * 3f);
        }
    }
}
