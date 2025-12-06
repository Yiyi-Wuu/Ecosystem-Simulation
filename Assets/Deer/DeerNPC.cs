using UnityEngine;
using UnityEngine.AI;

public class DeerNPC : MonoBehaviour
{
    public bool isFleeing => fleeing;
    [Header("General Movement")]
    public float wanderRadius = 10f;
    public float walkSpeed = 0.8f;
    public float idleTimeMin = 0.5f;
    public float idleTimeMax = 2.5f;

    [Header("Predator Detection")]
    public string predatorTag = "Tiger";
    public bool autoFindPredator = true;

    public Transform predator;
    public float detectRadius = 100f;   // start getting nervous
    public float fleeRadius = 80f;     // start actually fleeing

    [Header("Flee Movement")]
    public float runSpeed = 20f;
    public float fleeTurnSpeed = 200f;
    public float calmDelay = 4f;

    [Header("Herd Influence (only while calm)")]
    public float herdSteerWeight = 0.35f;

    private NavMeshAgent agent;
    private Animator anim;
    private HerdMember herdMember;

    private bool fleeing = false;
    private float calmTimer = 0f;

    private float idleTimer = 0f;
    private float currentIdleTime;

    // for periodic predator searching
    private float predatorSearchTimer = 0f;
    private const float predatorSearchCooldown = 0.5f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        herdMember = GetComponent<HerdMember>();

        agent.speed = walkSpeed;
        agent.angularSpeed = 80f;
        agent.acceleration = 8f;

        currentIdleTime = Random.Range(idleTimeMin, idleTimeMax);

        // Try to find predator once at startup
        if (autoFindPredator && predator == null)
        {
            TryFindPredator();
        }

        // Evaluate on first frame so there's no weird freeze
        EvaluatePredatorProximity();
    }

    void Update()
    {

        Debug.Log("Deer Update running");
        // Keep trying to find predator if missing
        if (predator != null)
        {
            float dist = Vector3.Distance(transform.position, predator.position);
            Debug.Log($"{name} distance to predator = {dist}");
        }
        if (autoFindPredator && predator == null)
        {
            predatorSearchTimer -= Time.deltaTime;
            if (predatorSearchTimer <= 0f)
            {
                TryFindPredator();
                predatorSearchTimer = predatorSearchCooldown;
            }
        }

        if (anim != null)
        {
            anim.SetFloat("Speed", agent.velocity.magnitude);
        }

        EvaluatePredatorProximity();

        if (fleeing)
        {
            RunAway();
            return; // absolutely no wandering/herd while fleeing
        }
        if (GetComponent<HungerAI>()?.health?.currentHealth < GetComponent<HungerAI>().hungerThreshold)
            return;

        WanderWithHerdSupport();
    }

    // -------------------------------------------------------
    //    Try to find predator by tag (robust + debug logs)
    // -------------------------------------------------------
    void TryFindPredator()
    {
        if (string.IsNullOrEmpty(predatorTag))
            return;

        GameObject t = GameObject.FindGameObjectWithTag(predatorTag);
        if (t != null)
        {
            predator = t.transform;
            Debug.Log($"{name}: Found predator '{t.name}' with tag '{predatorTag}'");
        }
        else
        {
            // Uncomment if you want spammy debugging:
            // Debug.Log($"{name}: Could not find any GameObject with tag '{predatorTag}'");
        }
    }

    // -------------------------------------------------------
    //   Detection + Flee Trigger
    // -------------------------------------------------------
    void EvaluatePredatorProximity()
    {
        if (predator == null) return;

        Vector3 toPred = predator.position - transform.position;
        float dist = toPred.magnitude;

        // Early alert - look away from predator
        if (!fleeing && dist < detectRadius)
        {
            Vector3 away = -toPred;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(away);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRot,
                    Time.deltaTime * 2f
                );
            }
        }

        // Start fleeing
        if (!fleeing && dist < fleeRadius)
        {
            StartFleeing();
        }
    }

    void StartFleeing()
    {
        if (fleeing) return;

        fleeing = true;
        calmTimer = 0f;

        Debug.Log($"{name} STARTED FLEEING!");

        // Disable herding influence
        if (herdMember != null)
            herdMember.disableHerding = true;

        // Max flee stats
        agent.speed = runSpeed;
        agent.acceleration = 60f;
        agent.angularSpeed = fleeTurnSpeed;

        if (anim != null)
            anim.SetBool("IsRunning", true);

        // INITIAL FLEE BURST — CRITICAL!
        if (predator != null)
        {
            Vector3 fleeDir = (transform.position - predator.position);
            fleeDir.y = 0f;

            if (fleeDir.sqrMagnitude < 0.1f)
                fleeDir = transform.forward;

            fleeDir.Normalize();


            Vector3 fleeTarget = transform.position + fleeDir * 20f;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(fleeTarget, out hit, 20f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                Debug.Log($"{name} initial flee burst toward {hit.position}");
            }
        }
    }


    // -------------------------------------------------------
    //              Active Fleeing Logic
    // -------------------------------------------------------
    void RunAway()
    {
        calmTimer += Time.deltaTime;

        if (predator == null)
        {
            // no predator anymore, calm down
            StopFleeing();
            return;
        }

        Vector3 away = (transform.position - predator.position);
        away.y = 0f;

        if (away.sqrMagnitude < 0.001f)
            away = transform.forward;

        away.Normalize();

        // run a good distance away each time
        float fleeStepDistance = 12f;
        Vector3 target = transform.position + away * fleeStepDistance;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(target, out hit, fleeStepDistance, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }

        float dist = Vector3.Distance(transform.position, predator.position);

        // Calm down after some time + distance
        if (dist > detectRadius * 1.3f && calmTimer > calmDelay)
        {
            StopFleeing();
        }
    }

    void StopFleeing()
    {
        if (herdMember != null)
            herdMember.disableHerding = false;
        fleeing = false;

        agent.speed = walkSpeed;
        agent.acceleration = 8f;
        agent.angularSpeed = 80f;

        if (anim != null)
            anim.SetBool("IsRunning", false);
    }

    // -------------------------------------------------------
    //           Wandering + Herd Influence (only calm)
    // -------------------------------------------------------
    void WanderWithHerdSupport()
    {
        if (fleeing)
            return;   // STOP wandering entirely while fleeing

        if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance)
            return;

        idleTimer += Time.deltaTime;

        if (idleTimer >= currentIdleTime)
        {
            Vector3 target = RandomNavPoint();

            if (herdMember != null && !herdMember.disableHerding)
            {
                Vector3 herdDir = herdMember.GetHerdDirection();
                target += herdDir * herdSteerWeight * wanderRadius;
            }

            agent.SetDestination(target);

            idleTimer = 0f;
            currentIdleTime = Random.Range(idleTimeMin, idleTimeMax);
        }
    }


    Vector3 RandomNavPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * wanderRadius + transform.position;
        NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas);
        return hit.position;
    }

    // -------------------------------------------------------
    //              Debug Gizmos (Scene View)
    // -------------------------------------------------------
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.3f); // orange-ish
        Gizmos.DrawWireSphere(transform.position, detectRadius);

        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);   // red
        Gizmos.DrawWireSphere(transform.position, fleeRadius);
    }
    public bool IsFleeing()
    {
        return fleeing;
    }
}
