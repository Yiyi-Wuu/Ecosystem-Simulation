using UnityEngine;
using UnityEngine.AI;

public class DeerNPC : MonoBehaviour
{
    [Header("Wandering Settings")]
    public float wanderRadius = 12f;
    public float idleTime = 3f;
    public float walkSpeedMin = 0.3f;
    public float walkSpeedMax = 0.8f;

    [Header("Flee Settings")]
    public Transform predator;
    public float fleeRadius = 10f;
    public float runSpeed = 5f;
    public float fleeDuration = 3f;
    public float panicScatterDuration = 0.5f;

    private NavMeshAgent agent;
    private Animator anim;
    private float idleTimer;
    private bool isFleeing = false;
    private float fleeTimer = 0f;
    private DeerHerdMember herdMember;

    private Vector3 smoothedHerdDir = Vector3.zero;
    private float herdUpdateTimer = 0f;
    public float herdUpdateInterval = 0.3f;

    private float regroupTimer = 0f;
    public float regroupInterval = 0.5f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.acceleration = 2f;
        agent.angularSpeed = 80f;

        anim = GetComponent<Animator>();
        herdMember = GetComponent<DeerHerdMember>();

        if (herdMember != null)
            herdMember.predator = predator;

        // Auto-detect predator if missing
        if (predator == null)
        {
            GameObject t = GameObject.FindGameObjectWithTag("Tiger");
            if (t != null) predator = t.transform;
        }

        idleTimer = Random.Range(0, idleTime);

        // Start wandering slowly
        agent.speed = Random.Range(walkSpeedMin, walkSpeedMax);
    }

    void Update()
    {
        herdUpdateTimer += Time.deltaTime;
        if (herdUpdateTimer >= herdUpdateInterval)
        {
            Vector3 rawDir = herdMember != null ? herdMember.GetHerdDirection() : Vector3.zero;
            smoothedHerdDir = Vector3.Lerp(smoothedHerdDir, rawDir, 0.08f);
            herdUpdateTimer = 0f;
        }

        float normalizedSpeed = agent.velocity.magnitude / agent.speed;

        // Feed normalized speed into BlendTree (0=idle, 1=full walk/run)
        anim.SetFloat("Speed", normalizedSpeed);

        // Always keep animation playback at normal rate
        anim.speed = 1f;

        // -------------------------------------
        //          ENTER FLEE MODE
        // -------------------------------------
        if (predator != null && !isFleeing)
        {
            float dist = Vector3.Distance(transform.position, predator.position);

            if (dist < fleeRadius)
            {
                isFleeing = true;
                fleeTimer = 0f;

                agent.acceleration = 25f;
                agent.angularSpeed = 180f;
                agent.speed = runSpeed;

                anim.SetBool("IsRunning", true);


                // Initial flee burst
                Vector3 fleeDir = (transform.position - predator.position).normalized;
                Vector3 herdDir = herdMember != null ? smoothedHerdDir : Vector3.zero;

                Vector3 finalDir = (fleeDir * 0.7f + herdDir * 0.3f).normalized;
                Vector3 fleeTarget = transform.position + finalDir * wanderRadius;

                NavMeshHit hit;
                if (NavMesh.SamplePosition(fleeTarget, out hit, wanderRadius, NavMesh.AllAreas))
                    agent.SetDestination(hit.position);
            }
        }

        // -------------------------------------
        //            ACTIVE FLEEING
        // -------------------------------------
        if (isFleeing)
        {
            fleeTimer += Time.deltaTime;

            Vector3 fleeDir = ComputeFleeDirection();

            // Pick new flee target continuously
            Vector3 fleeTarget = transform.position + fleeDir * wanderRadius;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(fleeTarget, out hit, wanderRadius, NavMesh.AllAreas))
                agent.SetDestination(hit.position);

            float dist = predator != null ?
                Vector3.Distance(transform.position, predator.position) : 999f;

            // Calm down
            if (dist > fleeRadius * 1.5f && fleeTimer >= fleeDuration)
            {
                isFleeing = false;

                agent.speed = Random.Range(walkSpeedMin, walkSpeedMax);
                agent.acceleration = 2f;
                agent.angularSpeed = 80f;

                anim.SetBool("IsRunning", false);
            }

            return; // skip wandering
        }

        // ----------------------------------
        //    REGROUP AFTER FLEEING (SAFE)
        // ----------------------------------
        if (!isFleeing && herdMember != null)
        {
            regroupTimer += Time.deltaTime;

            if (regroupTimer >= regroupInterval)
            {
                Vector3 herdDir = smoothedHerdDir;

                if (herdDir.sqrMagnitude > 0.01f)
                {
                    Vector3 regroupTarget = transform.position + herdDir.normalized * 3f;

                    NavMeshHit hit;
                    if (NavMesh.SamplePosition(regroupTarget, out hit, 3f, NavMesh.AllAreas))
                        agent.SetDestination(hit.position);
                }

                regroupTimer = 0f;
            }
        }


        // -------------------------------------
        //            WANDERING
        // -------------------------------------
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            idleTimer += Time.deltaTime;

            if (idleTimer >= idleTime)
            {
                if (Random.value < 0.4f)
                {
                    Vector3 newPos = RandomNavSphere(transform.position, wanderRadius, -1);

                    if (herdMember != null)
                    {
                        // Strong herd cohesion during wandering
                        Vector3 steer = smoothedHerdDir.normalized * 4f + ComputeSeparation() * 1.5f;
                        newPos += steer;
                  
                    }

                    agent.SetDestination(newPos);
                }

                idleTimer = 0f;
                idleTime = Random.Range(0.5f, 2f);
            }
        }
    }

    // Compute panic scatter + herd blending during fleeing
    private Vector3 ComputeFleeDirection()
    {
        Vector3 fleeDir;

        if (predator != null)
        {
            fleeDir = transform.position - predator.position;
            fleeDir.y = 0f;

            if (fleeDir.sqrMagnitude > 0.001f)
                fleeDir.Normalize();
        }
        else
            fleeDir = transform.forward;

        // Phase 1: panic scatter
        if (fleeTimer <= panicScatterDuration)
        {
            fleeDir = (fleeDir + new Vector3(
                Random.Range(-0.5f, 0.5f),
                0f,
                Random.Range(-0.5f, 0.5f)
            )).normalized;
        }
        else
        {
            // Phase 2: blend herd direction
            if (herdMember != null)
            {
                Vector3 herdDir = herdMember.GetHerdDirection();
                if (herdDir.sqrMagnitude > 0.001f)
                    fleeDir = (fleeDir * 0.7f + herdDir * 0.3f).normalized;
            }
        }

        return fleeDir;
    }

    // Find random point on NavMesh
    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        Vector3 randomDirection = Random.insideUnitSphere * dist + origin;
        NavMeshHit navHit;
        NavMesh.SamplePosition(randomDirection, out navHit, dist, layermask);
        return navHit.position;
    }
    private Vector3 ComputeSeparation()
    {
        Vector3 separation = Vector3.zero;
        float desiredDistance = 2f;

        foreach (DeerHerdMember other in herdMember.nearbyHerdMembers)
        {
            if (other == herdMember) continue;

            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist < desiredDistance)
            {
                separation += (transform.position - other.transform.position).normalized * (desiredDistance - dist);
            }
        }

        return separation;
    }
}
