using UnityEngine;

public class DeerNPC : MonoBehaviour
{
    public bool isFleeing => fleeing;

    [Header("Movement Settings")]
    public float wanderRadius = 10f;
    public float walkSpeed = 2f;
    public float runSpeed = 10f;
    public float turnSpeed = 4f;
    public float idleTimeMin = 3f;
    public float idleTimeMax = 6f;

    [Header("Predator Detection")]
    public string predatorTag = "Tiger";
    public bool autoFindPredator = true;

    public Transform predator;
    public float detectRadius = 100f;
    public float fleeRadius = 80f;
    public float calmDelay = 4f;

    [Header("Herd Influence")]
    public float herdSteerWeight = 0.35f;

    private Animator anim;
    private HerdMember herdMember;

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

    void Start()
    {
        anim = GetComponent<Animator>();
        herdMember = GetComponent<HerdMember>();

        PickNewWanderDirection();
        currentIdleTime = Random.Range(idleTimeMin, idleTimeMax);

        if (autoFindPredator && predator == null)
            TryFindPredator();
    }

    void Update()
    {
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
            RunAway();
            return;
        }

        // Hunger stops wandering (leave this alone)
        var hunger = GetComponent<HungerAI>();
        if (hunger && hunger.health.currentHealth < hunger.hungerThreshold)
        {
            return; // Stop wandering movement so HungerAI can move the deer
        }

        WanderWithHerdSupport();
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

        // Move
        transform.position += away * runSpeed * Time.deltaTime;

        // Turn
        RotateTowards(away);

        float dist = Vector3.Distance(transform.position, predator.position);

        // calm down condition
        if (dist > detectRadius * 1.3f && calmTimer > calmDelay)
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

        // Add herd influence
        Vector3 moveDir = wanderDirection;

        if (herdMember != null && !herdMember.disableHerding)
        {
            moveDir += herdMember.GetHerdDirection() * herdSteerWeight;
        }

        moveDir.y = 0;
        moveDir.Normalize();

        // Obstacle avoidance raycast
        Vector3 eye = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(eye, moveDir, 1f))
        {
            PickNewWanderDirection();
            return;
        }

        // Move + Turn
        smoothedDirection = Vector3.Slerp(smoothedDirection, moveDir, Time.deltaTime * 2f);
        transform.position += smoothedDirection * walkSpeed * Time.deltaTime;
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
        if (direction.sqrMagnitude < 0.01f)
            return;

        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            target,
            Time.deltaTime * turnSpeed
        );
    }

    // -----------------------------
    public bool IsFleeing() => fleeing;
}
