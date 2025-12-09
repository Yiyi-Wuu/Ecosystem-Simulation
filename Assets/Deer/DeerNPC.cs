using UnityEngine;

public class DeerNPC : MonoBehaviour
{
    public bool isFleeing => fleeing;

    [Header("Movement Settings")]
    public float wanderRadius = 10f;
    public float walkSpeed = 2f;
    public float runSpeed = 16f;  // Increased from 10f - flee much faster
    public float turnSpeed = 6f;  // Increased from 4f - turn faster when fleeing
    public float idleTimeMin = 3f;
    public float idleTimeMax = 6f;

    [Header("Predator Detection")]
    public string predatorTag = "Tiger";
    public bool autoFindPredator = true;

    public Transform predator;
    public float detectRadius = 100f;
    public float fleeRadius = 100f;  // Increased from 80f - start fleeing earlier
    public float calmDelay = 5f;  // Increased from 4f - stay cautious longer

    [Header("Herd Influence")]
    public float herdSteerWeight = 0.45f;


    private Animator anim;
    private HerdMember herdMember;
    private CharacterController controller;
    private Vector3 verticalVelocity = Vector3.zero;
    private float gravity = -20f;

    // States
    private bool fleeing = false;
    private float calmTimer = 0f;
    private float idleTimer = 0f;
    private float currentIdleTime;
    private Vector3 smoothedDirection = Vector3.zero;


    // wandering
    private Vector3 wanderDirection;

    // predator search
    private float predatorSearchTimer = 0f;
    private const float predatorSearchCooldown = 0.5f;

    private StatsDisplay statsDisplay;

    void Awake()
    {
        statsDisplay = GetComponentInChildren<StatsDisplay>();
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        smoothedDirection = transform.forward;

        anim = GetComponent<Animator>();
        herdMember = GetComponent<HerdMember>();

        PickNewWanderDirection();
        currentIdleTime = Random.Range(idleTimeMin, idleTimeMax);

        if (autoFindPredator && predator == null)
            TryFindPredator();
    }

    void Update()
    {
        if (controller.isGrounded)
        {
            verticalVelocity.y = -1f; // small downward force to stay grounded
        }
        else
        {
            verticalVelocity.y += gravity * Time.deltaTime;
        }

   
        // Update animation speed
        if (anim != null)
        {
            anim.SetFloat("Speed", fleeing ? runSpeed : walkSpeed);
        }

        // Predator auto-search
        if (autoFindPredator && predator == null)
        {
            predatorSearchTimer -= Time.deltaTime;
            if (predatorSearchTimer <= 0f)
            {
                TryFindPredator();
                predatorSearchTimer = predatorSearchCooldown;
            }
        }

        EvaluatePredatorProximity();

        // If fleeing → flee logic only
        if (fleeing)
        {
            statsDisplay.SetState("Fleeing");
            RunAway();
            return;
        }

       
        var hunger = GetComponent<HungerAI>();
        if (hunger != null && hunger.health.currentHealth < hunger.hungerThreshold)
        {
            Vector3? dir = hunger.GetFoodDirection();
            if (dir != null)
            {
                statsDisplay.SetState("SeekingFood");
                MoveTowardFood(dir.Value);
                return;
            }
        }


        statsDisplay.SetState("WanderWithHerdSupport");
        WanderWithHerdSupport();
    }
    void MoveTowardFood(Vector3 dir)
    {
        float speed = walkSpeed;

        var hunger = GetComponent<HungerAI>();

        // If REALLY hungry → run
        if (hunger && hunger.health.currentHealth < hunger.hungerThreshold * 0.5f)
            speed = runSpeed;

        controller.Move(dir * speed * Time.deltaTime);

        RotateTowards(dir);
    }


    // -----------------------------
    // Predator Lookup
    // -----------------------------
    void TryFindPredator()
    {
        GameObject t = GameObject.FindGameObjectWithTag(predatorTag);
        if (t != null)
            predator = t.transform;
    }

    // -----------------------------
    // Predator Detection
    // -----------------------------
    void EvaluatePredatorProximity()
    {
        if (predator == null) return;

        float dist = Vector3.Distance(transform.position, predator.position);

        // look at predator when nervous
        if (!fleeing && dist < detectRadius)
        {
            Vector3 away = (transform.position - predator.position).normalized;
            RotateTowards(away);
        }

        // trigger fleeing
        if (!fleeing && dist < fleeRadius)
        {
            StartFleeing();
        }
    }

