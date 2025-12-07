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
    [SerializeField] public float wanderDirectionChangeTime = 20f;

    [Tooltip("How fast the tiger gets hungry (seconds until starvation)")]
    [Range(60f, 300f)]
    public float metabolismRate = 120f;
    
    [Tooltip("How far the tiger can detect food")]
    [Range(5f, 30f)]
    public float foodDetectionRadius = 15f;
    
    [Tooltip("How close the tiger needs to be to eat food")]
    [Range(0.5f, 3f)]
    //same as attack range
    public float eatingDistance = 1.5f;

    [Tooltip("Hunger threshold below which tiger will seek mates")]
    [Range(0f, 0.5f)]
    public float matingHungerThreshold = 0.3f;


    [SerializeField] private State currentState = State.Wandering;
    [SerializeField] private Transform targetPrey;
    [SerializeField] private Vector3 currentMoveDirection;
    [SerializeField] private float timeUntilNewDirection;

    private CreatureMover m_Mover;
    private Vector2 moveAxis;
    private Vector3 lookTarget;
    private bool isRunning;

    private float baseWalkSpeed = 1f;
    private float baseRunSpeed = 4f;

    private float currentRunMultiplier = 0f;
    public float chaseAcceleration = 1.5f;


    private bool isIdle;
    [SerializeField] private float idleTimer = 0f;

    [Range(0f, 1f)]
    public float hunger = 0f;
    private float attackDelay = 1f;
    private float attackTimer = 0f;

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
        float geneticVariation = Random.Range(0.8f, 1.25f);

        baseWalkSpeed *= geneticVariation;
        baseRunSpeed *= geneticVariation;

        m_Mover.SetMoveSpeeds(baseWalkSpeed, baseRunSpeed);
        StartWandering();
    }

    private void Update()
    {
        hunger += Time.deltaTime / metabolismRate;

        switch (currentState)
        {
            case State.Wandering: HandleWandering(); break;
            case State.Hunting: HandleHunting(); break;
            case State.Chasing: HandleChasing(); break;
            case State.Attacking: HandleAttacking(); break;
        }

        m_Mover.SetInput(moveAxis, lookTarget, isRunning, false);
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

        if (hunger > matingHungerThreshold)
        {
            // Look for prey while wandering
            Transform prey = FindClosestPrey();
            if (prey != null)
            {
                StartHunting(prey);
                return;
            }
        }

        // Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;

        // if (Physics.Raycast(rayOrigin, currentMoveDirection, out RaycastHit hit, 2f))
        // {
        //     bool isTerrain = hit.collider is TerrainCollider;

        //     // If terrain is too steep or we hit an obstacle, turn away
        //     if (isTerrain && Vector3.Dot(hit.normal, Vector3.up) < 0.3f || !isTerrain)
        //     {
        //         // Vector3 avoidDir = Vector3.Cross(hit.normal, Vector3.up).normalized;
        //         // float turnSign = Random.value < 0.5f ? -1f : 1f;
        //         // currentMoveDirection = Quaternion.Euler(0, 120f * turnSign * Time.deltaTime, 0) * currentMoveDirection;
        //         // // Debug.Log("obstacle hit");
        //         ChooseNewWanderDirection();
        //     }
        // }

        Vector3 eye = transform.position + Vector3.up * 0.8f;
        Vector3 forward = currentMoveDirection.normalized;

        // checking for obstacles (forward ray)
        if (Physics.Raycast(eye, forward, out RaycastHit obstacleHit, 1.5f))
        {
            if (!obstacleHit.collider.CompareTag("Player")) // ignore player
            {
                ChooseNewWanderDirection();
                return;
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

        currentRunMultiplier = Mathf.MoveTowards(
            currentRunMultiplier,
            1f,
            chaseAcceleration * Time.deltaTime
        );

        float modifiedRunSpeed = baseRunSpeed * (1f + currentRunMultiplier);
        m_Mover.SetMoveSpeeds(baseWalkSpeed, modifiedRunSpeed);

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

         attackTimer += Time.deltaTime;
        if (attackTimer < attackDelay)
            return;

        attackTimer = 0f;

        // Simple "attack" effect: destroy prey
        Prey prey = targetPrey.GetComponent<Prey>();
        if (prey != null)
        {
            hunger -= prey.nutritionValue;
        }
        hunger = Mathf.Clamp01(hunger);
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
            if (hit.CompareTag("Prey") || hit.CompareTag("Deer"))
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