    // -----------------------------
    // Flee Start
    // -----------------------------
    void StartFleeing()
    {
        if (fleeing) return;

        fleeing = true;
        calmTimer = 0f;

        if (herdMember != null)
            herdMember.disableHerding = true;

        if (anim != null)
            anim.SetBool("IsRunning", true);
    }

    // -----------------------------
    // Flee Movement (NO NavMesh)
    // -----------------------------
    void RunAway()
    {
        calmTimer += Time.deltaTime;

        if (predator == null)
        {
            StopFleeing();
            return;
        }

        // direction away from predator
        Vector3 away = (transform.position - predator.position).normalized;

        float dist = Vector3.Distance(transform.position, predator.position);

        // Sprint faster when predator is very close (panic mode)
        float currentRunSpeed = runSpeed;
        if (dist < fleeRadius * 0.5f)
        {
            currentRunSpeed *= 1.3f;  // 30% speed boost when in danger
        }

        // Move
        Vector3 motion = away * currentRunSpeed * Time.deltaTime;
        motion += verticalVelocity * Time.deltaTime;   // <-- gravity keeps them grounded
        controller.Move(motion);

        // Turn faster when fleeing
        RotateTowardsFast(away);

        // calm down condition - require more distance
        if (dist > detectRadius * 1.5f && calmTimer > calmDelay)
        {
            StopFleeing();
        }
    }

    void StopFleeing()
    {
        fleeing = false;

        if (herdMember != null)
            herdMember.disableHerding = false;

        if (anim != null)
            anim.SetBool("IsRunning", false);
    }

    // -----------------------------
    // Wandering + Herd Influence
    // -----------------------------
    void WanderWithHerdSupport()
    {
        idleTimer += Time.deltaTime;

        if (idleTimer >= currentIdleTime)
        {
            PickNewWanderDirection();
            idleTimer = 0f;
            currentIdleTime = Random.Range(idleTimeMin, idleTimeMax);
        }

        // Compute herd direction
        Vector3 herdDir = Vector3.zero;

        if (herdMember != null && !herdMember.disableHerding)
        {
            herdDir = herdMember.GetHerdDirection();
        }

        // Blend wandering and herd direction
        Vector3 moveDir = Vector3.Lerp(wanderDirection, herdDir, herdSteerWeight);

        // If alone, use wandering only
        if (herdDir.sqrMagnitude < 0.001f)
            moveDir = wanderDirection;

        moveDir.y = 0;
        moveDir.Normalize();

        // Obstacle avoidance BEFORE smoothing and movement
        Vector3 eye = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(eye, moveDir, 1f))
        {
            PickNewWanderDirection();
            return;
        }

        // Smooth final direction
        smoothedDirection = Vector3.Slerp(smoothedDirection, moveDir, Time.deltaTime * 6f);

        // Movement
        Vector3 motion = smoothedDirection * walkSpeed * Time.deltaTime;
        motion += verticalVelocity * Time.deltaTime;

        controller.Move(motion);
        RotateTowards(smoothedDirection);
    }


    void PickNewWanderDirection()
    {
        // Slowly rotate the wander direction instead of snapping
        float angleChange = Random.Range(-45f, 45f);  // small change
        float currentAngle = Mathf.Atan2(wanderDirection.x, wanderDirection.z) * Mathf.Rad2Deg;

        float newAngle = currentAngle + angleChange;
        newAngle *= Mathf.Deg2Rad;

        wanderDirection = new Vector3(Mathf.Sin(newAngle), 0, Mathf.Cos(newAngle));
    }


    // -----------------------------
    // Rotation Helper
    // -----------------------------
    void RotateTowards(Vector3 direction)
    {
        direction.y = 0f; // ignore vertical direction

        if (direction.sqrMagnitude < 0.0001f)
            return; // no direction to rotate to

        Quaternion targetRot = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRot,
            turnSpeed * 100f * Time.deltaTime   // MUCH more reactive
        );
    }

    void RotateTowardsFast(Vector3 direction)
    {
        direction.y = 0f; // ignore vertical direction

        if (direction.sqrMagnitude < 0.0001f)
            return; // no direction to rotate to

        Quaternion targetRot = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRot,
            turnSpeed * 180f * Time.deltaTime   // Even faster turning when fleeing
        );
    }

    // -----------------------------
    public bool IsFleeing() => fleeing;
}
